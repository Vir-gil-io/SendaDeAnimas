// Pipeline de importación de Senda de Ánimas.
// Lee los manifiestos (*.sheet.json, *.tiles.json, Props.json, UI.json, SFX.json, Musica.json) que generan
// los scripts de Tools/AssetGen y deja todo listo en el Editor: sprites cortados y pixel-perfect,
// AnimationClips, Animator Controllers, Rule Tiles, paletas, prefabs, audio, Audio Mixer,
// perfiles de postproceso, fuente TextMeshPro y una escena de muestra.
// Menú: Senda de Ánimas > Importar y configurar assets.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using SendaDeAnimas.Utilidades;

namespace SendaDeAnimas.EditorTools
{
    public static class SendaAssetPipeline
    {
        const int PPU = 32;
        static readonly StringBuilder Log = new StringBuilder();

        // ------------------------------------------------------------------ modelos de los manifiestos
        [Serializable] class AnimDef { public string name; public int row; public int frames; public float fps; public bool loop; public float[] lanternX; public float[] lanternY; }
        [Serializable] class SheetDef { public string sheet; public int cellWidth; public int cellHeight; public int ppu; public float[] pivot; public AnimDef[] animations; public string[] variants; }
        [Serializable] class TileEntry { public int index; public bool N, E, S, W; public string name; public int row; public int frames; }
        [Serializable] class TilesDef { public string type; public int cell; public int ppu; public float fps; public TileEntry[] tiles; public string[] names; }
        [Serializable] class LightDef { public string color; public float radius; public float intensity; }
        [Serializable] class PropDef { public string name; public string path; public int w, h, frames; public float fps; public string category; public string collider; public LightDef light; public float[] pivot; public string sorting; }
        [Serializable] class PropsDef { public int ppu; public PropDef[] items; }
        [Serializable] class UIDef { public string name; public string path; public int[] border; }
        [Serializable] class UIList { public int ppu; public UIDef[] items; }
        [Serializable] class AudioDef { public string name; public string path; public string group; public bool loop; public float seconds; }
        [Serializable] class AudioList { public AudioDef[] items; }

        [MenuItem("Senda de Ánimas/Importar y configurar assets")]
        public static void EjecutarDesdeMenu()
        {
            string r = EjecutarTodo();
            EditorUtility.DisplayDialog("Senda de Ánimas", r.Length > 1500 ? r.Substring(0, 1500) + "…" : r, "OK");
        }

        /// <summary>Ejecuta todo el pipeline. Devuelve un resumen.</summary>
        public static string EjecutarTodo()
        {
            Log.Clear();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Paso("Capas de orden", CrearSortingLayers);
            Paso("Sprites de personajes", ImportarHojas);
            Paso("Tiles", ImportarTiles);
            Paso("Objetos y FX", ImportarProps);
            Paso("Interfaz", ImportarUI);
            Paso("Fondos e ilustraciones", ImportarImagenesSueltas);
            Paso("Audio", ImportarAudio);
            Paso("Animaciones", CrearAnimaciones);
            Paso("Rule Tiles y paletas", CrearTilesYPaletas);
            Paso("Prefabs de personajes", CrearPrefabsPersonajes);
            Paso("Prefabs de objetos", CrearPrefabsProps);
            Paso("Prefabs de partículas", CrearParticulas);
            Paso("Audio Mixer", CrearMixer);
            Paso("Postproceso", CrearVolumenes);
            Paso("Fuente TextMeshPro", CrearFuente);
            Paso("Escena de muestra", CrearEscenaMuestra);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            string resumen = Log.ToString();
            Debug.Log("[Senda de Ánimas] Pipeline terminado\n" + resumen);
            return resumen;
        }

        static void Paso(string nombre, Func<string> fn)
        {
            try { Log.AppendLine($"✔ {nombre}: {fn()}"); }
            catch (Exception e) { Log.AppendLine($"✖ {nombre}: {e.GetType().Name}: {e.Message}"); Debug.LogException(e); }
        }

        // ------------------------------------------------------------------ utilidades
        static T Leer<T>(string ruta) => JsonUtility.FromJson<T>(File.ReadAllText(ruta, Encoding.UTF8));

        static string Rel(string abs) => "Assets" + abs.Replace('\\', '/').Substring(Application.dataPath.Length);

        static IEnumerable<string> Buscar(string carpeta, string patron) =>
            Directory.Exists(carpeta) ? Directory.GetFiles(carpeta, patron, SearchOption.AllDirectories) : Enumerable.Empty<string>();

        static void Carpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta)) return;
            string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
            Carpeta(padre);
            AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
        }

        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h.StartsWith("#") ? h : "#" + h, out var c);
            return c;
        }

        static TextureImporter Base(string ruta, bool fullRect = false, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(ruta);
            ti.textureType = TextureImporterType.Sprite;
            ti.spritePixelsPerUnit = PPU;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = wrap;
            ti.npotScale = TextureImporterNPOTScale.None;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            s.spriteGenerateFallbackPhysicsShape = !fullRect;
            ti.SetTextureSettings(s);
            return ti;
        }

        /// <summary>Corta una textura en rectángulos con nombre, conservando los ID de sprites existentes.</summary>
        static void Cortar(string ruta, List<(string nombre, Rect rect, Vector2 pivot, Vector4 borde)> celdas, bool fullRect = false)
        {
            var ti = Base(ruta, fullRect);
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.SaveAndReimport();
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(ti);
            dp.InitSpriteEditorDataProvider();
            var previos = dp.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
            var rects = new List<SpriteRect>();
            foreach (var c in celdas)
            {
                rects.Add(new SpriteRect
                {
                    name = c.nombre, rect = c.rect, alignment = SpriteAlignment.Custom, pivot = c.pivot, border = c.borde,
                    spriteID = previos.TryGetValue(c.nombre, out var id) ? id : GUID.Generate()
                });
            }
            dp.SetSpriteRects(rects.ToArray());
            var nf = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            nf?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
            dp.Apply();
            ti.SaveAndReimport();
        }

        static void Unico(string ruta, Vector2 pivot, Vector4 borde = default, bool fullRect = false, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            var ti = Base(ruta, fullRect, wrap);
            ti.spriteImportMode = SpriteImportMode.Single;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = pivot;
            ti.SetTextureSettings(s);
            ti.spriteBorder = borde;
            ti.SaveAndReimport();
        }

        static Dictionary<string, Sprite> Sprites(string ruta) =>
            AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().GroupBy(s => s.name).ToDictionary(g => g.Key, g => g.First());

        // ------------------------------------------------------------------ capas de orden
        static readonly string[] Capas = { "Fondo", "Escenario", "Props", "Personajes", "FrentePlano", "FX" };

        static string CrearSortingLayers()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var arr = tm.FindProperty("m_SortingLayers");
            int agregadas = 0;
            foreach (var nombre in Capas)
            {
                bool existe = false;
                for (int i = 0; i < arr.arraySize; i++)
                    if (arr.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == nombre) existe = true;
                if (existe) continue;
                arr.InsertArrayElementAtIndex(arr.arraySize);
                var e = arr.GetArrayElementAtIndex(arr.arraySize - 1);
                e.FindPropertyRelative("name").stringValue = nombre;
                e.FindPropertyRelative("uniqueID").intValue = (int)(UnityEngine.Random.value * int.MaxValue);
                agregadas++;
            }
            tm.ApplyModifiedProperties();
            return $"{agregadas} nuevas ({string.Join(", ", Capas)})";
        }

        // ------------------------------------------------------------------ hojas de personajes
        static readonly Dictionary<string, (SheetDef def, string carpeta)> Hojas = new Dictionary<string, (SheetDef, string)>();

        static string ImportarHojas()
        {
            Hojas.Clear();
            int n = 0;
            foreach (var json in Buscar(Path.Combine(Application.dataPath, "Sprites"), "*.sheet.json"))
            {
                var def = Leer<SheetDef>(json);
                string carpeta = Rel(Path.GetDirectoryName(json));
                Hojas[def.sheet] = (def, carpeta);
                var nombres = new List<string> { def.sheet };
                if (def.variants != null) nombres.AddRange(def.variants);
                foreach (var hoja in nombres)
                {
                    string png = $"{carpeta}/{hoja}.png";
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(png);
                    if (tex == null) { AssetDatabase.ImportAsset(png); tex = AssetDatabase.LoadAssetAtPath<Texture2D>(png); }
                    int altoTotal = def.animations.Length * def.cellHeight;
                    var celdas = new List<(string, Rect, Vector2, Vector4)>();
                    foreach (var a in def.animations)
                        for (int i = 0; i < a.frames; i++)
                        {
                            float y = altoTotal - (a.row + 1) * def.cellHeight;   // Unity cuenta desde abajo
                            celdas.Add(($"{hoja}_{a.name}_{i:00}", new Rect(i * def.cellWidth, y, def.cellWidth, def.cellHeight),
                                        new Vector2(def.pivot[0], def.pivot[1]), Vector4.zero));
                        }
                    Cortar(png, celdas);
                    n++;
                }
            }
            return $"{n} hojas cortadas ({string.Join(", ", Hojas.Keys)})";
        }

        // ------------------------------------------------------------------ tiles
        static string ImportarTiles()
        {
            int n = 0;
            foreach (var json in Buscar(Path.Combine(Application.dataPath, "Sprites/Tiles"), "*.tiles.json"))
            {
                var def = Leer<TilesDef>(json);
                string png = json.Replace(".tiles.json", ".png");
                string ruta = Rel(png);
                string nombre = Path.GetFileNameWithoutExtension(png);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
                int c = def.cell, alto = tex.height;
                var celdas = new List<(string, Rect, Vector2, Vector4)>();
                var piv = new Vector2(0.5f, 0.5f);
                if (def.type == "rule16")
                    for (int m = 0; m < 16; m++)
                        celdas.Add(($"{nombre}_{m:00}", new Rect((m % 4) * c, alto - (m / 4 + 1) * c, c, c), piv, Vector4.zero));
                else if (def.type == "animated")
                    foreach (var t in def.tiles)
                        for (int i = 0; i < t.frames; i++)
                            celdas.Add(($"{t.name}_{i:00}", new Rect(i * c, alto - (t.row + 1) * c, c, c), piv, Vector4.zero));
                else
                    for (int i = 0; i < def.names.Length; i++)
                        celdas.Add((def.names[i], new Rect(i * c, 0, c, c), piv, Vector4.zero));
                Cortar(ruta, celdas, fullRect: true);
                n++;
            }
            return $"{n} hojas de tiles";
        }

        // ------------------------------------------------------------------ objetos, FX, UI, fondos
        static PropsDef _props;

        static string ImportarProps()
        {
            _props = Leer<PropsDef>(Path.Combine(Application.dataPath, "Sprites/Props/Props.json"));
            foreach (var p in _props.items)
            {
                var piv = new Vector2(p.pivot[0], p.pivot[1]);
                if (p.frames <= 1) { Unico(p.path, piv); continue; }
                var celdas = new List<(string, Rect, Vector2, Vector4)>();
                for (int i = 0; i < p.frames; i++)
                    celdas.Add(($"{p.name}_{i:00}", new Rect(i * p.w, 0, p.w, p.h), piv, Vector4.zero));
                Cortar(p.path, celdas);
            }
            return $"{_props.items.Length} objetos y efectos";
        }

        static string ImportarUI()
        {
            var ui = Leer<UIList>(Path.Combine(Application.dataPath, "Sprites/UI/UI.json"));
            foreach (var u in ui.items)
            {
                var b = u.border != null && u.border.Length == 4 ? new Vector4(u.border[0], u.border[1], u.border[2], u.border[3]) : Vector4.zero;
                Unico(u.path, new Vector2(0.5f, 0.5f), b, fullRect: b != Vector4.zero);
            }
            return $"{ui.items.Length} sprites de interfaz";
        }

        static string ImportarImagenesSueltas()
        {
            int n = 0;
            foreach (var png in Buscar(Path.Combine(Application.dataPath, "Sprites/Backgrounds"), "*.png"))
            { Unico(Rel(png), new Vector2(0.5f, 0.5f), default, true, TextureWrapMode.Repeat); n++; }
            foreach (var png in Buscar(Path.Combine(Application.dataPath, "Sprites/Scenes"), "*.png"))
            { Unico(Rel(png), new Vector2(0.5f, 0.5f), default, true); n++; }
            return $"{n} fondos e ilustraciones";
        }

        // ------------------------------------------------------------------ audio
        static string ImportarAudio()
        {
            var lista = new List<AudioDef>();
            lista.AddRange(Leer<AudioList>(Path.Combine(Application.dataPath, "Audio/SFX.json")).items);
            lista.AddRange(Leer<AudioList>(Path.Combine(Application.dataPath, "Audio/Musica/Musica.json")).items);
            foreach (var a in lista)
            {
                var ai = (AudioImporter)AssetImporter.GetAtPath(a.path);
                if (ai == null) continue;
                var s = ai.defaultSampleSettings;
                bool largo = a.group == "Musica" || a.seconds > 6f;
                if (largo)
                {
                    s.loadType = AudioClipLoadType.Streaming;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = a.group == "Musica" ? 0.75f : 0.6f;
                    ai.loadInBackground = true;
                }
                else
                {
                    s.loadType = AudioClipLoadType.DecompressOnLoad;
                    s.compressionFormat = AudioCompressionFormat.ADPCM;
                    s.preloadAudioData = true;
                    ai.loadInBackground = false;
                }
                ai.defaultSampleSettings = s;
                ai.SaveAndReimport();
            }
            return $"{lista.Count} clips (música y ambientes largos en streaming Vorbis; efectos ADPCM)";
        }

        // ------------------------------------------------------------------ animaciones y Animator
        static AnimationClip Clip(string ruta, Sprite[] cuadros, float fps, bool loop)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ruta);
            if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, ruta); }
            clip.ClearCurves();
            clip.frameRate = fps;
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = new ObjectReferenceKeyframe[cuadros.Length + 1];
            for (int i = 0; i < cuadros.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = cuadros[i] };
            keys[cuadros.Length] = new ObjectReferenceKeyframe { time = cuadros.Length / fps - 0.0001f, value = cuadros[cuadros.Length - 1] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            var st = AnimationUtility.GetAnimationClipSettings(clip);
            st.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, st);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static readonly Dictionary<string, AnimatorController> Controladores = new Dictionary<string, AnimatorController>();

        static string CrearAnimaciones()
        {
            Controladores.Clear();
            int clips = 0;
            foreach (var kv in Hojas)
            {
                var (def, carpeta) = kv.Value;
                var sprites = Sprites($"{carpeta}/{def.sheet}.png");
                string dir = $"Assets/Animations/{def.sheet}";
                Carpeta(dir);
                var mapa = new Dictionary<string, AnimationClip>();
                foreach (var a in def.animations)
                {
                    var cuadros = Enumerable.Range(0, a.frames).Select(i => sprites[$"{def.sheet}_{a.name}_{i:00}"]).ToArray();
                    mapa[a.name] = Clip($"{dir}/{def.sheet}_{a.name}.anim", cuadros, a.fps, a.loop);
                    clips++;
                }
                Controladores[def.sheet] = Controlador($"{dir}/{def.sheet}.controller", def, mapa);
            }
            return $"{clips} clips y {Controladores.Count} Animator Controllers";
        }

        static AnimatorStateTransition T(AnimatorState de, AnimatorState a, bool salida = false)
        {
            var t = de.AddTransition(a);
            t.duration = 0; t.hasExitTime = salida; t.exitTime = salida ? 1f : 0f;
            return t;
        }

        static AnimatorController Controlador(string ruta, SheetDef def, Dictionary<string, AnimationClip> clips)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ruta) != null) AssetDatabase.DeleteAsset(ruta);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ruta);
            var sm = ac.layers[0].stateMachine;
            var st = new Dictionary<string, AnimatorState>();
            int k = 0;
            foreach (var a in def.animations)
            {
                var s = sm.AddState(a.name, new Vector3(300 + (k % 4) * 220, (k / 4) * 70, 0));
                s.motion = clips[a.name];
                st[a.name] = s;
                k++;
            }
            string inicial = st.ContainsKey("idle") ? "idle" : def.animations[0].name;
            sm.defaultState = st[inicial];

            if (def.sheet == "Juan") ControladorJuan(ac, sm, st);
            else if (def.sheet == "Hachi" || def.sheet == "Nahual_Perro") ControladorPerro(ac, sm, st);
            else
            {
                // genérico: un Trigger por animación; las que no se repiten vuelven a la inicial
                foreach (var a in def.animations)
                {
                    if (a.name == inicial) continue;
                    ac.AddParameter(a.name, AnimatorControllerParameterType.Trigger);
                    var t = sm.AddAnyStateTransition(st[a.name]);
                    t.duration = 0; t.hasExitTime = false; t.canTransitionToSelf = false;
                    t.AddCondition(AnimatorConditionMode.If, 0, a.name);
                    if (!a.loop) T(st[a.name], st[inicial], true);
                }
                ac.AddParameter(inicial, AnimatorControllerParameterType.Trigger);
                var vuelta = sm.AddAnyStateTransition(st[inicial]);
                vuelta.duration = 0; vuelta.hasExitTime = false; vuelta.canTransitionToSelf = false;
                vuelta.AddCondition(AnimatorConditionMode.If, 0, inicial);
            }
            EditorUtility.SetDirty(ac);
            return ac;
        }

        static void ControladorJuan(AnimatorController ac, AnimatorStateMachine sm, Dictionary<string, AnimatorState> s)
        {
            ac.AddParameter("Velocidad", AnimatorControllerParameterType.Float);
            ac.AddParameter("VelocidadVertical", AnimatorControllerParameterType.Float);
            ac.AddParameter("Mirada", AnimatorControllerParameterType.Int);
            foreach (var b in new[] { "Corriendo", "Agachado", "Herido" }) ac.AddParameter(b, AnimatorControllerParameterType.Bool);
            ac.AddParameter(new AnimatorControllerParameter { name = "EnSuelo", type = AnimatorControllerParameterType.Bool, defaultBool = true });
            foreach (var t in new[] { "Saltar", "Beber", "Recoger", "Arrastrado", "AtrapadoLlorona", "AtrapadoTierra", "Revivir", "Esconderse", "Salir" }) ac.AddParameter(t, AnimatorControllerParameterType.Trigger);
            const AnimatorConditionMode G = AnimatorConditionMode.Greater, L = AnimatorConditionMode.Less, If = AnimatorConditionMode.If, No = AnimatorConditionMode.IfNot;

            T(s["idle"], s["walk"]).AddCondition(G, 0.1f, "Velocidad");
            T(s["walk"], s["idle"]).AddCondition(L, 0.1f, "Velocidad");
            T(s["walk"], s["run"]).AddCondition(If, 0, "Corriendo");
            T(s["run"], s["walk"]).AddCondition(No, 0, "Corriendo");
            T(s["run"], s["idle"]).AddCondition(L, 0.1f, "Velocidad");
            T(s["idle"], s["idle_up"]).AddCondition(G, 0, "Mirada");
            T(s["idle_up"], s["idle"]).AddCondition(L, 1, "Mirada");
            T(s["idle"], s["idle_down"]).AddCondition(L, 0, "Mirada");
            T(s["idle_down"], s["idle"]).AddCondition(G, -1, "Mirada");
            foreach (var de in new[] { "idle", "walk", "run", "idle_up", "idle_down" })
            {
                T(s[de], s["crouch"]).AddCondition(If, 0, "Agachado");
                T(s[de], s["jump_rise"]).AddCondition(If, 0, "Saltar");
                T(s[de], s["jump_fall"]).AddCondition(No, 0, "EnSuelo");
            }
            T(s["crouch"], s["crouch_idle"], true);
            T(s["crouch_idle"], s["crouch_walk"]).AddCondition(G, 0.1f, "Velocidad");
            T(s["crouch_walk"], s["crouch_idle"]).AddCondition(L, 0.1f, "Velocidad");
            T(s["crouch_idle"], s["idle"]).AddCondition(No, 0, "Agachado");
            T(s["crouch_walk"], s["walk"]).AddCondition(No, 0, "Agachado");
            T(s["jump_rise"], s["jump_apex"]).AddCondition(L, 0.5f, "VelocidadVertical");
            T(s["jump_apex"], s["jump_fall"]).AddCondition(L, -0.5f, "VelocidadVertical");
            foreach (var de in new[] { "jump_apex", "jump_fall" }) T(s[de], s["land"]).AddCondition(If, 0, "EnSuelo");
            T(s["land"], s["idle"], true);
            T(s["idle"], s["hurt_idle"]).AddCondition(If, 0, "Herido");
            T(s["hurt_idle"], s["idle"]).AddCondition(No, 0, "Herido");
            T(s["walk"], s["limp"]).AddCondition(If, 0, "Herido");
            T(s["run"], s["limp"]).AddCondition(If, 0, "Herido");
            T(s["limp"], s["walk"]).AddCondition(No, 0, "Herido");
            T(s["hurt_idle"], s["limp"]).AddCondition(G, 0.1f, "Velocidad");
            T(s["limp"], s["hurt_idle"]).AddCondition(L, 0.1f, "Velocidad");
            foreach (var (trig, estado) in new[] { ("Beber", "drink"), ("Recoger", "pickup"), ("Arrastrado", "dragged"), ("AtrapadoLlorona", "caught"), ("AtrapadoTierra", "caught_land"), ("Revivir", "revive"), ("Esconderse", "hide") })
            {
                var t = sm.AddAnyStateTransition(s[estado]);
                t.duration = 0; t.hasExitTime = false; t.canTransitionToSelf = false;
                t.AddCondition(If, 0, trig);
            }
            T(s["drink"], s["idle"], true);
            T(s["pickup"], s["idle"], true);
            T(s["hide"], s["hidden"], true);
            T(s["hidden"], s["unhide"]).AddCondition(If, 0, "Salir");
            T(s["unhide"], s["idle"], true);
            T(s["revive"], s["idle"], true);
        }

        static void ControladorPerro(AnimatorController ac, AnimatorStateMachine sm, Dictionary<string, AnimatorState> s)
        {
            ac.AddParameter("Velocidad", AnimatorControllerParameterType.Float);
            foreach (var b in new[] { "Corriendo", "Sentado", "Olfateando", "Gruniendo" }) ac.AddParameter(b, AnimatorControllerParameterType.Bool);
            ac.AddParameter("Ladrar", AnimatorControllerParameterType.Trigger);
            const AnimatorConditionMode G = AnimatorConditionMode.Greater, L = AnimatorConditionMode.Less, If = AnimatorConditionMode.If, No = AnimatorConditionMode.IfNot;
            T(s["idle"], s["walk"]).AddCondition(G, 0.1f, "Velocidad");
            T(s["walk"], s["idle"]).AddCondition(L, 0.1f, "Velocidad");
            T(s["walk"], s["run"]).AddCondition(If, 0, "Corriendo");
            T(s["run"], s["walk"]).AddCondition(No, 0, "Corriendo");
            T(s["run"], s["idle"]).AddCondition(L, 0.1f, "Velocidad");
            T(s["idle"], s["sit"]).AddCondition(If, 0, "Sentado");
            T(s["sit"], s["sit_idle"], true);
            T(s["sit_idle"], s["idle"]).AddCondition(No, 0, "Sentado");
            foreach (var de in new[] { "idle", "walk" })
            {
                T(s[de], s["sniff"]).AddCondition(If, 0, "Olfateando");
                T(s[de], s["growl"]).AddCondition(If, 0, "Gruniendo");
            }
            T(s["sniff"], s["idle"]).AddCondition(No, 0, "Olfateando");
            T(s["growl"], s["idle"]).AddCondition(No, 0, "Gruniendo");
            var b2 = sm.AddAnyStateTransition(s["bark"]);
            b2.duration = 0; b2.hasExitTime = false; b2.canTransitionToSelf = false;
            b2.AddCondition(If, 0, "Ladrar");
            T(s["bark"], s["idle"], true);
        }

        // ------------------------------------------------------------------ tiles y paletas
        static string CrearTilesYPaletas()
        {
            int tiles = 0;
            var porZona = new Dictionary<string, List<TileBase>>();
            foreach (var json in Buscar(Path.Combine(Application.dataPath, "Sprites/Tiles"), "*.tiles.json"))
            {
                var def = Leer<TilesDef>(json);
                string png = Rel(json.Replace(".tiles.json", ".png"));
                string nombre = Path.GetFileNameWithoutExtension(png);
                string zona = Path.GetFileName(Path.GetDirectoryName(json));
                string dir = $"Assets/Tiles/{zona}";
                Carpeta(dir);
                var sp = Sprites(png);
                if (!porZona.ContainsKey(zona)) porZona[zona] = new List<TileBase>();
                bool fondo = nombre.EndsWith("_Fondo");

                if (def.type == "rule16")
                {
                    var rt = CargarOCrear<RuleTile>($"{dir}/{nombre}.asset");
                    rt.m_DefaultSprite = sp[$"{nombre}_00"];
                    rt.m_DefaultColliderType = fondo ? Tile.ColliderType.None : Tile.ColliderType.Grid;
                    rt.m_TilingRules = new List<RuleTile.TilingRule>();
                    var pos = new List<Vector3Int> { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
                    for (int m = 15; m >= 0; m--)
                    {
                        var r = new RuleTile.TilingRule();
                        r.m_Sprites = new[] { sp[$"{nombre}_{m:00}"] };
                        r.m_NeighborPositions = new List<Vector3Int>(pos);
                        r.m_Neighbors = new List<int>
                        {
                            (m & 8) != 0 ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis,
                            (m & 4) != 0 ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis,
                            (m & 2) != 0 ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis,
                            (m & 1) != 0 ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis,
                        };
                        r.m_ColliderType = fondo ? Tile.ColliderType.None : Tile.ColliderType.Grid;
                        rt.m_TilingRules.Add(r);
                    }
                    EditorUtility.SetDirty(rt);
                    porZona[zona].Add(rt);
                    tiles++;
                }
                else if (def.type == "animated")
                {
                    foreach (var t in def.tiles)
                    {
                        var at = CargarOCrear<AnimatedTile>($"{dir}/{t.name}.asset");
                        at.m_AnimatedSprites = Enumerable.Range(0, t.frames).Select(i => sp[$"{t.name}_{i:00}"]).ToArray();
                        at.m_MinSpeed = at.m_MaxSpeed = def.fps > 0 ? def.fps : 5;
                        at.m_TileColliderType = Tile.ColliderType.None;
                        EditorUtility.SetDirty(at);
                        porZona[zona].Add(at);
                        tiles++;
                    }
                }
                else
                {
                    foreach (var n in def.names)
                    {
                        var t = CargarOCrear<Tile>($"{dir}/{n}.asset");
                        t.sprite = sp[n];
                        t.colliderType = Tile.ColliderType.Grid;
                        EditorUtility.SetDirty(t);
                        porZona[zona].Add(t);
                        tiles++;
                    }
                }
            }
            AssetDatabase.SaveAssets();
            int paletas = 0;
            Carpeta("Assets/Tiles/Paletas");
            foreach (var kv in porZona)
            {
                string ruta = $"Assets/Tiles/Paletas/Paleta_{kv.Key}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(ruta) != null) AssetDatabase.DeleteAsset(ruta);
                var pal = GridPaletteUtility.CreateNewPalette("Assets/Tiles/Paletas", $"Paleta_{kv.Key}", GridLayout.CellLayout.Rectangle,
                                                              GridPalette.CellSizing.Automatic, Vector3.one, GridLayout.CellSwizzle.XYZ);
                string rutaReal = AssetDatabase.GetAssetPath(pal);
                var raiz = PrefabUtility.LoadPrefabContents(rutaReal);
                var tm = raiz.GetComponentInChildren<Tilemap>();
                int x = 0;
                foreach (var t in kv.Value) { tm.SetTile(new Vector3Int(x % 6, -(x / 6), 0), t); x++; }
                PrefabUtility.SaveAsPrefabAsset(raiz, rutaReal);
                PrefabUtility.UnloadPrefabContents(raiz);
                paletas++;
            }
            return $"{tiles} tiles (Rule Tiles de 16 piezas, agua animada, plataformas y puente) y {paletas} paletas";
        }

        static T CargarOCrear<T>(string ruta) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(ruta);
            if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, ruta); }
            return a;
        }

        // ------------------------------------------------------------------ prefabs
        static GameObject Guardar(GameObject go, string ruta)
        {
            Carpeta(Path.GetDirectoryName(ruta).Replace('\\', '/'));
            var p = PrefabUtility.SaveAsPrefabAsset(go, ruta);
            UnityEngine.Object.DestroyImmediate(go);
            return p;
        }

        static UnityEngine.Rendering.Universal.Light2D Luz(Transform padre, string nombre, Color c, float radio, float intensidad, Vector3 pos)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            l.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            l.color = c;
            l.intensity = intensidad;
            l.pointLightOuterRadius = radio;
            l.pointLightInnerRadius = radio * 0.15f;
            l.falloffIntensity = 0.6f;
            return l;
        }

        static string CrearPrefabsPersonajes()
        {
            var config = new Dictionary<string, (string carpeta, string fisica, Vector2 col, Vector2 off)>
            {
                ["Juan"] = ("Personajes", "dinamico", new Vector2(0.42f, 1.25f), new Vector2(0, 0.64f)),
                ["Hachi"] = ("Personajes", "dinamico", new Vector2(0.75f, 0.45f), new Vector2(0.05f, 0.25f)),
                ["Lupe"] = ("Personajes", "ninguna", new Vector2(0.42f, 1.25f), new Vector2(0, 0.64f)),
                ["Rosita"] = ("Personajes", "ninguna", new Vector2(0.35f, 0.8f), new Vector2(0, 0.4f)),
                ["Llorona"] = ("Enemigos", "cinematico", new Vector2(0.45f, 1.3f), new Vector2(0, 0.68f)),
                ["Lechuza"] = ("Enemigos", "cinematico", new Vector2(0.9f, 0.6f), Vector2.zero),
                ["Nahual_Perro"] = ("Enemigos", "dinamico", new Vector2(0.75f, 0.45f), new Vector2(0.05f, 0.25f)),
                ["Nahual_Brujo"] = ("Enemigos", "dinamico", new Vector2(0.5f, 1.1f), new Vector2(0.1f, 0.56f)),
                ["Charro"] = ("Enemigos", "ninguna", new Vector2(0.45f, 1.35f), new Vector2(0, 0.7f)),
                ["Charro_Caballo"] = ("Enemigos", "dinamico", new Vector2(1.4f, 1.6f), new Vector2(0, 0.8f)),
                ["Sombra"] = ("Enemigos", "cinematico", new Vector2(0.4f, 1.0f), new Vector2(0, 0.55f)),
            };
            int n = 0;
            foreach (var kv in config)
            {
                if (!Hojas.TryGetValue(kv.Key, out var hoja)) continue;
                var (def, carpeta) = hoja;
                var sp = Sprites($"{carpeta}/{def.sheet}.png");
                var go = new GameObject(kv.Key);
                var sr = go.AddComponent<SpriteRenderer>();
                string inicial = def.animations.Any(a => a.name == "idle") ? "idle" : def.animations[0].name;
                sr.sprite = sp[$"{def.sheet}_{inicial}_00"];
                sr.sortingLayerName = kv.Value.carpeta == "Enemigos" && kv.Key == "Sombra" ? "FrentePlano" : "Personajes";
                var anim = go.AddComponent<Animator>();
                anim.runtimeAnimatorController = Controladores[def.sheet];
                if (kv.Key == "Sombra") sr.color = new Color(1, 1, 1, 0.92f);
                if (kv.Key == "Lechuza")
                {
                    var c = go.AddComponent<CircleCollider2D>(); c.radius = 0.45f;
                }
                else
                {
                    var cap = go.AddComponent<CapsuleCollider2D>();
                    cap.direction = kv.Value.col.x > kv.Value.col.y ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical;
                    cap.size = kv.Value.col; cap.offset = kv.Value.off;
                }
                if (kv.Value.fisica != "ninguna")
                {
                    var rb = go.AddComponent<Rigidbody2D>();
                    rb.bodyType = kv.Value.fisica == "dinamico" ? RigidbodyType2D.Dynamic : RigidbodyType2D.Kinematic;
                    rb.freezeRotation = true;
                    rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                    rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                }
                if (kv.Key == "Juan") ConfigurarFarol(go, def, carpeta, sp);
                if (kv.Key == "Llorona") Luz(go.transform, "Brillo", Hex("#8C9AB4"), 1.6f, 0.5f, new Vector3(0, 0.8f, 0));
                if (kv.Key == "Charro_Caballo") Luz(go.transform, "OjosDeFuego", Hex("#FF8A2A"), 0.9f, 0.8f, new Vector3(0.75f, 1.2f, 0));
                Guardar(go, $"Assets/Prefabs/{kv.Value.carpeta}/{kv.Key}.prefab");
                n++;
            }
            return $"{n} prefabs (SpriteRenderer, Animator, colisionador y física; Juan con luz de farol y variante apagada)";
        }

        static void ConfigurarFarol(GameObject go, SheetDef def, string carpeta, Dictionary<string, Sprite> sp)
        {
            var spOff = Sprites($"{carpeta}/{def.sheet}_FarolApagado.png");
            var baseL = new List<Sprite>();
            var varL = new List<Sprite>();
            var pos = new List<Vector2>();
            foreach (var a in def.animations)
                for (int i = 0; i < a.frames; i++)
                {
                    baseL.Add(sp[$"{def.sheet}_{a.name}_{i:00}"]);
                    varL.Add(spOff[$"{def.sheet}_FarolApagado_{a.name}_{i:00}"]);
                    if (a.lanternX != null && i < a.lanternX.Length && a.lanternX[i] > -900)
                    {
                        float x = (a.lanternX[i] + 0.5f - def.pivot[0] * def.cellWidth) / PPU;
                        float y = ((def.cellHeight - a.lanternY[i] - 0.5f) - def.pivot[1] * def.cellHeight) / PPU;
                        pos.Add(new Vector2(x, y));
                    }
                    else pos.Add(new Vector2(float.NegativeInfinity, float.NegativeInfinity));
                }
            var luz = Luz(go.transform, "LuzFarol", Hex("#FFB347"), 3.2f, 1.15f, new Vector3(pos[0].x, pos[0].y, 0));
            var sw = go.AddComponent<SpriteVariantSwap>();
            sw.spritesBase = baseL.ToArray();
            sw.spritesVariante = varL.ToArray();
            sw.posicionesAncla = pos.ToArray();
            sw.ancla = luz.transform;
        }

        static string CrearPrefabsProps()
        {
            int n = 0;
            foreach (var p in _props.items)
            {
                if (p.category == "fx") continue;
                var sp = Sprites(p.path);
                Sprite primero = p.frames <= 1 ? sp.Values.First() : sp[$"{p.name}_00"];
                var go = new GameObject(p.name);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = primero;
                sr.sortingLayerName = p.category == "hide" ? "FrentePlano" : (p.category == "decor" && p.h >= 90 ? "Escenario" : "Props");
                if (p.frames > 1)
                {
                    string dir = "Assets/Animations/Props";
                    Carpeta(dir);
                    var cuadros = Enumerable.Range(0, p.frames).Select(i => sp[$"{p.name}_{i:00}"]).ToArray();
                    var clip = Clip($"{dir}/{p.name}.anim", cuadros, p.fps > 0 ? p.fps : 6, true);
                    string rc = $"{dir}/{p.name}.controller";
                    if (AssetDatabase.LoadAssetAtPath<AnimatorController>(rc) != null) AssetDatabase.DeleteAsset(rc);
                    var ac = AnimatorController.CreateAnimatorControllerAtPathWithClip(rc, clip);
                    go.AddComponent<Animator>().runtimeAnimatorController = ac;
                }
                if (!string.IsNullOrEmpty(p.collider))
                {
                    var bc = go.AddComponent<BoxCollider2D>();
                    bc.size = new Vector2(p.w / (float)PPU, p.h / (float)PPU);
                    bc.offset = new Vector2((0.5f - p.pivot[0]) * p.w / PPU, (0.5f - p.pivot[1]) * p.h / PPU);
                    bc.isTrigger = p.collider == "trigger";
                }
                if (p.light != null && p.light.radius > 0)
                    Luz(go.transform, "Luz", Hex(p.light.color), p.light.radius, p.light.intensity, new Vector3(0, p.h * 0.5f / PPU, 0));
                string carpeta = p.category switch
                {
                    "pickup" => "Objetos/Recogibles", "memory" => "Objetos/Recuerdos", "hide" => "Objetos/Escondites",
                    "altar" => "Objetos", "light" => "Objetos", "goal" => "Objetos", "door" => "Objetos", "noise" => "Objetos",
                    _ => "Decorado"
                };
                Guardar(go, $"Assets/Prefabs/{carpeta}/{p.name}.prefab");
                n++;
            }
            return $"{n} prefabs de objetos (recogibles, recuerdos, escondites, altar, decorado)";
        }

        // ------------------------------------------------------------------ partículas
        static Material _matSprite;

        static Material MaterialSprite()
        {
            if (_matSprite != null) return _matSprite;
            _matSprite = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
            if (_matSprite == null)
            {
                Carpeta("Assets/Materials");
                var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
                _matSprite = new Material(sh) { name = "Particulas_SpriteLit" };
                AssetDatabase.CreateAsset(_matSprite, "Assets/Materials/Particulas_SpriteLit.mat");
            }
            return _matSprite;
        }

        static string CrearParticulas()
        {
            var fx = _props.items.Where(p => p.category == "fx").ToDictionary(p => p.name, p => Sprites(p.path).OrderBy(k => k.Key).Select(k => k.Value).ToArray());
            int n = 0;
            void Hacer(string nombre, string tex, Action<ParticleSystem> cfg)
            {
                var go = new GameObject(nombre);
                var ps = go.AddComponent<ParticleSystem>();
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = MaterialSprite();
                r.sortingLayerName = "FX";
                var tsa = ps.textureSheetAnimation;
                tsa.enabled = true;
                tsa.mode = ParticleSystemAnimationMode.Sprites;
                foreach (var s in fx[tex]) tsa.AddSprite(s);
                var main = ps.main;
                main.startSize = fx[tex][0].rect.width / PPU;          // 1 píxel del sprite = 1 píxel en pantalla
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                cfg(ps);
                Guardar(go, $"Assets/Prefabs/FX/{nombre}.prefab");
                n++;
            }
            Hacer("FX_HumoCopal", "FX_Humo", ps =>
            {
                var m = ps.main; m.duration = 2f; m.loop = false; m.startLifetime = 2.2f; m.startSpeed = 0.4f; m.startSize = 0.4f; m.maxParticles = 60;
                m.gravityModifier = -0.05f; m.startColor = new Color(0.85f, 0.85f, 0.9f, 0.8f);
                var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0, 25) });
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = 0.6f;
                var col = ps.colorOverLifetime; col.enabled = true; col.color = Desvanecer(new Color(0.9f, 0.9f, 0.95f));
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2f));
            });
            Hacer("FX_PolvoAterrizaje", "FX_Polvo", ps =>
            {
                var m = ps.main; m.duration = 0.3f; m.loop = false; m.startLifetime = 0.4f; m.startSpeed = 1.2f; m.maxParticles = 20;
                var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0, 8) });
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 70; s.rotation = new Vector3(-90, 0, 0);
                var col = ps.colorOverLifetime; col.enabled = true; col.color = Desvanecer(new Color(0.6f, 0.55f, 0.5f));
            });
            Hacer("FX_Chapoteo", "FX_Gota", ps =>
            {
                var m = ps.main; m.duration = 0.3f; m.loop = false; m.startLifetime = 0.5f; m.startSpeed = 2.2f; m.gravityModifier = 0.8f; m.maxParticles = 20;
                var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0, 10) });
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 35; s.rotation = new Vector3(-90, 0, 0);
            });
            Hacer("FX_BrilloRecuerdo", "FX_Brillo", ps =>
            {
                var m = ps.main; m.loop = true; m.startLifetime = 1.4f; m.startSpeed = 0.15f; m.maxParticles = 20;
                var e = ps.emission; e.rateOverTime = 6;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = 0.35f;
                var col = ps.colorOverLifetime; col.enabled = true; col.color = Desvanecer(new Color(1f, 0.9f, 0.6f));
            });
            Hacer("FX_Neblina", "FX_Niebla", ps =>
            {
                var m = ps.main; m.loop = true; m.startLifetime = 14f; m.startSpeed = 0.15f; m.maxParticles = 40; m.prewarm = true; m.startSize = 4f;
                m.startColor = new Color(0.55f, 0.6f, 0.72f, 0.5f);
                var e = ps.emission; e.rateOverTime = 2.5f;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(20, 3, 1);
                var col = ps.colorOverLifetime; col.enabled = true; col.color = Desvanecer(new Color(0.6f, 0.65f, 0.78f), 0.55f);
                var v = ps.velocityOverLifetime; v.enabled = true; v.x = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
                v.y = new ParticleSystem.MinMaxCurve(0f, 0f); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            });
            Hacer("FX_PetalosCempasuchil", "FX_Petalo", ps =>
            {
                var m = ps.main; m.loop = true; m.startLifetime = 6f; m.startSpeed = 0.3f; m.gravityModifier = 0.03f; m.maxParticles = 60;
                var e = ps.emission; e.rateOverTime = 4;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(15, 0.5f, 1);
                var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
            });
            Hacer("FX_SombraDisipar", "FX_Sombra", ps =>
            {
                var m = ps.main; m.duration = 0.6f; m.loop = false; m.startLifetime = 0.9f; m.startSpeed = 0.8f; m.gravityModifier = -0.2f; m.maxParticles = 40;
                var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0, 30) });
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(0.5f, 1.2f, 1);
                var col = ps.colorOverLifetime; col.enabled = true; col.color = Desvanecer(new Color(0.1f, 0.08f, 0.14f));
            });
            Hacer("FX_ChispasVeladora", "FX_Chispa", ps =>
            {
                var m = ps.main; m.loop = true; m.startLifetime = 1.0f; m.startSpeed = 0.35f; m.gravityModifier = -0.1f; m.maxParticles = 15;
                var e = ps.emission; e.rateOverTime = 3;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = 0.1f;
                var col = ps.colorOverLifetime; col.enabled = true; col.color = Desvanecer(new Color(1f, 0.75f, 0.35f));
            });
            return $"{n} sistemas de partículas";
        }

        static ParticleSystem.MinMaxGradient Desvanecer(Color c, float alfa = 1f)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0), new GradientColorKey(c, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(alfa, 0.2f), new GradientAlphaKey(0, 1) });
            return new ParticleSystem.MinMaxGradient(g);
        }

        // ------------------------------------------------------------------ Audio Mixer (API interna por reflexión)
        static string CrearMixer()
        {
            const string ruta = "Assets/Audio/SendaDeAnimas.mixer";
            if (AssetDatabase.LoadMainAssetAtPath(ruta) != null) return "ya existía (no se modificó para no perder ajustes)";
            var asm = typeof(EditorWindow).Assembly;
            var tCtrl = asm.GetType("UnityEditor.Audio.AudioMixerController");
            const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            var ctrl = tCtrl.GetMethod("CreateMixerControllerAtPath", F).Invoke(null, new object[] { ruta });
            var master = tCtrl.GetProperty("masterGroup", F).GetValue(ctrl);
            var crear = tCtrl.GetMethods(F).First(m => m.Name == "CreateNewGroup" && m.GetParameters().Length == 2);
            var agregar = tCtrl.GetMethod("AddChildToParent", F);
            var grupos = new List<object> { master };
            foreach (var nombre in new[] { "Musica", "Efectos", "Ambiente", "Voces", "UI" })
            {
                var g = crear.Invoke(ctrl, new object[] { nombre, false });
                agregar.Invoke(ctrl, new[] { g, master });
                grupos.Add(g);
            }
            int expuestos = 0;
            try
            {
                var tPath = asm.GetType("UnityEditor.Audio.AudioGroupParameterPath");
                var addExp = tCtrl.GetMethod("AddExposedParameter", F);
                var prop = tCtrl.GetProperty("exposedParameters", F);
                foreach (var g in grupos)
                {
                    var guid = g.GetType().GetMethod("GetGUIDForVolume", F).Invoke(g, null);
                    var path = Activator.CreateInstance(tPath, g, guid);
                    addExp.Invoke(ctrl, new[] { path });
                    var arr = (Array)prop.GetValue(ctrl);
                    string nombreGrupo = (string)g.GetType().GetProperty("name").GetValue(g);
                    for (int k = 0; k < arr.Length; k++)   // el arreglo se reordena: se busca por GUID
                    {
                        var el = arr.GetValue(k);
                        if (!Equals(el.GetType().GetField("guid").GetValue(el), guid)) continue;
                        el.GetType().GetField("name").SetValue(el, "Vol" + nombreGrupo);
                        arr.SetValue(el, k);
                    }
                    prop.SetValue(ctrl, arr);
                    expuestos++;
                }
            }
            catch (Exception e) { Debug.LogWarning("No se pudieron exponer los volúmenes del mixer: " + e.Message); }
            EditorUtility.SetDirty((UnityEngine.Object)ctrl);
            AssetDatabase.SaveAssets();
            return $"grupos Master, Musica, Efectos, Ambiente, Voces, UI; {expuestos} volúmenes expuestos (VolMaster, VolMusica…)";
        }

        // ------------------------------------------------------------------ postproceso
        static string CrearVolumenes()
        {
            string dir = "Assets/Settings/Volumes";
            Carpeta(dir);
            int n = 0;
            void Perfil(string nombre, Action<VolumeProfile> cfg)
            {
                string ruta = $"{dir}/{nombre}.asset";
                if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(ruta) != null) return;   // se conserva (las escenas lo referencian)
                var p = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(p, ruta);
                cfg(p);
                foreach (var c in p.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, p); }
                EditorUtility.SetDirty(p);
                n++;
            }
            Perfil("Volumen_Entremedio", p =>
            {
                var v = p.Add<Vignette>(true); v.intensity.Override(0.32f); v.smoothness.Override(0.5f); v.color.Override(new Color(0.04f, 0.03f, 0.08f));
                var g = p.Add<FilmGrain>(true); g.type.Override(FilmGrainLookup.Thin1); g.intensity.Override(0.35f);
                var c = p.Add<ColorAdjustments>(true); c.saturation.Override(-25f); c.contrast.Override(10f); c.colorFilter.Override(new Color(0.86f, 0.9f, 1f));
                var b = p.Add<Bloom>(true); b.threshold.Override(0.9f); b.intensity.Override(0.6f); b.scatter.Override(0.6f);
            });
            Perfil("Volumen_Herido", p =>
            {
                var v = p.Add<Vignette>(true); v.intensity.Override(0.55f); v.smoothness.Override(0.65f); v.color.Override(new Color(0.25f, 0.02f, 0.04f));
                var c = p.Add<ColorAdjustments>(true); c.saturation.Override(-45f);
            });
            Perfil("Volumen_Ebrio", p =>
            {
                var ca = p.Add<ChromaticAberration>(true); ca.intensity.Override(0.85f);
                var c = p.Add<ColorAdjustments>(true); c.saturation.Override(15f); c.hueShift.Override(8f);
                var v = p.Add<Vignette>(true); v.intensity.Override(0.4f);
            });
            Perfil("Volumen_Recuerdo", p =>
            {
                var c = p.Add<ColorAdjustments>(true); c.saturation.Override(-100f); c.colorFilter.Override(new Color(1f, 0.86f, 0.66f));
                var v = p.Add<Vignette>(true); v.intensity.Override(0.45f); v.color.Override(new Color(0.2f, 0.12f, 0.05f));
                var g = p.Add<FilmGrain>(true); g.type.Override(FilmGrainLookup.Medium3); g.intensity.Override(0.5f);
            });
            Perfil("Volumen_Cantina", p =>
            {
                var c = p.Add<ColorAdjustments>(true); c.saturation.Override(20f); c.colorFilter.Override(new Color(1f, 0.85f, 0.75f));
                var b = p.Add<Bloom>(true); b.threshold.Override(0.75f); b.intensity.Override(1.2f);
                var v = p.Add<Vignette>(true); v.intensity.Override(0.35f); v.color.Override(new Color(0.15f, 0.02f, 0.02f));
            });
            Perfil("Volumen_Amanecer", p =>
            {
                var c = p.Add<ColorAdjustments>(true); c.colorFilter.Override(new Color(1f, 0.92f, 0.8f)); c.postExposure.Override(0.2f);
                var b = p.Add<Bloom>(true); b.threshold.Override(0.7f); b.intensity.Override(1.5f);
            });
            AssetDatabase.SaveAssets();
            return $"{n} perfiles de Volume (Entremedio, Herido, Ebrio, Recuerdo, Cantina, Amanecer)";
        }

        // ------------------------------------------------------------------ fuente
        public static string CrearFuente()
        {
            if (TMPro.TMP_Settings.instance == null)
            {
                // Primera vez con TextMeshPro en el proyecto: importa sus recursos esenciales (TMP Settings, shaders).
                TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
                return "se importaron los recursos esenciales de TextMeshPro; vuelve a ejecutar el menú para crear la fuente";
            }
            const string ttf = "Assets/Fonts/SendaPixel.ttf";
            var fi = (TrueTypeFontImporter)AssetImporter.GetAtPath(ttf);
            fi.fontSize = 11;
            fi.fontRenderingMode = FontRenderingMode.HintedRaster;
            fi.SaveAndReimport();
            var font = AssetDatabase.LoadAssetAtPath<Font>(ttf);
            const string ruta = "Assets/Fonts/SendaPixel SDF.asset";
            if (AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(ruta) != null) return "SendaPixel SDF ya existía (se conserva para no romper referencias)";
            var fa = TMPro.TMP_FontAsset.CreateFontAsset(font, 11, 1, UnityEngine.TextCore.LowLevel.GlyphRenderMode.RASTER_HINTED, 256, 256);
            fa.name = "SendaPixel SDF";
            AssetDatabase.CreateAsset(fa, ruta);
            fa.atlasTextures[0].name = "SendaPixel Atlas";
            fa.atlasTextures[0].filterMode = FilterMode.Point;
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            fa.material.name = "SendaPixel Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            fa.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;!?¡¿-_'\"()/+=%#*<>·—«»×&ÁÉÍÓÚÑÜáéíóúñü", out string faltan);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return "SendaPixel.ttf (11 px, raster) y su TMP Font Asset" + (string.IsNullOrEmpty(faltan) ? "" : $" (sin glifo: {faltan})");
        }

        // ------------------------------------------------------------------ escena de muestra
        public static string CrearEscenaMuestra()
        {
            const string ruta = "Assets/Scenes/Muestra_Assets.unity";
            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = new GameObject("Main Camera") { tag = "MainCamera" };
            var c = cam.AddComponent<Camera>();
            c.orthographic = true; c.orthographicSize = 270f / PPU / 2f; c.backgroundColor = Hex("#141824"); c.clearFlags = CameraClearFlags.SolidColor;
            cam.transform.position = new Vector3(0, -1.6f, -10);
            var ucd = cam.AddComponent<UniversalAdditionalCameraData>();
            ucd.renderPostProcessing = true;
            var ppc = cam.AddComponent<UnityEngine.Rendering.Universal.PixelPerfectCamera>();
            ppc.assetsPPU = PPU; ppc.refResolutionX = 480; ppc.refResolutionY = 270;

            var global = new GameObject("Luz Global").AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            global.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Global;
            global.intensity = 0.3f; global.color = Hex("#8A94C8");

            var vol = new GameObject("Volumen Global").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/Volumes/Volumen_Entremedio.asset");

            // fondos con parallax
            var fondo = new GameObject("Fondo_Rancho");
            float[] factores = { 0f, 0.15f, 0.35f, 0.6f };
            for (int i = 0; i < 4; i++)
            {
                string png = i == 0 ? "Assets/Sprites/Backgrounds/Rancho/Rancho_0_Cielo.png" : $"Assets/Sprites/Backgrounds/Rancho/Rancho_{i}_Capa.png";
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(png);
                var capa = new GameObject($"Capa_{i}");
                capa.transform.SetParent(fondo.transform);
                var sr = capa.AddComponent<SpriteRenderer>();
                sr.sprite = sp; sr.drawMode = SpriteDrawMode.Tiled; sr.size = new Vector2(45f, 270f / PPU);
                sr.sortingLayerName = "Fondo"; sr.sortingOrder = i;
                capa.AddComponent<ParallaxCapa>().factor = factores[i];
            }

            // suelo con Rule Tile
            var grid = new GameObject("Grid").AddComponent<Grid>();
            var suelo = new GameObject("Suelo");
            suelo.transform.SetParent(grid.transform);
            var tm = suelo.AddComponent<Tilemap>();
            suelo.AddComponent<TilemapRenderer>().sortingLayerName = "Escenario";
            suelo.AddComponent<TilemapCollider2D>();
            var tierra = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/Rancho/Rancho_Tierra.asset");
            for (int x = -6; x <= 9; x++) for (int y = -5; y >= -6; y--) tm.SetTile(new Vector3Int(x, y, 0), tierra);
            for (int x = 3; x <= 5; x++) tm.SetTile(new Vector3Int(x, -3, 0), tierra);
            var agua = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/Rio/Agua_Superficie.asset");
            var aguaP = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/Rio/Agua_Profunda.asset");
            for (int x = -9; x <= -7; x++) { tm.SetTile(new Vector3Int(x, -5, 0), agua); tm.SetTile(new Vector3Int(x, -6, 0), aguaP); }

            GameObject Poner(string prefab, float x, float y, bool flip = false)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
                if (p == null) return null;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(p);
                go.transform.position = new Vector3(x, y, 0);
                if (flip) go.GetComponent<SpriteRenderer>().flipX = true;
                var rb = go.GetComponent<Rigidbody2D>();
                if (rb != null) rb.bodyType = RigidbodyType2D.Kinematic;   // quieto en la muestra
                return go;
            }
            Poner("Assets/Prefabs/Personajes/Juan.prefab", -1.5f, -4f);
            Poner("Assets/Prefabs/Personajes/Hachi.prefab", -3f, -4f);
            Poner("Assets/Prefabs/Objetos/Altar.prefab", 1.8f, -4f);
            Poner("Assets/Prefabs/Objetos/Escondites/Escondite_Milpa.prefab", -5.2f, -4f);
            Poner("Assets/Prefabs/Objetos/Escondites/Escondite_Maguey.prefab", 5.4f, -4f);
            Poner("Assets/Prefabs/Objetos/Recuerdos/Recuerdo_FotoBoda.prefab", 4f, -1.6f);
            Poner("Assets/Prefabs/Objetos/Recogibles/Lata_Petroleo.prefab", -2.4f, -4f);
            Poner("Assets/Prefabs/Enemigos/Sombra.prefab", -4.2f, -4f, false);
            Poner("Assets/Prefabs/Enemigos/Llorona.prefab", 6.8f, -4f, true);
            Poner("Assets/Prefabs/Decorado/Cruz_Camino.prefab", 3.5f, -4f);
            var neb = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/FX/FX_Neblina.prefab");
            if (neb != null) ((GameObject)PrefabUtility.InstantiatePrefab(neb)).transform.position = new Vector3(0, -3.5f, 0);

            EditorSceneManager.SaveScene(escena, ruta);
            return ruta + " (cámara pixel-perfect 480×270, luz global, volumen, parallax, tiles y prefabs)";
        }
    }
}

// Constructor del juego: banco de sonidos, catálogo de recuerdos, prefabs jugables y las escenas
// MenuPrincipal y Nivel1_RioDeLasLagrimas (a partir de Assets/Niveles/Nivel1_Mapa.txt).
// Menú: Senda de Ánimas > Construir menú y Nivel 1.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SendaDeAnimas.Utilidades;

namespace SendaDeAnimas.EditorTools
{
    public static partial class ConstructorJuego
    {
        const string PJ = "Assets/Prefabs/Juego";
        const float PPU = 32f;

        [MenuItem("Senda de Ánimas/Construir menú y Nivel 1")]
        public static void ConstruirDesdeMenu() => EditorUtility.DisplayDialog("Senda de Ánimas", ConstruirTodo(), "OK");

        public static string ConstruirTodo()
        {
            var log = new System.Text.StringBuilder();
            void Paso(string n, Func<string> f)
            {
                try { log.AppendLine($"✔ {n}: {f()}"); }
                catch (Exception e) { log.AppendLine($"✖ {n}: {e.GetType().Name}: {e.Message}"); Debug.LogException(e); }
            }
            Paso("Capas", CrearCapas);
            Paso("Banco de sonidos", CrearBanco);
            Paso("Catálogo de recuerdos", CrearCatalogo);
            Paso("Volumen ebrio", CorregirVolumenEbrio);
            Paso("Prefabs jugables", CrearPrefabs);
            Paso("Nivel 1", ConstruirNivel1);
            Paso("Prólogo", ConstruirPrologo);
            Paso("Prefabs del Nivel 2", CrearPrefabsNivel2);
            Paso("Nivel 2", ConstruirNivel2);
            Paso("Prefabs del Nivel 3", CrearPrefabsNivel3);
            Paso("Nivel 3", ConstruirNivel3);
            Paso("Menú principal", ConstruirMenu);
            Paso("Build Settings", ConfigurarBuild);
            AssetDatabase.SaveAssets();
            Debug.Log("[Senda de Ánimas] Construcción terminada\n" + log);
            return log.ToString();
        }

        // ------------------------------------------------------------------ capas de física
        static readonly string[] Capas = { "Suelo", "Plataforma", "Jugador", "Hachi", "Enemigo", "Interactuable" };

        static string CrearCapas()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var capas = tm.FindProperty("layers");
            int n = 0;
            foreach (var c in Capas)
            {
                bool existe = false;
                for (int i = 0; i < capas.arraySize; i++) if (capas.GetArrayElementAtIndex(i).stringValue == c) existe = true;
                if (existe) continue;
                for (int i = 8; i < capas.arraySize; i++)
                    if (string.IsNullOrEmpty(capas.GetArrayElementAtIndex(i).stringValue)) { capas.GetArrayElementAtIndex(i).stringValue = c; n++; break; }
            }
            tm.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            int j = LayerMask.NameToLayer("Jugador"), h = LayerMask.NameToLayer("Hachi"), e = LayerMask.NameToLayer("Enemigo");
            Physics2D.IgnoreLayerCollision(j, h, true);
            Physics2D.IgnoreLayerCollision(h, e, true);
            Physics2D.IgnoreLayerCollision(e, e, true);
            Physics2D.IgnoreLayerCollision(h, h, true);
            return $"{n} nuevas; Jugador/Hachi/Enemigo no chocan entre sí";
        }

        static int Capa(string n) => LayerMask.NameToLayer(n);
        static LayerMask MascaraSuelo => LayerMask.GetMask("Suelo", "Plataforma");

        // ------------------------------------------------------------------ banco de sonidos
        static readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();

        static AudioClip C(string nombre)
        {
            if (_clips.Count == 0)
                foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
                {
                    var p = AssetDatabase.GUIDToAssetPath(g);
                    _clips[Path.GetFileNameWithoutExtension(p)] = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                }
            if (!_clips.TryGetValue(nombre, out var c)) Debug.LogWarning("Falta el clip " + nombre);
            return c;
        }

        static AudioClip[] Cs(string prefijo, int n) => Enumerable.Range(1, n).Select(i => C($"{prefijo}_{i:00}")).Where(c => c != null).ToArray();

        static string CrearBanco()
        {
            _clips.Clear();
            Directory.CreateDirectory("Assets/Resources");
            const string ruta = "Assets/Resources/BancoSonidos.asset";
            var b = AssetDatabase.LoadAssetAtPath<BancoSonidos>(ruta);
            if (b == null) { b = ScriptableObject.CreateInstance<BancoSonidos>(); AssetDatabase.CreateAsset(b, ruta); }
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/SendaDeAnimas.mixer");
            b.mixer = mixer;
            if (mixer != null)
            {
                RepararVolumenesExpuestos(mixer);
                AudioMixerGroup G(string n) => mixer.FindMatchingGroups(n).FirstOrDefault(g => g.name == n);
                b.grupoMusica = G("Musica"); b.grupoEfectos = G("Efectos"); b.grupoAmbiente = G("Ambiente"); b.grupoVoces = G("Voces"); b.grupoUI = G("UI");
            }
            b.musicaMenu = C("Musica_MenuPrincipal"); b.musicaEntremedio = C("Musica_Entremedio_Ambiente"); b.musicaTension = C("Musica_Tension");
            b.musicaPersecucion = C("Musica_Persecucion"); b.musicaCancionCuna = C("Musica_CancionDeCuna"); b.musicaFinAmanecer = C("Musica_FinalAmanecer");
            b.stingerSusto = C("Stinger_Susto"); b.stingerMuerte = C("Stinger_Muerte"); b.stingerRecuerdo = C("Stinger_Recuerdo"); b.stingerNivelCompletado = C("Stinger_NivelCompletado");
            b.ambViento = C("Amb_Viento_Loop"); b.ambGrillos = C("Amb_Grillos_Loop"); b.ambRio = C("Amb_Rio_Loop"); b.ambCasaVacia = C("Amb_Casa_Vacia_Loop"); b.relojTic = C("Reloj_Tic_Atorado");
            b.ambMonte = C("Amb_Monte_Loop");
            b.lechuzaAleteoLoop = C("Lechuza_Aleteo_Loop"); b.lechuzaChillido = C("Lechuza_Chillido"); b.lechuzaPicada = C("Lechuza_Picada");
            b.nahualLadridoFalso = C("Nahual_Ladrido_Falso"); b.nahualRevelacion = C("Nahual_Revelacion"); b.nahualGrunido = C("Nahual_Grunido");
            b.charroCascosLoop = C("Charro_Cascos_Loop"); b.charroRisa = C("Charro_Risa"); b.charroEspuelas = C("Charro_Espuelas");
            b.musicaCantina = C("Musica_Cantina"); b.musicaCantinaDistorsionada = C("Musica_Cantina_Distorsionada"); b.musicaFinFiestaEterna = C("Musica_FinalFiestaEterna");
            b.ambCantina = C("Amb_Cantina_Loop"); b.ambFiesta = C("Amb_Pueblo_Fiesta_Lejana_Loop");
            b.pasosTierra = Cs("Paso_Tierra", 4); b.pasosAgua = Cs("Paso_Agua", 4); b.pasosMadera = Cs("Paso_Madera", 4); b.forcejeo = Cs("Forcejeo", 3);
            b.salto = C("Salto"); b.aterrizaje = C("Aterrizaje"); b.agacharse = C("Agacharse_Ropa"); b.respiracionLoop = C("Respiracion_Agitada_Loop");
            b.contenerRespiracion = C("Contener_Respiracion"); b.jadeo = C("Jadeo_Soltar_Aire"); b.latidosLoop = C("Latidos_Loop"); b.latidosRapidosLoop = C("Latidos_Rapidos_Loop");
            b.golpeHerido = C("Golpe_Herido"); b.muerteLlorona = C("Muerte_Llorona"); b.muerteLloronaTierra = C("Muerte_Llorona_Tierra"); b.muerteSombras = C("Muerte_Sombras"); b.arrastreLoop = C("Arrastre_Loop");
            b.farolEncender = C("Farol_Encender"); b.farolApagar = C("Farol_Apagar"); b.farolLlamaLoop = C("Farol_Llama_Loop"); b.farolSinCombustible = C("Farol_Sin_Combustible");
            b.recogerLata = C("Recoger_Lata"); b.recogerObjeto = C("Recoger_Objeto"); b.recogerRecuerdo = C("Recoger_Recuerdo"); b.recogerBotella = C("Recoger_Botella");
            b.recogerCopal = C("Recoger_Copal"); b.beber = C("Beber_Trago"); b.destapar = C("Destapar_Botella"); b.copalUsar = C("Copal_Usar");
            b.altarGuardar = C("Altar_Guardar"); b.reaparecer = C("Reaparecer"); b.esconderVegetacion = C("Esconderse_Milpa"); b.salirVegetacion = C("Salir_Milpa");
            b.esconderBarril = C("Esconderse_Barril"); b.puerta = C("Puerta_Rechinido");
            b.ladridos = Cs("Ladrido", 3); b.pasosPerro = Cs("Paso_Perro", 3); b.ladridoRevelar = C("Ladrido_Revelar"); b.grunido = C("Grunido");
            b.olfatear = C("Olfatear"); b.gemido = C("Gemido");
            b.lamentos = Cs("Llorona_Lamento", 3); b.lloronaGrito = C("Llorona_Grito_Alerta"); b.lloronaLlantoLoop = C("Llorona_Llanto_Loop");
            b.lloronaAturdida = C("Llorona_Aturdida"); b.lloronaAtrapa = C("Llorona_Atrapa");
            b.sombrasSusurrosLoop = C("Sombras_Susurros_Loop"); b.sombraAgarrar = C("Sombra_Agarrar"); b.sombraDisipar = C("Sombra_Disipar");
            b.uiMover = C("UI_Mover"); b.uiSeleccionar = C("UI_Seleccionar"); b.uiAtras = C("UI_Atras"); b.uiPausa = C("UI_Pausa"); b.uiRecuerdo = C("UI_Recuerdo_Desbloqueado");
            EditorUtility.SetDirty(b);
            return $"{_clips.Count} clips disponibles; mixer {(mixer != null ? "conectado" : "NO encontrado")}";
        }

        /// <summary>Nombra cada volumen expuesto según su grupo (VolMaster, VolMusica…), buscando por GUID.</summary>
        static void RepararVolumenesExpuestos(AudioMixer mixer)
        {
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var tCtrl = mixer.GetType();
            var prop = tCtrl.GetProperty("exposedParameters", F);
            var arr = (Array)prop.GetValue(mixer);
            foreach (var g in mixer.FindMatchingGroups(""))
            {
                var guid = g.GetType().GetMethod("GetGUIDForVolume", F).Invoke(g, null);
                for (int i = 0; i < arr.Length; i++)
                {
                    var el = arr.GetValue(i);
                    var fGuid = el.GetType().GetField("guid");
                    if (!Equals(fGuid.GetValue(el), guid)) continue;
                    el.GetType().GetField("name").SetValue(el, "Vol" + g.name);
                    arr.SetValue(el, i);
                }
            }
            prop.SetValue(mixer, arr);
            EditorUtility.SetDirty(mixer);
        }

        /// <summary>La distorsión de lente deja la imagen en negro con la cámara pixel-perfect: se quita.</summary>
        static string CorregirVolumenEbrio()
        {
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/Volumes/Volumen_Ebrio.asset");
            if (p == null) return "no existe";
            if (p.TryGet<LensDistortion>(out var ld)) { p.Remove<LensDistortion>(); AssetDatabase.RemoveObjectFromAsset(ld); UnityEngine.Object.DestroyImmediate(ld, true); }
            if (p.TryGet<ChromaticAberration>(out var ca)) ca.intensity.Override(1f);
            if (p.TryGet<ColorAdjustments>(out var c)) { c.saturation.Override(25f); c.hueShift.Override(12f); }
            EditorUtility.SetDirty(p);
            return "aberración cromática, color y viñeta (sin distorsión de lente)";
        }

        // ------------------------------------------------------------------ recuerdos
        static readonly (string id, string sprite, string titulo, string texto)[] Recuerdos =
        {
            ("foto_boda", "Recuerdo_FotoBoda", "La foto de boda", "Lupe sonreía como si el mundo entero cupiera en la puerta de esa iglesia. Le prometiste que nunca le faltaría nada."),
            ("dibujo_rosita", "Recuerdo_DibujoRosita", "El dibujo de Rosita", "Tres monitos de crayón tomados de la mano: papá, mamá y ella. Abajo, con letra chueca: «mi familia». Lo pegaste en la pared y ahí se quedó, esperándote."),
            ("primer_bano_hachi", "Recuerdo_PrimerBanoHachi", "El primer baño de Hachi", "Era un cachorro que cabía en la tina. Rosita reía empapada hasta las orejas y tú, por una tarde entera, no tuviste sed de nada."),
            ("paliacate", "Recuerdo_Paliacate", "El paliacate", "Rosita le amarró a Hachi su paliacate rojo: «para que nunca se pierda». Él nunca se lo quitó."),
            ("cosecha_padre", "Recuerdo_CosechaPadre", "La cosecha con mi padre", "Tu padre te enseñó a leer el cielo y a respetar la tierra. «Lo que se siembra, se cosecha, mijo»."),
            ("anillo_empenado", "Recuerdo_AnilloEmpenado", "El anillo empeñado", "Lo cambiaste por unas cuantas botellas. Lupe nunca preguntó dónde estaba. Su silencio dolió más que cualquier reclamo."),
            ("nacimiento_rosita", "Recuerdo_NacimientoRosita", "El nacimiento de Rosita", "La primera vez que la cargaste supiste que tu vida ya no era solo tuya."),
            ("cancion_cuna", "Recuerdo_CancionCuna", "La canción de cuna", "Lupe tarareaba junto a la ventana y la casa entera se quedaba quieta para escucharla."),
        };

        static CatalogoRecuerdos _catalogo;

        static string CrearCatalogo()
        {
            const string ruta = "Assets/Resources/CatalogoRecuerdos.asset";
            var c = AssetDatabase.LoadAssetAtPath<CatalogoRecuerdos>(ruta);
            if (c == null) { c = ScriptableObject.CreateInstance<CatalogoRecuerdos>(); AssetDatabase.CreateAsset(c, ruta); }
            c.recuerdos = Recuerdos.Select(r => new CatalogoRecuerdos.Recuerdo
            {
                id = r.id, titulo = r.titulo, texto = r.texto,
                ilustracion = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/Scenes/{r.sprite}.png"),
                icono = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/Props/Recuerdos/{r.sprite}.png"),
            }).ToArray();
            EditorUtility.SetDirty(c);
            _catalogo = c;
            return $"{c.recuerdos.Length} recuerdos con ilustración";
        }

        // ------------------------------------------------------------------ prefabs jugables
        static GameObject Instancia(string rutaPrefab)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
            if (p == null) throw new Exception("No existe " + rutaPrefab);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            return go;
        }

        static void CapaRec(GameObject go, int capa) { foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = capa; }

        static GameObject Guardar(GameObject go, string nombre)
        {
            Directory.CreateDirectory(PJ);
            var p = PrefabUtility.SaveAsPrefabAsset(go, $"{PJ}/{nombre}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return p;
        }

        static PhysicsMaterial2D SinFriccion()
        {
            const string ruta = "Assets/Settings/SinFriccion.physicsMaterial2D";
            var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(ruta);
            if (m == null) { m = new PhysicsMaterial2D("SinFriccion") { friction = 0f, bounciness = 0f }; AssetDatabase.CreateAsset(m, ruta); }
            return m;
        }

        static string CrearPrefabs()
        {
            var fxCopal = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/FX/FX_HumoCopal.prefab");
            var fxBrillo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/FX/FX_BrilloRecuerdo.prefab");
            var fxChispas = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/FX/FX_ChispasVeladora.prefab");
            var mat = SinFriccion();
            int n = 0;

            // Juan
            var juan = Instancia("Assets/Prefabs/Personajes/Juan.prefab");
            juan.name = "Juan";
            CapaRec(juan, Capa("Jugador"));
            juan.GetComponent<Collider2D>().sharedMaterial = mat;
            var rb = juan.GetComponent<Rigidbody2D>(); rb.gravityScale = 3; rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var farol = juan.AddComponent<Farol>();
            farol.luz = juan.GetComponentInChildren<Light2D>(true);
            farol.variante = juan.GetComponent<SpriteVariantSwap>();
            farol.intensidadBase = 1.7f;
            farol.luz.pointLightOuterRadius = 3.9f; farol.luz.pointLightInnerRadius = 0.4f; farol.luz.falloffIntensity = 0.45f;
            var jc = juan.AddComponent<JuanControlador>();
            jc.capaSuelo = MascaraSuelo; jc.farol = farol; jc.fxCopal = fxCopal;
            juan.AddComponent<AudioListener>();
            Guardar(juan, "Juan_Jugable"); n++;

            // Hachi
            var hachi = Instancia("Assets/Prefabs/Personajes/Hachi.prefab");
            hachi.name = "Hachi";
            CapaRec(hachi, Capa("Hachi"));
            hachi.GetComponent<Collider2D>().sharedMaterial = mat;
            hachi.AddComponent<HachiIA>().capaSuelo = MascaraSuelo;
            var luzHachi = new GameObject("BrilloEspiritu");                 // un leve resplandor: es un espíritu
            luzHachi.transform.SetParent(hachi.transform, false);
            luzHachi.transform.localPosition = new Vector3(0, 0.4f, 0);
            var lh = luzHachi.AddComponent<Light2D>(); lh.lightType = Light2D.LightType.Point; lh.color = new Color(0.75f, 0.8f, 1f);
            lh.intensity = 0.35f; lh.pointLightOuterRadius = 1.2f; lh.pointLightInnerRadius = 0.1f;
            Guardar(hachi, "Hachi_Jugable"); n++;

            // La Llorona
            var llo = Instancia("Assets/Prefabs/Enemigos/Llorona.prefab");
            llo.name = "La Llorona";
            CapaRec(llo, Capa("Enemigo"));
            foreach (var c in llo.GetComponents<Collider2D>()) c.isTrigger = true;
            llo.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            llo.AddComponent<LloronaIA>().capaSuelo = MascaraSuelo;
            Guardar(llo, "Llorona_Jugable"); n++;

            // Sombra
            var som = Instancia("Assets/Prefabs/Enemigos/Sombra.prefab");
            som.name = "Sombra";
            CapaRec(som, Capa("Enemigo"));
            foreach (var c in som.GetComponents<Collider2D>()) c.isTrigger = true;
            som.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            som.AddComponent<SombraIA>();
            Guardar(som, "Sombra_Jugable"); n++;

            // Altar
            var alt = Instancia("Assets/Prefabs/Objetos/Altar.prefab");
            CapaRec(alt, Capa("Interactuable"));
            alt.AddComponent<Altar>().accion = "Rezar y descansar";
            var zs = new GameObject("ZonaSegura"); zs.transform.SetParent(alt.transform, false);
            zs.AddComponent<ZonaSegura>().radio = 2.6f;
            if (fxChispas != null) ((GameObject)PrefabUtility.InstantiatePrefab(fxChispas, alt.transform)).transform.localPosition = new Vector3(0, 1.1f, 0);
            Guardar(alt, "Altar_Jugable"); n++;

            // Recogibles
            void Rec(string arte, string nombre, Recogible.Tipo tipo)
            {
                var go = Instancia(arte);
                go.name = nombre;
                CapaRec(go, Capa("Interactuable"));
                var bc = go.GetComponent<BoxCollider2D>(); bc.size = new Vector2(Mathf.Max(bc.size.x, 0.8f), Mathf.Max(bc.size.y, 1.2f)); bc.offset = new Vector2(0, bc.size.y / 2f);
                var r = go.AddComponent<Recogible>(); r.tipo = tipo;
                if (tipo == Recogible.Tipo.Recuerdo && fxBrillo != null)
                    ((GameObject)PrefabUtility.InstantiatePrefab(fxBrillo, go.transform)).transform.localPosition = new Vector3(0, 0.25f, 0);
                Guardar(go, nombre); n++;
            }
            Rec("Assets/Prefabs/Objetos/Recogibles/Lata_Petroleo.prefab", "Lata_Jugable", Recogible.Tipo.Lata);
            Rec("Assets/Prefabs/Objetos/Recogibles/Copal.prefab", "Copal_Jugable", Recogible.Tipo.Copal);
            Rec("Assets/Prefabs/Objetos/Recogibles/Botella.prefab", "Botella_Jugable", Recogible.Tipo.Botella);
            Rec("Assets/Prefabs/Objetos/Recuerdos/Recuerdo_DibujoRosita.prefab", "Recuerdo_Jugable", Recogible.Tipo.Recuerdo);

            // Escondites
            void Esc(string arte, string nombre, Escondite.Tipo tipo, bool respiracion)
            {
                var go = Instancia(arte);
                go.name = nombre;
                CapaRec(go, Capa("Interactuable"));
                var e = go.AddComponent<Escondite>();
                e.tipo = tipo; e.requiereRespiracion = respiracion; e.accion = "Esconderse";
                if (respiracion)
                {
                    var sr = go.GetComponent<SpriteRenderer>();
                    sr.color = new Color(0.85f, 0.95f, 1f);   // más húmedo, a la orilla del agua
                }
                Guardar(go, nombre); n++;
            }
            Esc("Assets/Prefabs/Objetos/Escondites/Escondite_Carrizal.prefab", "Carrizal_Jugable", Escondite.Tipo.Vegetacion, false);
            Esc("Assets/Prefabs/Objetos/Escondites/Escondite_Carrizal.prefab", "CarrizalRespiracion_Jugable", Escondite.Tipo.Vegetacion, true);
            {
                // carrizal bajo el agua: Juan se sumerge entre los juncos y debe contener la respiración
                var go = Instancia("Assets/Prefabs/Objetos/Escondites/Escondite_Carrizal.prefab");
                go.name = "CarrizalSumergido_Jugable";
                CapaRec(go, Capa("Interactuable"));
                var e = go.AddComponent<Escondite>();
                e.tipo = Escondite.Tipo.Vegetacion; e.requiereRespiracion = true; e.sumergido = true; e.accion = "Sumergirse";
                var sr = go.GetComponent<SpriteRenderer>();
                sr.color = new Color(0.7f, 0.85f, 1f);
                sr.sortingLayerName = "FrentePlano"; sr.sortingOrder = 4;
                Guardar(go, "CarrizalSumergido_Jugable"); n++;
            }
            Esc("Assets/Prefabs/Objetos/Escondites/Escondite_Barril.prefab", "Barril_Jugable", Escondite.Tipo.Barril, false);
            Esc("Assets/Prefabs/Objetos/Escondites/Escondite_Milpa.prefab", "Milpa_Jugable", Escondite.Tipo.Vegetacion, false);
            AssetDatabase.SaveAssets();
            return $"{n} prefabs en {PJ}";
        }

        static GameObject P(string nombre) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PJ}/{nombre}.prefab");
        static GameObject Deco(string ruta) => AssetDatabase.LoadAssetAtPath<GameObject>(ruta);

        static GameObject Poner(GameObject prefab, Vector3 pos, Transform padre, string nombre = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
            go.transform.position = pos;
            if (nombre != null) go.name = nombre;
            return go;
        }

        // ------------------------------------------------------------------ escenas: piezas comunes
        static (Camera cam, CamaraSeguimiento seg) CrearCamara(Color fondo)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var c = go.AddComponent<Camera>();
            c.orthographic = true; c.orthographicSize = 270f / PPU / 2f; c.backgroundColor = fondo; c.clearFlags = CameraClearFlags.SolidColor;
            go.transform.position = new Vector3(0, 2, -10);
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var ppc = go.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 32; ppc.refResolutionX = 480; ppc.refResolutionY = 270;
            var seg = go.AddComponent<CamaraSeguimiento>();
            return (c, seg);
        }

        static Volume CrearVolumen(string nombre, string perfil, float prioridad, float peso)
        {
            var v = new GameObject(nombre).AddComponent<Volume>();
            v.isGlobal = true; v.priority = prioridad; v.weight = peso;
            v.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>($"Assets/Settings/Volumes/{perfil}.asset");
            return v;
        }

        static Canvas CrearCanvas(string nombre, int orden)
        {
            var go = new GameObject(nombre, typeof(RectTransform));
            var cv = go.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay;
            cv.sortingOrder = orden;
            cv.pixelPerfect = true;
            var cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            cs.referencePixelsPerUnit = 32;
            go.AddComponent<GraphicRaycaster>();
            go.AddComponent<EscaladoPixel>();
            return cv;
        }

        static void CrearEventSystem()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        static CanvasGroup CrearFundido(Transform canvas, float alfa)
        {
            var img = UIFab.Fondo("Fundido", canvas, Color.black);
            var cg = img.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = alfa; cg.blocksRaycasts = alfa > 0.5f; cg.interactable = false;
            return cg;
        }

        // ------------------------------------------------------------------ Nivel 1
        static string ConstruirNivel1()
        {
            var lineas = File.ReadAllLines("Assets/Niveles/Nivel1_Mapa.txt").ToList();
            var filas = lineas.TakeWhile(l => l != "@pistas").Where(l => !l.StartsWith("# ")).ToList();
            int iP = lineas.IndexOf("@pistas"), iC = lineas.IndexOf("@persecucion");
            var pistas = lineas.Skip(iP + 1).Take(iC - iP - 1).ToList();
            string textoPersecucion = lineas.Count > iC + 1 ? lineas[iC + 1] : "";
            int alto = filas.Count, ancho = filas.Max(f => f.Length);
            char Cel(int x, int r) => r >= 0 && r < alto && x >= 0 && x < filas[r].Length ? filas[r][x] : ' ';
            int CY(int r) => 6 - r;                                         // fila del mapa -> celda y

            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var (cam, seg) = CrearCamara(new Color(0.08f, 0.09f, 0.14f));
            seg.minX = 0; seg.maxX = ancho; seg.minY = 1.6f; seg.maxY = 5f;

            var luzGlobal = new GameObject("Luz Global (noche del Entremedio)").AddComponent<Light2D>();
            luzGlobal.lightType = Light2D.LightType.Global; luzGlobal.intensity = 0.52f; luzGlobal.color = new Color(0.56f, 0.62f, 0.84f);

            CrearVolumen("Volumen Entremedio", "Volumen_Entremedio", 0, 1);
            var vHerido = CrearVolumen("Volumen Herido", "Volumen_Herido", 1, 0);
            var vEbrio = CrearVolumen("Volumen Ebrio", "Volumen_Ebrio", 2, 0);
            var vRecuerdo = CrearVolumen("Volumen Recuerdo", "Volumen_Recuerdo", 3, 0);

            // fondo con parallax
            var fondo = new GameObject("Fondo");
            var capasFondo = new[] { ("Nivel1_0_Cielo", 0f, "Fondo", 0), ("Nivel1_1_Cerros", 0.12f, "Fondo", 1), ("Nivel1_2_Arboleda", 0.3f, "Fondo", 2),
                                     ("Nivel1_3_Rio", 0.5f, "Fondo", 3), ("Nivel1_9_Neblina", 1.12f, "FrentePlano", 20) };
            foreach (var (nombre, factor, capa, orden) in capasFondo)
            {
                var go = new GameObject(nombre);
                go.transform.SetParent(fondo.transform);
                go.transform.position = new Vector3(8, nombre.Contains("Neblina") ? 0.4f : 2.1f, 0);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/Backgrounds/Nivel1/{nombre}.png");
                sr.drawMode = SpriteDrawMode.Tiled; sr.size = new Vector2(45f, 270f / PPU);
                sr.sortingLayerName = capa; sr.sortingOrder = orden;
                if (nombre.Contains("Neblina")) sr.color = new Color(1, 1, 1, 0.55f);
                var pc = go.AddComponent<ParallaxCapa>(); pc.factor = factor; pc.camara = cam.transform;
            }

            // tilemaps
            var grid = new GameObject("Grid").AddComponent<Grid>();
            Tilemap Mapa(string nombre, string capaOrden, int orden, int capaFisica, bool colision, bool efector = false)
            {
                var go = new GameObject(nombre);
                go.transform.SetParent(grid.transform);
                go.layer = capaFisica;
                var tm = go.AddComponent<Tilemap>();
                var tr = go.AddComponent<TilemapRenderer>(); tr.sortingLayerName = capaOrden; tr.sortingOrder = orden;
                if (colision)
                {
                    var tc = go.AddComponent<TilemapCollider2D>();
                    var rbt = go.AddComponent<Rigidbody2D>(); rbt.bodyType = RigidbodyType2D.Static;
                    if (efector)
                    {
                        tc.usedByEffector = true;
                        var ef = go.AddComponent<PlatformEffector2D>(); ef.useOneWay = true; ef.surfaceArc = 160;
                    }

                }
                return tm;
            }
            var suelo = Mapa("Suelo", "Escenario", 0, Capa("Suelo"), true);
            var plataformas = Mapa("Plataformas de madera", "Escenario", 1, Capa("Plataforma"), true, true);
            var agua = Mapa("Agua", "FrentePlano", 5, 0, false);
            agua.color = new Color(1, 1, 1, 0.68f);
            var tLodo = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/Rio/Rio_Lodo.asset");
            var tRoca = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/Rio/Rio_Roca.asset");
            var tAgua = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/Rio/Agua_Superficie.asset");
            var tPI = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/Comun/Plataforma_Izq.asset");
            var tPC = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/Comun/Plataforma_Centro.asset");
            var tPD = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/Comun/Plataforma_Der.asset");

            var raiz = new GameObject("Nivel").transform;
            Transform Grupo(string n) { var g = new GameObject(n).transform; g.SetParent(raiz); return g; }
            var gEnem = Grupo("Leyendas"); var gObj = Grupo("Objetos"); var gEsc = Grupo("Escondites"); var gDeco = Grupo("Decorado");
            var gZonas = Grupo("Zonas"); var gAltares = Grupo("Altares");

            GameObject juan = null, hachi = null;
            LloronaIA lloronaPersecucion = null;
            DisparadorZona persecucion = null;
            Altar altarInicial = null;
            int nAltar = 0, nPista = 0, nRecuerdo = 0;
            var rnd = new System.Random(7);
            string[] recuerdosNivel = { "dibujo_rosita", "primer_bano_hachi" };

            for (int r = 0; r < alto; r++)
                for (int x = 0; x < ancho; x++)
                {
                    char ch = Cel(x, r);
                    var cel = new Vector3Int(x, CY(r), 0);
                    var pie = new Vector3(x + 0.5f, CY(r), 0);
                    switch (ch)
                    {
                        case '#': suelo.SetTile(cel, tLodo); break;
                        case 'R': suelo.SetTile(cel, tRoca); break;
                        case '~': agua.SetTile(cel, tAgua); suelo.SetTile(cel + Vector3Int.down, tLodo); break;
                        case '=':
                            bool izq = Cel(x - 1, r) == '=', der = Cel(x + 1, r) == '=';
                            plataformas.SetTile(cel, izq && der ? tPC : (!izq ? tPI : tPD));
                            break;
                        case 'J': juan = Poner(P("Juan_Jugable"), pie, null, "Juan"); break;
                        case 'H': hachi = Poner(P("Hachi_Jugable"), pie + Vector3.up * 0.1f, null, "Hachi"); break;
                        case 'A':
                            nAltar++;
                            var a = Poner(P("Altar_Jugable"), pie, gAltares, $"Altar {nAltar}").GetComponent<Altar>();
                            a.id = $"altar_{nAltar}"; a.esInicio = nAltar == 1;
                            if (nAltar == 1) altarInicial = a;
                            break;
                        case 'L': Poner(P("Lata_Jugable"), pie, gObj, "Lata de petróleo"); break;
                        case 'C': Poner(P("Copal_Jugable"), pie + Vector3.up * 0.15f, gObj, "Copal"); break;
                        case 'B': Poner(P("Botella_Jugable"), pie, gObj, "Botella (tentación)"); break;
                        case '1':
                        case '2':
                        {
                            var id = recuerdosNivel[ch - '1'];
                            var dat = _catalogo.Buscar(id);
                            var go = Poner(P("Recuerdo_Jugable"), pie + Vector3.up * 0.2f, gObj, "Recuerdo: " + dat.titulo);
                            var rec = go.GetComponent<Recogible>();
                            rec.idRecuerdo = id; rec.titulo = dat.titulo; rec.texto = dat.texto; rec.ilustracion = dat.ilustracion;
                            if (dat.icono != null) go.GetComponent<SpriteRenderer>().sprite = dat.icono;
                            nRecuerdo++;
                            break;
                        }
                        case 'K': Poner(P("Carrizal_Jugable"), pie, gEsc, "Carrizal"); break;
                        case 'k': Poner(P("CarrizalRespiracion_Jugable"), pie, gEsc, "Carrizal (contener la respiración)"); break;
                        case 'w': Poner(P("CarrizalSumergido_Jugable"), pie + Vector3.down, gEsc, "Carrizal bajo el agua"); break;
                        case 'b': Poner(P("Barril_Jugable"), pie, gEsc, "Barril"); break;
                        case 'Y':
                        {
                            float li = x - 6, ld = x + 6;
                            for (int k = x - 1; k >= 0; k--) if (Cel(k, r) == 'y') { li = k + 0.5f; break; }
                            for (int k = x + 1; k < ancho; k++) if (Cel(k, r) == 'y') { ld = k + 0.5f; break; }
                            var l = Poner(P("Llorona_Jugable"), pie, gEnem, $"La Llorona ({li:0}–{ld:0})").GetComponent<LloronaIA>();
                            l.limiteIzq = li; l.limiteDer = ld;
                            break;
                        }
                        case 'X':
                        {
                            var l = Poner(P("Llorona_Jugable"), pie, gEnem, "La Llorona (persecución final)").GetComponent<LloronaIA>();
                            l.activaAlInicio = false; l.limiteIzq = x - 2; l.limiteDer = ancho;
                            l.velPersecucion = 4.6f; l.perderRastro = 16f;
                            lloronaPersecucion = l;
                            break;
                        }
                        case 'S': Poner(P("Sombra_Jugable"), pie, gEnem, "Sombra").GetComponent<SombraIA>().radioDeriva = 2.5f; break;
                        case '?':
                        {
                            var z = Zona(gZonas, $"Pista {nPista + 1}", pie, new Vector2(1f, 4f), DisparadorZona.Tipo.Pista);
                            z.texto = nPista < pistas.Count ? pistas[nPista] : ""; z.duracion = 7f;
                            nPista++;
                            break;
                        }
                        case 'P':
                        {
                            persecucion = Zona(gZonas, "Persecución final", pie, new Vector2(1f, 6f), DisparadorZona.Tipo.Persecucion);
                            persecucion.texto = textoPersecucion; persecucion.duracion = 4f;
                            persecucion.aparicionRelativa = new Vector2(-11f, 0f);
                            break;
                        }
                        case 'M': Zona(gZonas, "Meta: puerta del molino", pie, new Vector2(1.5f, 4f), DisparadorZona.Tipo.MetaNivel); break;
                        case 'T': Poner(Deco("Assets/Prefabs/Decorado/Arbol_Seco.prefab"), pie + new Vector3(0, -0.1f, 0), gDeco); break;
                        case 'c': Poner(Deco("Assets/Prefabs/Decorado/Choza_Pescador.prefab"), pie, gDeco); break;
                        case 't': Poner(Deco("Assets/Prefabs/Decorado/Tina_Bano.prefab"), pie, gDeco); break;
                        case 'r': Poner(Deco("Assets/Prefabs/Decorado/Roca_Rio.prefab"), pie + new Vector3(0, -1.05f, 0), gDeco).GetComponent<SpriteRenderer>().sortingLayerName = "FrentePlano"; break;
                        case 'j': Poner(Deco("Assets/Prefabs/Decorado/Juncos.prefab"), pie + new Vector3((float)(rnd.NextDouble() - 0.5) * 0.4f, Cel(x, r + 1) == '~' ? -1f : 0f, 0), gDeco); break;
                        case 'l': { var l = Poner(Deco("Assets/Prefabs/Decorado/Lirios_Agua.prefab"), pie + new Vector3(0, -0.2f, 0), gDeco); l.GetComponent<SpriteRenderer>().sortingLayerName = "FrentePlano"; l.GetComponent<SpriteRenderer>().sortingOrder = 6; break; }
                        case 's': Poner(Deco("Assets/Prefabs/Decorado/Letrero_Molino.prefab"), pie, gDeco); break;
                        case 'x': Poner(Deco("Assets/Prefabs/Decorado/Cruz_Camino.prefab"), pie, gDeco); break;
                        case 'p': Poner(Deco("Assets/Prefabs/Decorado/Piedras.prefab"), pie, gDeco); break;
                        case 'n': Poner(Deco("Assets/Prefabs/Objetos/Veladora.prefab"), pie, gDeco); break;
                        case 'O':
                        {
                            var mo = Poner(Deco("Assets/Prefabs/Decorado/Molino_Viejo.prefab"), pie, gDeco, "Molino viejo");
                            mo.GetComponent<SpriteRenderer>().sortingOrder = -1;
                            var ru = Poner(Deco("Assets/Prefabs/Decorado/Molino_Rueda.prefab"), pie + new Vector3(1.55f, 1.95f, 0), gDeco, "Rueda del molino");
                            ru.GetComponent<SpriteRenderer>().sortingOrder = -2;
                            break;
                        }
                    }
                }

            // zonas de agua (tramos continuos de ~)
            int gr = filas.FindIndex(f => f.Contains("~"));
            if (gr >= 0)
                for (int x = 0; x < ancho; x++)
                {
                    if (Cel(x, gr) != '~') continue;
                    int x0 = x;
                    while (x < ancho && (Cel(x, gr) == '~' || Cel(x, gr) == 'R' && Cel(x - 1, gr) == '~')) x++;
                    var z = new GameObject($"Agua {x0}–{x}");
                    z.transform.SetParent(gZonas);
                    z.transform.position = new Vector3((x0 + x) / 2f, CY(gr), 0);
                    var bc = z.AddComponent<BoxCollider2D>(); bc.isTrigger = true; bc.size = new Vector2(x - x0, 1.6f); bc.offset = new Vector2(0, 0.6f);
                    z.AddComponent<ZonaAgua>();
                }
            if (persecucion != null) persecucion.llorona = lloronaPersecucion;

            // neblina baja
            var neb = Deco("Assets/Prefabs/FX/FX_Neblina.prefab");
            for (float x = 10; x < ancho; x += 22) Poner(neb, new Vector3(x, 0.4f, 0), gDeco, "Neblina");

            // director y HUD
            var juego = new GameObject("Juego").AddComponent<Juego>();
            juego.altarInicial = altarInicial;
            juego.camara = seg;
            juego.volumenHerido = vHerido; juego.volumenEbrio = vEbrio; juego.volumenRecuerdo = vRecuerdo;
            juego.totalRecuerdos = nRecuerdo;
            seg.objetivo = juan != null ? juan.transform : null;
            if (juan != null) cam.transform.position = new Vector3(juan.transform.position.x + 7.5f, 2, -10);
            juego.Hud = ConstruirHUD();
            CrearEventSystem();

            EditorSceneManager.SaveScene(escena, $"Assets/Scenes/{Escenas.Nivel1}.unity");
            return $"{ancho}×{alto} celdas, {nAltar} altares, {nRecuerdo} recuerdos, {nPista} pistas, Juan {(juan != null ? "✔" : "✖")}, Hachi {(hachi != null ? "✔" : "✖")}";
        }

        static DisparadorZona Zona(Transform padre, string nombre, Vector3 pie, Vector2 tam, DisparadorZona.Tipo tipo)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre);
            go.transform.position = pie;
            var bc = go.AddComponent<BoxCollider2D>(); bc.isTrigger = true; bc.size = tam; bc.offset = new Vector2(0, tam.y / 2f);
            var z = go.AddComponent<DisparadorZona>(); z.tipo = tipo;
            return z;
        }


        // ------------------------------------------------------------------ pantalla de controles
        static readonly (string accion, string teclado, string mando)[] TablaControles =
        {
            ("Moverse", "A / D o flechas", "Stick izquierdo"),
            ("Mirar arriba / abajo", "W / S", "Stick izquierdo"),
            ("Correr (cansa y hace ruido)", "Shift (mantener)", "RT (mantener)"),
            ("Agacharse (silencio)", "C", "B"),
            ("Saltar / soltarse de una Sombra", "Espacio", "A"),
            ("Interactuar / esconderse", "E", "X"),
            ("Contener la respiración", "Mantener E", "Mantener X"),
            ("Encender o apagar el farol", "F", "Y"),
            ("Usar copal", "Q", "LB"),
            ("Hachi: ven / quieto", "R", "RB"),
            ("Pausa", "Esc", "Start"),
        };

        static GameObject CrearPanelControles(Transform cv, out Button volver)
        {
            Vector2 c = new Vector2(0.5f, 0.5f);
            Color oro = new Color(1f, 0.76f, 0.29f), gris = new Color(0.7f, 0.68f, 0.62f);
            var fondo = UIFab.Fondo("Controles", cv, new Color(0, 0, 0, 0.75f));
            var p = UIFab.Panel("Panel", fondo.transform, new Vector2(380, 236));
            UIFab.Texto("Titulo", p.transform, "Controles", c, new Vector2(0, 98), new Vector2(300, 16), 22, TextAlignmentOptions.Center, oro);
            float y = 72;
            UIFab.Texto("Accion", p.transform, "Acción", c, new Vector2(-82, y), new Vector2(180, 12), 11, TextAlignmentOptions.Left, oro);
            UIFab.Texto("Teclado", p.transform, "Teclado", c, new Vector2(64, y), new Vector2(100, 12), 11, TextAlignmentOptions.Center, oro);
            UIFab.Texto("Mando", p.transform, "Mando", c, new Vector2(146, y), new Vector2(80, 12), 11, TextAlignmentOptions.Center, oro);
            for (int i = 0; i < TablaControles.Length; i++)
            {
                var (a, t, m) = TablaControles[i];
                float yy = y - 15 - i * 13;
                UIFab.Texto("A" + i, p.transform, a, c, new Vector2(-82, yy), new Vector2(180, 12), 11, TextAlignmentOptions.Left);
                UIFab.Texto("T" + i, p.transform, t, c, new Vector2(64, yy), new Vector2(100, 12), 11, TextAlignmentOptions.Center, gris);
                UIFab.Texto("M" + i, p.transform, m, c, new Vector2(146, yy), new Vector2(80, 12), 11, TextAlignmentOptions.Center, gris);
            }
            volver = UIFab.Boton("Volver", p.transform, "Volver", c, new Vector2(0, -100));
            fondo.gameObject.SetActive(false);
            return fondo.gameObject;
        }

        // ------------------------------------------------------------------ diálogos, narración y títulos
        static DialogoUI CrearDialogo(Transform cv)
        {
            Vector2 c = new Vector2(0.5f, 0.5f), abajo = new Vector2(0.5f, 0f);
            var d = cv.gameObject.AddComponent<DialogoUI>();
            var caja = UIFab.Panel("Dialogo", cv, new Vector2(420, 62), Vector2.zero);
            var rt = caja.rectTransform; rt.anchorMin = rt.anchorMax = abajo; rt.anchoredPosition = new Vector2(0, 44);
            caja.raycastTarget = false;
            d.panelDialogo = caja.gameObject;
            d.nombre = UIFab.Texto("Nombre", caja.transform, "", new Vector2(0, 1), new Vector2(110, -17), new Vector2(200, 12), 11, TextAlignmentOptions.Left, DialogoUI.ColorJuan);
            d.texto = UIFab.Texto("Texto", caja.transform, "", c, new Vector2(0, -6), new Vector2(392, 28), 11, TextAlignmentOptions.TopLeft);
            d.continuar = UIFab.Texto("Continuar", caja.transform, "", new Vector2(1, 0), new Vector2(-36, 10), new Vector2(60, 12), 11, TextAlignmentOptions.Right, new Color(0.75f, 0.72f, 0.65f));

            var nar = UIFab.Fondo("Narracion", cv, Color.black);
            d.panelNarracion = nar.gameObject.AddComponent<CanvasGroup>();
            d.textoNarracion = UIFab.Texto("Texto", nar.transform, "", c, new Vector2(0, 6), new Vector2(380, 80), 11, TextAlignmentOptions.Center, new Color(0.86f, 0.84f, 0.8f));
            d.continuarNarracion = UIFab.Texto("Continuar", nar.transform, "", new Vector2(1, 0), new Vector2(-50, 14), new Vector2(80, 12), 11, TextAlignmentOptions.Right, new Color(0.6f, 0.58f, 0.55f));

            var tit = UIFab.Fondo("Titulo", cv, Color.black);
            d.panelTitulo = tit.gameObject.AddComponent<CanvasGroup>();
            d.titulo = UIFab.Texto("Titulo", tit.transform, "", c, new Vector2(0, 12), new Vector2(400, 24), 22, TextAlignmentOptions.Center, new Color(1f, 0.76f, 0.29f));
            d.subtitulo = UIFab.Texto("Subtitulo", tit.transform, "", c, new Vector2(0, -14), new Vector2(400, 14), 11, TextAlignmentOptions.Center, new Color(0.8f, 0.78f, 0.72f));
            caja.gameObject.SetActive(false); nar.gameObject.SetActive(false); tit.gameObject.SetActive(false);
            return d;
        }

        // ------------------------------------------------------------------ Prólogo: La casa vacía
        static GameObject Inspeccion(string prefab, Vector3 pos, Transform padre, string nombre, string accion, params string[] lineas)
        {
            var go = Poner(Deco(prefab), pos, padre, nombre);
            go.layer = Capa("Interactuable");
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sortingLayerName = "Props";
            var bc = go.GetComponent<BoxCollider2D>(); if (bc == null) bc = go.AddComponent<BoxCollider2D>();
            bc.isTrigger = true; bc.size = new Vector2(1.4f, 2.4f); bc.offset = new Vector2(0, 1.2f - (pos.y - Mathf.Floor(pos.y)));
            var i = go.AddComponent<Inspeccionable>();
            i.accion = accion; i.lineas = lineas;
            return go;
        }

        static string ConstruirPrologo()
        {
            var lineas = File.ReadAllLines("Assets/Niveles/Prologo_Mapa.txt").ToList();
            var filas = lineas.TakeWhile(l => l != "@pistas").Where(l => !l.StartsWith("# ")).ToList();
            int iP = lineas.IndexOf("@pistas"), iE = lineas.IndexOf("@eventos");
            var pistas = lineas.Skip(iP + 1).Take(iE - iP - 1).ToList();
            var eventos = lineas.Skip(iE + 1).Where(l => l.Trim().Length > 0).ToList();
            int alto = filas.Count, ancho = filas.Max(f => f.Length);
            char Cel(int x, int r) => r >= 0 && r < alto && x >= 0 && x < filas[r].Length ? filas[r][x] : ' ';
            int CY(int r) => 6 - r;

            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var (cam, seg) = CrearCamara(new Color(0.06f, 0.06f, 0.09f));
            seg.minX = 0; seg.maxX = 18; seg.minY = 1.6f; seg.maxY = 5f;
            var luz = new GameObject("Luz Global (atardecer detenido)").AddComponent<Light2D>();
            luz.lightType = Light2D.LightType.Global; luz.intensity = 0.55f; luz.color = new Color(0.72f, 0.62f, 0.78f);
            CrearVolumen("Volumen Entremedio", "Volumen_Entremedio", 0, 1);
            var vHerido = CrearVolumen("Volumen Herido", "Volumen_Herido", 1, 0);
            var vEbrio = CrearVolumen("Volumen Ebrio", "Volumen_Ebrio", 2, 0);
            var vRecuerdo = CrearVolumen("Volumen Recuerdo", "Volumen_Recuerdo", 3, 0);

            var fondo = new GameObject("Fondo");
            foreach (var (nombre, factor, capa, orden) in new[] { ("Rancho_0_Cielo", 0f, "Fondo", 0), ("Rancho_1_Capa", 0.12f, "Fondo", 1),
                         ("Rancho_2_Capa", 0.3f, "Fondo", 2), ("Rancho_3_Capa", 0.5f, "Fondo", 3), ("Rancho_9_Neblina", 1.12f, "FrentePlano", 20) })
            {
                var go = new GameObject(nombre);
                go.transform.SetParent(fondo.transform);
                go.transform.position = new Vector3(8, nombre.Contains("Neblina") ? 0.4f : 2.1f, 0);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/Backgrounds/Rancho/{nombre}.png");
                sr.drawMode = SpriteDrawMode.Tiled; sr.size = new Vector2(45f, 270f / PPU);
                sr.sortingLayerName = capa; sr.sortingOrder = orden;
                if (nombre.Contains("Neblina")) sr.color = new Color(1, 1, 1, 0.45f);
                var pc = go.AddComponent<ParallaxCapa>(); pc.factor = factor; pc.camara = cam.transform;
            }

            var grid = new GameObject("Grid").AddComponent<Grid>();
            Tilemap Mapa(string nombre, string capaOrden, int orden, int capaFisica, bool colision)
            {
                var go = new GameObject(nombre);
                go.transform.SetParent(grid.transform);
                go.layer = capaFisica;
                var tm = go.AddComponent<Tilemap>();
                var tr = go.AddComponent<TilemapRenderer>(); tr.sortingLayerName = capaOrden; tr.sortingOrder = orden;
                if (colision) { go.AddComponent<TilemapCollider2D>(); go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static; }
                return tm;
            }
            var paredesFondo = Mapa("Paredes del fondo", "Escenario", -5, 0, false);
            var suelo = Mapa("Suelo y paredes", "Escenario", 0, Capa("Suelo"), true);
            TileBase T(string n) => AssetDatabase.LoadAssetAtPath<TileBase>($"Assets/Tiles/{n}.asset");
            var tTierra = T("Rancho/Rancho_Tierra"); var tPiso = T("Rancho/Rancho_PisoMadera"); var tAdobe = T("Rancho/Rancho_Adobe");
            var tAdobeFondo = T("Rancho/Rancho_Adobe_Fondo"); var tTeja = T("Rancho/Rancho_Teja_Fondo") ?? T("Rancho/Rancho_Teja"); var tRoca = T("Rio/Rio_Roca");

            var raiz = new GameObject("Prologo").transform;
            Transform Grupo(string n) { var g = new GameObject(n).transform; g.SetParent(raiz); return g; }
            var gCasa = Grupo("Casa"); var gObj = Grupo("Objetos"); var gDeco = Grupo("Decorado"); var gZonas = Grupo("Zonas"); var gEnem = Grupo("Sombras");

            GameObject juan = null, hachi = null;
            Transform exterior = null;
            SombraIA sombra = null;
            int nPista = 0, nEvento = 0;
            for (int r = 0; r < alto; r++)
                for (int x = 0; x < ancho; x++)
                {
                    char ch = Cel(x, r);
                    var cel = new Vector3Int(x, CY(r), 0);
                    var pie = new Vector3(x + 0.5f, CY(r), 0);
                    // detrás de los objetos de la casa también va pared
                    bool interior = x >= 2 && x <= 16 && r >= 1 && r <= 6, fachada = x >= 23 && x <= 28 && r >= 3 && r <= 6;
                    if ((interior || fachada) && ch != 'w') paredesFondo.SetTile(cel, tAdobeFondo);
                    switch (ch)
                    {
                        case '#': suelo.SetTile(cel, tTierra); break;
                        case 'F': suelo.SetTile(cel, tPiso); break;
                        case 'W': suelo.SetTile(cel, tAdobe); break;
                        case 'w': paredesFondo.SetTile(cel, tAdobeFondo); break;
                        case 't': paredesFondo.SetTile(cel, tTeja); break;
                        case 'R': suelo.SetTile(cel, tRoca); break;
                        case 'J': juan = Poner(P("Juan_Jugable"), pie, null, "Juan"); break;
                        case 'H': hachi = Poner(P("Hachi_Jugable"), pie + Vector3.up * 0.1f, null, "Hachi"); break;
                        case 'A':
                        {
                            var a = Poner(P("Altar_Jugable"), pie, gObj, "Altar en el camino").GetComponent<Altar>();
                            a.id = "altar_prologo";
                            break;
                        }
                        case 'L': Poner(P("Lata_Jugable"), pie, gObj, "Lata de petróleo"); break;
                        case '1':
                        {
                            var dat = _catalogo.Buscar("foto_boda");
                            var go = Poner(P("Recuerdo_Jugable"), pie + Vector3.up * 0.2f, gObj, "Recuerdo: " + dat.titulo);
                            var rec = go.GetComponent<Recogible>();
                            rec.idRecuerdo = dat.id; rec.titulo = dat.titulo; rec.texto = dat.texto; rec.ilustracion = dat.ilustracion;
                            if (dat.icono != null) go.GetComponent<SpriteRenderer>().sprite = dat.icono;
                            break;
                        }
                        case 'm': Poner(P("Milpa_Jugable"), pie, gObj, "Milpa"); break;
                        case 'b': Poner(P("Barril_Jugable"), pie, gObj, "Barril"); break;
                        case 'S':
                            sombra = Poner(P("Sombra_Jugable"), pie, gEnem, "Sombra").GetComponent<SombraIA>();
                            sombra.radioDeriva = 2f;
                            break;
                        case 'k':
                        {
                            Poner(Deco("Assets/Prefabs/Objetos/Charco.prefab"), pie, gDeco, "Charco");
                            var z = new GameObject("Charco (ruido)"); z.transform.SetParent(gZonas); z.transform.position = pie;
                            var bc = z.AddComponent<BoxCollider2D>(); bc.isTrigger = true; bc.size = new Vector2(1.2f, 1f); bc.offset = new Vector2(0, 0.5f);
                            z.AddComponent<ZonaAgua>();
                            break;
                        }
                        case 'c':
                        {
                            var cama = Poner(Deco("Assets/Prefabs/Objetos/Escondites/Escondite_Cama.prefab"), pie, gCasa, "Cama");
                            foreach (var col in cama.GetComponents<Collider2D>()) UnityEngine.Object.DestroyImmediate(col);
                            cama.GetComponent<SpriteRenderer>().sortingLayerName = "Props";
                            break;
                        }
                        case 'r':
                            Inspeccion("Assets/Prefabs/Decorado/Reloj_Detenido.prefab", pie + new Vector3(0, 1.7f, 0), gCasa, "Reloj detenido", "Examinar el reloj",
                                "El reloj se paró a las tres y treinta y tres.", "Juraría que anoche lo oí andar... creo.");
                            break;
                        case 'q':
                            Poner(Deco("Assets/Prefabs/Decorado/Silla.prefab"), pie + new Vector3(-1.1f, 0, 0), gCasa, "Silla");
                            Inspeccion("Assets/Prefabs/Decorado/Mesa_Comida.prefab", pie, gCasa, "Mesa con la comida servida", "Examinar la mesa",
                                "La comida sigue servida... y todavía está caliente.", "¿Lupe? ¡Lupe! ¿Dónde se metieron?");
                            break;
                        case 'f':
                            Inspeccion("Assets/Prefabs/Decorado/Cuadro_Familia.prefab", pie + new Vector3(0, 1.8f, 0), gCasa, "Cuadro de la familia", "Examinar el cuadro",
                                "Lupe, Rosita y yo, en la feria del pueblo.", "Ella quería otra foto este año... y yo no llegué.");
                            break;
                        case 'v':
                            Inspeccion("Assets/Prefabs/Decorado/Ventana.prefab", pie + new Vector3(0, 1.2f, 0), gCasa, "Ventana", "Asomarse",
                                "Ya debería ser de noche, pero el cielo no termina de oscurecer.", "Allá afuera no se mueve ni una hoja.");
                            break;
                        case 'D':
                        {
                            var p = Poner(Deco("Assets/Prefabs/Objetos/Puerta.prefab"), pie, gCasa, "Puerta (salir)");
                            p.layer = Capa("Interactuable");
                            p.GetComponent<SpriteRenderer>().sortingLayerName = "Props";
                            p.AddComponent<PuertaPrologo>().accion = "Salir de la casa";
                            break;
                        }
                        case 'u': Poner(Deco("Assets/Prefabs/Objetos/Puerta.prefab"), pie, gDeco, "Puerta de la casa (fachada)").GetComponent<SpriteRenderer>().sortingLayerName = "Escenario"; break;
                        case 'o': exterior = new GameObject("Punto exterior").transform; exterior.position = pie; exterior.SetParent(raiz); break;
                        case '?':
                        {
                            var z = Zona(gZonas, $"Pista {nPista + 1}", pie, new Vector2(1f, 4f), DisparadorZona.Tipo.Pista);
                            z.texto = nPista < pistas.Count ? pistas[nPista] : ""; z.duracion = 7f;
                            nPista++;
                            break;
                        }
                        case 'e':
                        {
                            var id = nEvento < eventos.Count ? eventos[nEvento] : "";
                            var z = Zona(gZonas, $"Evento: {id}", pie, new Vector2(1f, 6f), DisparadorZona.Tipo.Evento);
                            z.evento = id;
                            nEvento++;
                            break;
                        }
                        case 'g': Poner(Deco("Assets/Prefabs/Objetos/Escondites/Escondite_Maguey.prefab"), pie, gDeco, "Maguey"); break;
                        case 'T': Poner(Deco("Assets/Prefabs/Decorado/Arbol_Seco.prefab"), pie + new Vector3(0, -0.1f, 0), gDeco); break;
                        case 'x': Poner(Deco("Assets/Prefabs/Decorado/Cruz_Camino.prefab"), pie, gDeco); break;
                        case 'p': Poner(Deco("Assets/Prefabs/Decorado/Piedras.prefab"), pie, gDeco); break;
                        case 'n': Poner(Deco("Assets/Prefabs/Objetos/Veladora.prefab"), pie, gDeco); break;
                    }
                }
            // los magueyes del prólogo son solo decorado
            foreach (var mg in gDeco.GetComponentsInChildren<Transform>().Where(t => t.name == "Maguey"))
                foreach (var col in mg.GetComponents<Collider2D>()) UnityEngine.Object.DestroyImmediate(col);
            var neb = Deco("Assets/Prefabs/FX/FX_Neblina.prefab");
            for (float x = 34; x < ancho; x += 22) Poner(neb, new Vector3(x, 0.4f, 0), gDeco, "Neblina");

            var juego = new GameObject("Juego").AddComponent<Juego>();
            juego.nombreNivel = "Prólogo: La casa vacía";
            juego.camara = seg;
            juego.volumenHerido = vHerido; juego.volumenEbrio = vEbrio; juego.volumenRecuerdo = vRecuerdo;
            juego.totalRecuerdos = 1;
            juego.audioPorDefecto = false; juego.musicaAdaptativa = false; juego.mostrarNombreAlInicio = false;
            seg.objetivo = juan != null ? juan.transform : null;
            juego.Hud = ConstruirHUD();

            var dir = new GameObject("Guion del prólogo").AddComponent<PrologoDirector>();
            dir.hachi = hachi; dir.puntoExterior = exterior; dir.sombraTutorial = sombra; dir.camara = seg;
            dir.interiorMinX = 0; dir.interiorMaxX = 18; dir.exteriorMinX = 22.5f; dir.exteriorMaxX = ancho;
            CrearEventSystem();
            EditorSceneManager.SaveScene(escena, $"Assets/Scenes/{Escenas.Prologo}.unity");
            return $"{ancho}×{alto} celdas, {nPista} pistas, {nEvento} eventos, Juan {(juan != null ? "✔" : "✖")}, Hachi {(hachi != null ? "✔" : "✖")}, Sombra {(sombra != null ? "✔" : "✖")}";
        }

        // ------------------------------------------------------------------ HUD del nivel
        /// <summary>
        /// Agrega al HUD (si aún no los tiene) la barra de estamina sobre los iconos y el relleno del paliacate que se
        /// llena con la recarga del ladrido. Sirve también para actualizar escenas ya construidas.
        /// </summary>
        public static string CompletarHUD(HUD hud)
        {
            var cv = hud.transform;
            Vector2 abIzq = Vector2.zero, centro = new Vector2(0.5f, 0.5f);
            var hechos = new List<string>();
            if (hud.paliacateRelleno == null && hud.paliacate != null)
            {
                var pal = UIFab.Imagen("PaliacateRelleno", cv, UIFab.S("HUD_Paliacate"), abIzq, hud.paliacate.rectTransform.anchoredPosition);
                pal.type = Image.Type.Filled; pal.fillMethod = Image.FillMethod.Vertical; pal.fillOrigin = (int)Image.OriginVertical.Bottom;
                pal.transform.SetSiblingIndex(hud.paliacate.transform.GetSiblingIndex() + 1);
                hud.paliacate.sprite = UIFab.S("HUD_Paliacate_Recarga");
                hud.paliacateRelleno = pal;
                hechos.Add("paliacate");
            }
            if (hud.barraEstamina == null)
            {
                var marco = UIFab.Imagen("Estamina", cv, UIFab.S("HUD_Respiracion_Marco"), abIzq, new Vector2(50, 28), new Vector2(50, 6), Image.Type.Sliced);
                var rel = UIFab.Imagen("Relleno", marco.transform, UIFab.S("HUD_Estamina_Relleno"), centro, Vector2.zero, new Vector2(48, 4));
                rel.type = Image.Type.Filled; rel.fillMethod = Image.FillMethod.Horizontal; rel.fillOrigin = (int)Image.OriginHorizontal.Left;
                rel.color = new Color(1f, 0.85f, 0.45f);
                var grupo = marco.gameObject.AddComponent<CanvasGroup>();
                grupo.alpha = 0f; grupo.interactable = false; grupo.blocksRaycasts = false;
                hud.barraEstamina = grupo; hud.estaminaRelleno = rel;
                hechos.Add("estamina");
            }
            if (hud.botonFinSiguiente == null && hud.panelFin != null && hud.botonFinMenu != null)
            {
                var sig = UIFab.Boton("Siguiente", hud.panelFin.transform, "Continuar", centro, new Vector2(0, -72));
                sig.transform.SetSiblingIndex(hud.botonFinMenu.transform.GetSiblingIndex());
                hud.botonFinSiguiente = sig;
                hechos.Add("botón Continuar del final");
            }
            EditorUtility.SetDirty(hud);
            return hechos.Count > 0 ? string.Join(", ", hechos) : "ya estaba completo";
        }

        static HUD ConstruirHUD()
        {
            var cv = CrearCanvas("HUD", 10).transform;
            var hud = cv.gameObject.AddComponent<HUD>();
            Vector2 abIzq = new Vector2(0, 0), arriba = new Vector2(0.5f, 1), abajo = new Vector2(0.5f, 0), centro = new Vector2(0.5f, 0.5f);

            // farol, copal y paliacate (esquina inferior izquierda)
            UIFab.Imagen("Farol", cv, UIFab.S("HUD_Farol_Marco"), abIzq, new Vector2(16, 17));
            var relleno = UIFab.Imagen("FarolRelleno", cv, UIFab.S("HUD_Farol_Relleno"), abIzq, new Vector2(16, 17));
            relleno.type = Image.Type.Filled; relleno.fillMethod = Image.FillMethod.Vertical; relleno.fillOrigin = (int)Image.OriginVertical.Bottom;
            relleno.transform.SetAsLastSibling();      // el relleno va sobre el vidrio del marco
            hud.farolRelleno = relleno;
            hud.copal = new[] { UIFab.Imagen("Copal1", cv, UIFab.S("HUD_Copal_Vacio"), abIzq, new Vector2(34, 14)),
                                UIFab.Imagen("Copal2", cv, UIFab.S("HUD_Copal_Vacio"), abIzq, new Vector2(47, 14)) };
            hud.copalLleno = UIFab.S("HUD_Copal"); hud.copalVacio = UIFab.S("HUD_Copal_Vacio");
            hud.paliacate = UIFab.Imagen("Paliacate", cv, UIFab.S("HUD_Paliacate"), abIzq, new Vector2(64, 14));
            hud.paliacateListo = UIFab.S("HUD_Paliacate"); hud.paliacateRecarga = UIFab.S("HUD_Paliacate_Recarga");
            CompletarHUD(hud);

            // barra de respiración
            var barra = UIFab.Imagen("Respiracion", cv, UIFab.S("HUD_Respiracion_Marco"), abajo, new Vector2(0, 62), new Vector2(60, 8), Image.Type.Sliced);
            var rel = UIFab.Imagen("Relleno", barra.transform, UIFab.S("HUD_Respiracion_Relleno"), centro, Vector2.zero, new Vector2(56, 4));
            rel.type = Image.Type.Filled; rel.fillMethod = Image.FillMethod.Horizontal;
            UIFab.Texto("Texto", barra.transform, "Mantén E (X) para contener la respiración", centro, new Vector2(0, 9), new Vector2(240, 12), 11);
            hud.barraRespiracion = barra.gameObject; hud.respiracionRelleno = rel;

            // aviso de interacción
            var aviso = UIFab.Rect("Aviso", cv, abajo, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(200, 16)).gameObject;
            var tecla = UIFab.Imagen("Tecla", aviso.transform, UIFab.S("Boton_Normal"), new Vector2(0, 0.5f), new Vector2(30, 0), new Vector2(16, 14), Image.Type.Sliced);
            hud.avisoTecla = UIFab.Texto("TextoTecla", tecla.transform, "E", centro, new Vector2(0, -1), new Vector2(40, 14), 11, TextAlignmentOptions.Center, new Color(1f, 0.76f, 0.29f));
            hud.avisoTexto = UIFab.Texto("TextoAccion", aviso.transform, "Interactuar", new Vector2(0, 0.5f), new Vector2(120, -1), new Vector2(150, 14), 11, TextAlignmentOptions.Left);
            hud.avisoTexto.fontStyle = FontStyles.Normal;
            hud.aviso = aviso;

            // pistas (arriba) y mensajes (abajo a la derecha)
            hud.pista = UIFab.Texto("Pista", cv, "", arriba, new Vector2(0, -26), new Vector2(400, 36), 11);
            hud.mensaje = UIFab.Texto("Mensaje", cv, "", new Vector2(1, 0), new Vector2(-110, 14), new Vector2(210, 24), 11, TextAlignmentOptions.BottomRight, new Color(0.85f, 0.8f, 0.7f));

            // recuerdo
            var pr = UIFab.Fondo("Recuerdo", cv, new Color(0.05f, 0.04f, 0.03f, 0.96f));
            var cgR = pr.gameObject.AddComponent<CanvasGroup>();
            hud.panelRecuerdo = cgR;
            hud.recuerdoImagen = UIFab.Imagen("Ilustracion", pr.transform, null, centro, new Vector2(0, 32), new Vector2(320, 180));
            hud.recuerdoImagen.preserveAspect = true;
            hud.recuerdoTitulo = UIFab.Texto("Titulo", pr.transform, "", centro, new Vector2(0, -70), new Vector2(400, 14), 11, TextAlignmentOptions.Center, new Color(1f, 0.76f, 0.29f));
            hud.recuerdoTexto = UIFab.Texto("Texto", pr.transform, "", centro, new Vector2(0, -96), new Vector2(380, 34), 11);
            hud.recuerdoContinuar = UIFab.Texto("Continuar", pr.transform, "", new Vector2(1, 0), new Vector2(-70, 10), new Vector2(130, 12), 11, TextAlignmentOptions.Right, new Color(0.7f, 0.66f, 0.58f));

            // pausa y opciones
            var pausa = UIFab.Fondo("Pausa", cv, new Color(0, 0, 0, 0.6f));
            var pp = UIFab.Panel("Panel", pausa.transform, new Vector2(180, 150));
            UIFab.Texto("Titulo", pp.transform, "Pausa", centro, new Vector2(0, 52), new Vector2(160, 16), 22, TextAlignmentOptions.Center, new Color(1f, 0.76f, 0.29f));
            hud.botonReanudar = UIFab.Boton("Reanudar", pp.transform, "Reanudar", centro, new Vector2(0, 22));
            hud.botonOpciones = UIFab.Boton("Opciones", pp.transform, "Opciones", centro, new Vector2(0, 0));
            hud.botonControles = UIFab.Boton("Controles", pp.transform, "Controles", centro, new Vector2(0, -22));
            hud.botonMenu = UIFab.Boton("Menu", pp.transform, "Menú principal", centro, new Vector2(0, -44));
            UIFab.NavegacionVertical(hud.botonReanudar, hud.botonOpciones, hud.botonControles, hud.botonMenu);
            hud.panelPausa = pausa.gameObject;
            var opc = UIFab.Fondo("Opciones", cv, new Color(0, 0, 0, 0.6f));
            var po = UIFab.Panel("Panel", opc.transform, new Vector2(240, 180));
            UIFab.Texto("Titulo", po.transform, "Opciones", centro, new Vector2(0, 70), new Vector2(200, 16), 22, TextAlignmentOptions.Center, new Color(1f, 0.76f, 0.29f));
            hud.volumenes = CrearDeslizadores(po.transform, 46);
            hud.botonVolver = UIFab.Boton("Volver", po.transform, "Volver", centro, new Vector2(0, -68));
            UIFab.NavegacionVertical(hud.volumenes.Cast<Selectable>().Append(hud.botonVolver).ToArray());
            hud.panelOpciones = opc.gameObject;
            hud.panelControles = CrearPanelControles(cv, out var volverControles);
            hud.botonVolverControles = volverControles;

            // fin del nivel
            var fin = UIFab.Fondo("FinNivel", cv, new Color(0.03f, 0.03f, 0.05f, 1f));
            UIFab.Imagen("Logo", fin.transform, UIFab.S("Logo_SendaDeAnimas"), centro, new Vector2(0, 108));
            hud.finTitulo = UIFab.Texto("Titulo", fin.transform, "", centro, new Vector2(0, 70), new Vector2(400, 30), 11, TextAlignmentOptions.Center, new Color(1f, 0.76f, 0.29f));
            // resumen dinámico (ResumenNivel): hasta 8 renglones
            hud.finResumen = UIFab.Texto("Resumen", fin.transform, "", centro, new Vector2(0, -4), new Vector2(450, 104), 11);
            hud.botonFinMenu = UIFab.Boton("Menu", fin.transform, "Menú principal", centro, new Vector2(0, -72));
            hud.botonFinRepetir = UIFab.Boton("Repetir", fin.transform, "Jugar de nuevo", centro, new Vector2(0, -94));
            UIFab.NavegacionVertical(hud.botonFinMenu, hud.botonFinRepetir);
            hud.panelFin = fin.gameObject;

            hud.fundido = CrearFundido(cv, 1f);
            CrearDialogo(cv);          // diálogos, narración y títulos van encima del fundido
            return hud;
        }

        static Slider[] CrearDeslizadores(Transform padre, float y0)
        {
            string[] etiquetas = { "General", "Música", "Efectos", "Ambiente", "Voces", "Interfaz" };
            var s = new Slider[etiquetas.Length];
            for (int i = 0; i < etiquetas.Length; i++)
                s[i] = UIFab.Deslizador("Vol_" + etiquetas[i], padre, etiquetas[i], new Vector2(0.5f, 0.5f), new Vector2(0, y0 - i * 17));
            return s;
        }

        // ------------------------------------------------------------------ menú principal
        static string ConstruirMenu()
        {
            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var (cam, seg) = CrearCamara(Color.black);
            UnityEngine.Object.DestroyImmediate(seg);
            cam.gameObject.AddComponent<AudioListener>();
            var cv = CrearCanvas("Menu", 0).transform;
            var menu = cv.gameObject.AddComponent<MenuPrincipal>();
            Vector2 c = new Vector2(0.5f, 0.5f);
            var portada = UIFab.Imagen("Portada", cv, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Scenes/Portada.png"), c, Vector2.zero, new Vector2(480, 270));
            portada.color = new Color(0.75f, 0.75f, 0.8f);
            var arf = portada.gameObject.AddComponent<AspectRatioFitter>();          // llena cualquier resolución
            arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; arf.aspectRatio = 16f / 9f;
            Color oro = new Color(1f, 0.76f, 0.29f);

            // advertencia de contenido (GDD 6.5)
            var adv = UIFab.Fondo("Advertencia", cv, Color.black);
            UIFab.Texto("Titulo", adv.transform, "Advertencia de contenido", c, new Vector2(0, 60), new Vector2(400, 20), 22, TextAlignmentOptions.Center, oro);
            UIFab.Texto("Texto", adv.transform, "Senda de Ánimas contiene escenas de terror, muerte y consumo de alcohol como tema central.\n\nEs una historia sobre las adicciones y sobre volver con la familia.",
                        c, new Vector2(0, 8), new Vector2(380, 70), 11);
            menu.textoAdvertenciaContinuar = UIFab.Texto("Continuar", adv.transform, "", c, new Vector2(0, -80), new Vector2(380, 14), 11, TextAlignmentOptions.Center, new Color(0.7f, 0.66f, 0.6f));
            menu.panelAdvertencia = adv.gameObject;

            // principal
            var prin = UIFab.Estirar("Principal", cv);
            UIFab.Imagen("Logo", prin, UIFab.S("Logo_SendaDeAnimas"), c, new Vector2(0, 88));
            UIFab.Imagen("Subtitulo", prin, UIFab.S("Logo_Subtitulo"), c, new Vector2(0, 62));
            float y = 28, bx = 150, paso = 19;
            menu.botonNueva = UIFab.Boton("Nueva", prin, "Nueva partida", c, new Vector2(bx, y));
            menu.botonContinuar = UIFab.Boton("Continuar", prin, "Continuar", c, new Vector2(bx, y - paso));
            menu.botonOpciones = UIFab.Boton("Opciones", prin, "Opciones", c, new Vector2(bx, y - paso * 2));
            menu.botonControles = UIFab.Boton("Controles", prin, "Controles", c, new Vector2(bx, y - paso * 3));
            menu.botonGaleria = UIFab.Boton("Galeria", prin, "Galería de recuerdos", c, new Vector2(bx, y - paso * 4));
            menu.botonCreditos = UIFab.Boton("Creditos", prin, "Créditos", c, new Vector2(bx, y - paso * 5));
            menu.botonSalir = UIFab.Boton("Salir", prin, "Salir", c, new Vector2(bx, y - paso * 6));
            UIFab.NavegacionVertical(menu.botonNueva, menu.botonContinuar, menu.botonOpciones, menu.botonControles, menu.botonGaleria, menu.botonCreditos, menu.botonSalir);
            menu.panelPrincipal = prin.gameObject;

            // opciones
            var opc = UIFab.Fondo("Opciones", cv, new Color(0, 0, 0, 0.7f));
            var po = UIFab.Panel("Panel", opc.transform, new Vector2(240, 180));
            UIFab.Texto("Titulo", po.transform, "Opciones", c, new Vector2(0, 70), new Vector2(200, 16), 22, TextAlignmentOptions.Center, oro);
            menu.volumenes = CrearDeslizadores(po.transform, 46);
            menu.botonVolverOpciones = UIFab.Boton("Volver", po.transform, "Volver", c, new Vector2(0, -68));
            UIFab.NavegacionVertical(menu.volumenes.Cast<Selectable>().Append(menu.botonVolverOpciones).ToArray());
            menu.panelOpciones = opc.gameObject;

            // galería
            var gal = UIFab.Fondo("Galeria", cv, new Color(0.03f, 0.03f, 0.05f, 0.95f));
            UIFab.Texto("Titulo", gal.transform, "Galería de recuerdos", c, new Vector2(0, 108), new Vector2(300, 16), 22, TextAlignmentOptions.Center, oro);
            menu.ranurasGaleria = new Button[8];
            for (int i = 0; i < 8; i++)
            {
                var pos = new Vector2(-165 + (i % 4) * 110, 50 - (i / 4) * 82);
                var marco = UIFab.Boton($"Recuerdo{i + 1}", gal.transform, "", c, pos, new Vector2(100, 62));
                UnityEngine.Object.DestroyImmediate(marco.transform.Find("Etiqueta").gameObject);
                UIFab.Imagen("Miniatura", marco.transform, UIFab.S("Galeria_Bloqueado"), c, Vector2.zero, new Vector2(92, 52));
                menu.ranurasGaleria[i] = marco;
            }
            menu.botonVolverGaleria = UIFab.Boton("Volver", gal.transform, "Volver", c, new Vector2(0, -112));
            menu.galeriaBloqueado = UIFab.S("Galeria_Bloqueado");
            for (int i = 0; i < 8; i++)
            {
                var n = new Navigation { mode = Navigation.Mode.Explicit };
                n.selectOnLeft = menu.ranurasGaleria[(i % 4 == 0) ? i + 3 : i - 1];
                n.selectOnRight = menu.ranurasGaleria[(i % 4 == 3) ? i - 3 : i + 1];
                n.selectOnUp = i < 4 ? (Selectable)menu.botonVolverGaleria : menu.ranurasGaleria[i - 4];
                n.selectOnDown = i < 4 ? menu.ranurasGaleria[i + 4] : (Selectable)menu.botonVolverGaleria;
                menu.ranurasGaleria[i].navigation = n;
            }
            var nv = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = menu.ranurasGaleria[4], selectOnDown = menu.ranurasGaleria[0] };
            menu.botonVolverGaleria.navigation = nv;
            menu.panelGaleria = gal.gameObject;
            var ver = UIFab.Fondo("VerRecuerdo", gal.transform, new Color(0.02f, 0.02f, 0.02f, 0.97f));
            menu.verRecuerdoImagen = UIFab.Imagen("Ilustracion", ver.transform, null, c, new Vector2(0, 36), new Vector2(320, 180));
            menu.verRecuerdoImagen.preserveAspect = true;
            menu.verRecuerdoTitulo = UIFab.Texto("Titulo", ver.transform, "", c, new Vector2(0, -66), new Vector2(400, 14), 11, TextAlignmentOptions.Center, oro);
            menu.verRecuerdoTexto = UIFab.Texto("Texto", ver.transform, "", c, new Vector2(0, -90), new Vector2(380, 30), 11);
            menu.botonCerrarRecuerdo = UIFab.Boton("Cerrar", ver.transform, "Cerrar", c, new Vector2(0, -118));
            menu.panelVerRecuerdo = ver.gameObject;

            menu.panelControles = CrearPanelControles(cv, out var volverControles);
            menu.botonVolverControles = volverControles;

            // créditos (con mensaje de apoyo, GDD 6.5)
            var cre = UIFab.Fondo("Creditos", cv, new Color(0.03f, 0.03f, 0.05f, 0.95f));
            UIFab.Texto("Titulo", cre.transform, "Créditos", c, new Vector2(0, 108), new Vector2(300, 16), 22, TextAlignmentOptions.Center, oro);
            UIFab.Texto("Texto", cre.transform,
                "Senda de Ánimas\nDiseño, programación, arte y audio: Gilberto Fabián Correa González\nUniversidad Tecnológica del Norte de Guanajuato · Creación de Videojuegos\n\n" +
                "El arte en pixel, la fuente Senda Pixel, la música y los efectos de sonido fueron generados por código para este proyecto.\nHecho con Unity 6.\n\n" +
                "Si tú o alguien cercano necesita ayuda con el alcohol u otras adicciones, llama a la Línea de la Vida: 800 911 2000 (gratuita, las 24 horas).\nNadie tiene que recorrer su senda solo.",
                c, new Vector2(0, 4), new Vector2(420, 180), 11);
            menu.botonVolverCreditos = UIFab.Boton("Volver", cre.transform, "Volver", c, new Vector2(0, -112));
            menu.panelCreditos = cre.gameObject;

            menu.fundido = CrearFundido(cv, 1f);
            CrearEventSystem();
            EditorSceneManager.SaveScene(escena, $"Assets/Scenes/{Escenas.Menu}.unity");
            return "advertencia, menú, opciones, controles, galería y créditos";
        }

        static string ConfigurarBuild()
        {
            var escenas = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene($"Assets/Scenes/{Escenas.Menu}.unity", true),
                new EditorBuildSettingsScene($"Assets/Scenes/{Escenas.Prologo}.unity", true),
                new EditorBuildSettingsScene($"Assets/Scenes/{Escenas.Nivel1}.unity", true),
                new EditorBuildSettingsScene($"Assets/Scenes/{Escenas.Nivel2}.unity", true),
                new EditorBuildSettingsScene($"Assets/Scenes/{Escenas.Nivel3}.unity", true),
            };
            foreach (var s in EditorBuildSettings.scenes)
                if (!escenas.Any(e => e.path == s.path)) { s.enabled = false; escenas.Add(s); }
            EditorBuildSettings.scenes = escenas.ToArray();
            return "MenuPrincipal (0), Prologo_LaCasaVacia (1), Nivel1_RioDeLasLagrimas (2), Nivel2_MonteDeLosNahuales (3) y Nivel3_PuebloFiestaEterna (4)";
        }
    }
}

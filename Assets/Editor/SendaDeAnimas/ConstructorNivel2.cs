// Nivel 2: El Monte de los Nahuales, a partir de Assets/Niveles/Nivel2_Mapa.txt (generado por Tools/AssetGen/nivel2_mapa.py).
// Menú: Senda de Ánimas > Construir Nivel 2 (solo esta escena y sus prefabs; no toca el menú, el prólogo ni el Nivel 1).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SendaDeAnimas.Utilidades;

namespace SendaDeAnimas.EditorTools
{
    public static partial class ConstructorJuego
    {
        [MenuItem("Senda de Ánimas/Construir Nivel 2")]
        public static void ConstruirNivel2DesdeMenu() => EditorUtility.DisplayDialog("Senda de Ánimas", ConstruirSoloNivel2(), "OK");

        public static string ConstruirSoloNivel2()
        {
            var log = new System.Text.StringBuilder();
            void Paso(string n, Func<string> f)
            {
                try { log.AppendLine($"✔ {n}: {f()}"); }
                catch (Exception e) { log.AppendLine($"✖ {n}: {e.GetType().Name}: {e.Message}"); Debug.LogException(e); }
            }
            Paso("Banco de sonidos", CrearBanco);
            Paso("Catálogo de recuerdos", CrearCatalogo);
            Paso("Prefabs del Nivel 2", CrearPrefabsNivel2);
            Paso("Nivel 2", ConstruirNivel2);
            Paso("Build Settings", ConfigurarBuild);
            AssetDatabase.SaveAssets();
            Debug.Log("[Senda de Ánimas] Nivel 2 construido\n" + log);
            return log.ToString();
        }

        // ------------------------------------------------------------------ prefabs
        static string CrearPrefabsNivel2()
        {
            var fxChispas = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/FX/FX_ChispasVeladora.prefab");
            int n = 0;

            // La Lechuza
            var lec = Instancia("Assets/Prefabs/Enemigos/Lechuza.prefab");
            lec.name = "La Lechuza";
            CapaRec(lec, Capa("Enemigo"));
            foreach (var c in lec.GetComponents<Collider2D>()) c.isTrigger = true;
            lec.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            lec.AddComponent<LechuzaIA>().capaSuelo = MascaraSuelo;
            lec.GetComponent<SpriteRenderer>().sortingOrder = 5;
            Guardar(lec, "Lechuza_Jugable"); n++;

            // El Nahual: una sola IA con sus dos formas (perro idéntico a Hachi sin paliacate, y brujo)
            var nah = new GameObject("El Nahual");
            var ia = nah.AddComponent<NahualIA>();
            ia.capaSuelo = LayerMask.GetMask("Suelo");
            GameObject Forma(string prefab, string nombre)
            {
                var f = Instancia(prefab);
                f.name = nombre;
                foreach (var c in f.GetComponents<Collider2D>()) UnityEngine.Object.DestroyImmediate(c);
                foreach (var r in f.GetComponents<Rigidbody2D>()) UnityEngine.Object.DestroyImmediate(r);
                f.transform.SetParent(nah.transform, false);
                f.transform.localPosition = Vector3.zero;
                return f;
            }
            ia.formaPerro = Forma("Assets/Prefabs/Enemigos/Nahual_Perro.prefab", "Perro (falso Hachi)");
            ia.formaBrujo = Forma("Assets/Prefabs/Enemigos/Nahual_Brujo.prefab", "Brujo");
            // un resplandor rojo tenue: revelado, se distingue en la noche del monte (el perro falso no brilla)
            var aura = new GameObject("Resplandor").AddComponent<Light2D>();
            aura.transform.SetParent(ia.formaBrujo.transform, false);
            aura.transform.localPosition = new Vector3(0, 1.1f, 0);
            aura.lightType = Light2D.LightType.Point; aura.color = new Color(1f, 0.25f, 0.2f);
            aura.intensity = 0.9f; aura.pointLightOuterRadius = 2.2f; aura.pointLightInnerRadius = 0.2f;
            CapaRec(nah, Capa("Enemigo"));
            Guardar(nah, "Nahual_Jugable"); n++;

            // Ofrenda apagada con reto de relacionar
            var ofr = Instancia("Assets/Prefabs/Objetos/Altar.prefab");
            ofr.name = "Ofrenda apagada";
            CapaRec(ofr, Capa("Interactuable"));
            var o = ofr.AddComponent<OfrendaReto>();
            o.accion = o.accionPendiente;
            o.arte = ofr.GetComponent<SpriteRenderer>();
            o.luz = ofr.GetComponentInChildren<Light2D>(true);
            var zs = new GameObject("ZonaSegura"); zs.transform.SetParent(ofr.transform, false);
            o.zona = zs.AddComponent<ZonaSegura>(); o.zona.radio = 2.6f;
            if (fxChispas != null)
            {
                var ch = (GameObject)PrefabUtility.InstantiatePrefab(fxChispas, ofr.transform);
                ch.transform.localPosition = new Vector3(0, 1.1f, 0);
                o.chispas = ch;
            }
            Guardar(ofr, "Ofrenda_Jugable"); n++;

            // maguey (escondite)
            var mag = Instancia("Assets/Prefabs/Objetos/Escondites/Escondite_Maguey.prefab");
            mag.name = "Maguey_Jugable";
            CapaRec(mag, Capa("Interactuable"));
            var e = mag.AddComponent<Escondite>();
            e.tipo = Escondite.Tipo.Vegetacion; e.accion = "Esconderse";
            Guardar(mag, "Maguey_Jugable"); n++;

            AssetDatabase.SaveAssets();
            return $"{n} prefabs (Lechuza, Nahual, ofrenda con reto, maguey)";
        }

        /// <summary>Asegura la importación de un sprite nuevo de Props (PPU 32, sin filtro, pivote abajo al centro).</summary>
        static Sprite SpriteProp(string nombre)
        {
            string ruta = $"Assets/Sprites/Props/{nombre}.png";
            var ti = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.spritePixelsPerUnit != PPU || ti.filterMode != FilterMode.Point))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = PPU;
                ti.filterMode = FilterMode.Point;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                var set = new TextureImporterSettings();
                ti.ReadTextureSettings(set);
                set.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                set.spriteMeshType = SpriteMeshType.FullRect;
                ti.SetTextureSettings(set);
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
        }

        // ------------------------------------------------------------------ mapa
        class RetoMapa
        {
            public string titulo = "Ofrenda apagada", instrucciones = "";
            public float segundos = 12f;
            public List<OfrendaReto.Par> pares = new List<OfrendaReto.Par>();
        }

        static List<RetoMapa> LeerRetos(List<string> lineas)
        {
            var retos = new List<RetoMapa>();
            RetoMapa actual = null;
            foreach (var l in lineas)
            {
                if (l == "@reto") { actual = new RetoMapa(); retos.Add(actual); continue; }
                if (l.StartsWith("@")) { actual = null; continue; }
                if (actual == null || string.IsNullOrWhiteSpace(l)) continue;
                if (l.Contains(" | "))
                {
                    var p = l.Split(new[] { " | " }, StringSplitOptions.None);
                    actual.pares.Add(new OfrendaReto.Par { concepto = p[0].Trim(), respuesta = p[1].Trim(), explicacion = p.Length > 2 ? p[2].Trim() : "" });
                }
                else if (l.StartsWith("titulo=")) actual.titulo = l.Substring(7);
                else if (l.StartsWith("instrucciones=")) actual.instrucciones = l.Substring(14);
                else if (l.StartsWith("segundos=")) actual.segundos = float.Parse(l.Substring(9), System.Globalization.CultureInfo.InvariantCulture);
            }
            return retos;
        }

        static string ConstruirNivel2()
        {
            var lineas = File.ReadAllLines("Assets/Niveles/Nivel2_Mapa.txt").ToList();
            var cabecera = lineas.FirstOrDefault(l => l.StartsWith("# ancho=")) ?? "";
            int G = int.Parse(cabecera.Split(' ').First(t => t.StartsWith("suelo=")).Substring(6));
            var filas = lineas.TakeWhile(l => l != "@pistas").Where(l => !l.StartsWith("# ")).ToList();
            int iP = lineas.IndexOf("@pistas"), iC = lineas.IndexOf("@persecucion");
            var pistas = lineas.Skip(iP + 1).Take(iC - iP - 1).ToList();
            string textoPersecucion = lineas.Count > iC + 1 ? lineas[iC + 1] : "";
            var retos = LeerRetos(lineas.Skip(iC + 2).ToList());
            int alto = filas.Count, ancho = filas.Max(f => f.Length);
            char Cel(int x, int r) => r >= 0 && r < alto && x >= 0 && x < filas[r].Length ? filas[r][x] : ' ';
            int CY(int r) => G - 1 - r;                                     // fila del mapa -> celda y

            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var (cam, seg) = CrearCamara(new Color(0.05f, 0.06f, 0.1f));
            seg.minX = 0; seg.maxX = ancho; seg.minY = 1.6f; seg.maxY = 5f;

            // más oscuro que el río: el farol importa más, y la Lechuza lo castiga
            var luzGlobal = new GameObject("Luz Global (noche del monte)").AddComponent<Light2D>();
            luzGlobal.lightType = Light2D.LightType.Global; luzGlobal.intensity = 0.42f; luzGlobal.color = new Color(0.5f, 0.56f, 0.82f);

            CrearVolumen("Volumen Entremedio", "Volumen_Entremedio", 0, 1);
            var vHerido = CrearVolumen("Volumen Herido", "Volumen_Herido", 1, 0);
            var vEbrio = CrearVolumen("Volumen Ebrio", "Volumen_Ebrio", 2, 0);
            var vRecuerdo = CrearVolumen("Volumen Recuerdo", "Volumen_Recuerdo", 3, 0);

            // fondo con parallax
            var fondo = new GameObject("Fondo");
            var capasFondo = new[] { ("Monte_0_Cielo", 0f, "Fondo", 0), ("Monte_1_Capa", 0.12f, "Fondo", 1), ("Monte_2_Capa", 0.3f, "Fondo", 2),
                                     ("Monte_3_Capa", 0.5f, "Fondo", 3), ("Monte_9_Neblina", 1.12f, "FrentePlano", 20) };
            foreach (var (nombre, factor, capa, orden) in capasFondo)
            {
                var go = new GameObject(nombre);
                go.transform.SetParent(fondo.transform);
                go.transform.position = new Vector3(8, nombre.Contains("Neblina") ? 0.4f : 2.1f, 0);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/Backgrounds/Monte/{nombre}.png");
                sr.drawMode = SpriteDrawMode.Tiled; sr.size = new Vector2(45f, 270f / PPU);
                sr.sortingLayerName = capa; sr.sortingOrder = orden;
                if (nombre.Contains("Neblina")) sr.color = new Color(1, 1, 1, 0.6f);
                var pc = go.AddComponent<ParallaxCapa>(); pc.factor = factor; pc.camara = cam.transform;
            }

            // tilemaps
            var grid = new GameObject("Grid").AddComponent<Grid>();
            Tilemap Mapa(string nombre, int orden, int capaFisica, bool efector)
            {
                var go = new GameObject(nombre);
                go.transform.SetParent(grid.transform);
                go.layer = capaFisica;
                var tm = go.AddComponent<Tilemap>();
                var tr = go.AddComponent<TilemapRenderer>(); tr.sortingLayerName = "Escenario"; tr.sortingOrder = orden;
                var tc = go.AddComponent<TilemapCollider2D>();
                var rbt = go.AddComponent<Rigidbody2D>(); rbt.bodyType = RigidbodyType2D.Static;
                if (efector)
                {
                    tc.usedByEffector = true;
                    var ef = go.AddComponent<PlatformEffector2D>(); ef.useOneWay = true; ef.surfaceArc = 160;
                }
                return tm;
            }
            var suelo = Mapa("Suelo", 0, Capa("Suelo"), false);
            var plataformas = Mapa("Plataformas de madera", 1, Capa("Plataforma"), true);
            var tTierra = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/Monte/Monte_Tierra.asset");
            var tRoca = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/Monte/Monte_Roca.asset");
            var tPI = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/Comun/Plataforma_Izq.asset");
            var tPC = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/Comun/Plataforma_Centro.asset");
            var tPD = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiles/Comun/Plataforma_Der.asset");

            var raiz = new GameObject("Nivel").transform;
            Transform Grupo(string n) { var g = new GameObject(n).transform; g.SetParent(raiz); return g; }
            var gEnem = Grupo("Leyendas"); var gObj = Grupo("Objetos"); var gEsc = Grupo("Escondites"); var gDeco = Grupo("Decorado");
            var gZonas = Grupo("Zonas"); var gAltares = Grupo("Altares y ofrendas");

            var muro = SpriteProp("Muro_Neblina");
            var neb = Deco("Assets/Prefabs/FX/FX_Neblina.prefab");
            GameObject juan = null, hachi = null;
            NahualIA nahualFalso = null, nahualFinal = null;
            DisparadorZona persecucion = null;
            Transform puntoHachi = null;
            Altar altarInicial = null;
            OfrendaReto ultimaOfrenda = null;
            int nAltar = 0, nOfrenda = 0, nPista = 0, nRecuerdo = 0, nLechuza = 0;
            var rnd = new System.Random(11);
            string[] recuerdosNivel = { "cosecha_padre", "paliacate" };

            for (int r = 0; r < alto; r++)
                for (int x = 0; x < ancho; x++)
                {
                    char ch = Cel(x, r);
                    var cel = new Vector3Int(x, CY(r), 0);
                    var pie = new Vector3(x + 0.5f, CY(r), 0);
                    switch (ch)
                    {
                        case '#': suelo.SetTile(cel, tTierra); break;
                        case 'R': suelo.SetTile(cel, tRoca); break;
                        case '=':
                            bool izq = Cel(x - 1, r) == '=', der = Cel(x + 1, r) == '=';
                            plataformas.SetTile(cel, izq && der ? tPC : (!izq ? tPI : tPD));
                            break;
                        case 'J': juan = Poner(P("Juan_Jugable"), pie, null, "Juan"); break;
                        case 'H': hachi = Poner(P("Hachi_Jugable"), pie + Vector3.up * 0.1f, null, "Hachi"); break;
                        case 'A':
                        {
                            nAltar++;
                            var a = Poner(P("Altar_Jugable"), pie, gAltares, $"Altar {nAltar}").GetComponent<Altar>();
                            a.id = $"n2_altar_{nAltar}"; a.esInicio = nAltar == 1;
                            if (nAltar == 1) altarInicial = a;
                            break;
                        }
                        case 'o':
                        {
                            var datos = nOfrenda < retos.Count ? retos[nOfrenda] : new RetoMapa();
                            nOfrenda++;
                            var o = Poner(P("Ofrenda_Jugable"), pie, gAltares, $"Ofrenda apagada {nOfrenda}").GetComponent<OfrendaReto>();
                            o.id = $"n2_ofrenda_{nOfrenda}";
                            o.titulo = datos.titulo; o.instrucciones = datos.instrucciones; o.segundosPorPar = datos.segundos;
                            o.pares = datos.pares.ToArray();
                            ultimaOfrenda = o;
                            break;
                        }
                        case 'W':
                        {
                            // neblina espesa: un muro que no deja pasar hasta encender la ofrenda anterior
                            var w = new GameObject("Neblina espesa (cierra el paso)");
                            w.transform.SetParent(gZonas);
                            w.transform.position = pie;
                            var bc = w.AddComponent<BoxCollider2D>(); bc.size = new Vector2(1.2f, 12f); bc.offset = new Vector2(0, 6f);
                            for (int k = 0; k < 3; k++)
                            {
                                var s = new GameObject("Neblina").AddComponent<SpriteRenderer>();
                                s.transform.SetParent(w.transform, false);
                                s.transform.localPosition = new Vector3(-0.55f + k * 0.55f, k == 1 ? 0f : -0.1f, 0);
                                s.sprite = muro; s.sortingLayerName = "FrentePlano"; s.sortingOrder = 8 + k;
                                s.flipX = k == 1;
                                s.color = new Color(1, 1, 1, k == 1 ? 1f : 0.75f);
                            }
                            if (neb != null) for (int k = 0; k < 2; k++) Poner(neb, pie + new Vector3(0, 0.4f + k * 2f, 0), w.transform, "Neblina baja");
                            if (ultimaOfrenda != null) ultimaOfrenda.barrera = w;
                            break;
                        }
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
                        case 'g': Poner(P("Maguey_Jugable"), pie, gEsc, "Maguey"); break;
                        case 'm': Poner(P("Milpa_Jugable"), pie, gEsc, "Milpa"); break;
                        case 'Z':
                        {
                            nLechuza++;
                            var l = Poner(P("Lechuza_Jugable"), pie + Vector3.up * 0.5f, gEnem, $"La Lechuza {nLechuza}").GetComponent<LechuzaIA>();
                            l.velAngular = 0.7f + 0.08f * nLechuza;          // cada una más inquieta que la anterior
                            break;
                        }
                        case 'S': Poner(P("Sombra_Jugable"), pie, gEnem, "Sombra").GetComponent<SombraIA>().radioDeriva = 2.5f; break;
                        case 'N': nahualFalso = Poner(P("Nahual_Jugable"), pie, gEnem, "El Nahual (falso Hachi)").GetComponent<NahualIA>(); break;
                        case 'X':
                        {
                            nahualFinal = Poner(P("Nahual_Jugable"), pie, gEnem, "El Nahual (persecución final)").GetComponent<NahualIA>();
                            nahualFinal.activoAlInicio = false;
                            nahualFinal.velPersecucion = 5.3f;          // casi tan rápido como Juan corriendo
                            break;
                        }
                        case 'h': puntoHachi = new GameObject("Punto: el verdadero Hachi").transform; puntoHachi.position = pie + Vector3.up * 0.1f; puntoHachi.SetParent(gZonas); break;
                        case 'E':
                        {
                            var z = Zona(gZonas, "Evento: neblina", pie, new Vector2(1f, 6f), DisparadorZona.Tipo.Evento);
                            z.evento = "neblina";
                            break;
                        }
                        case '?':
                        {
                            var z = Zona(gZonas, $"Pista {nPista + 1}", pie, new Vector2(1f, 4f), DisparadorZona.Tipo.Pista);
                            z.texto = nPista < pistas.Count ? pistas[nPista] : ""; z.duracion = 8f;
                            nPista++;
                            break;
                        }
                        case 'P':
                        {
                            persecucion = Zona(gZonas, "Persecución final", pie, new Vector2(1f, 6f), DisparadorZona.Tipo.Persecucion);
                            persecucion.texto = textoPersecucion; persecucion.duracion = 4f;
                            persecucion.aparicionRelativa = new Vector2(-6.5f, 0f);   // dentro de la cámara: se le ve venir
                            break;
                        }
                        case 'M': Zona(gZonas, "Meta: las luces del pueblo", pie, new Vector2(1.5f, 6f), DisparadorZona.Tipo.MetaNivel); break;
                        case 'T': Poner(Deco("Assets/Prefabs/Decorado/Arbol_Seco.prefab"), pie + new Vector3(0, -0.1f, 0), gDeco); break;
                        case 'p': Poner(Deco("Assets/Prefabs/Decorado/Nopal.prefab"), pie + new Vector3((float)(rnd.NextDouble() - 0.5) * 0.3f, 0, 0), gDeco); break;
                        case 'x': Poner(Deco("Assets/Prefabs/Decorado/Cruz_Camino.prefab"), pie, gDeco); break;
                        case 'f': Poner(Deco("Assets/Prefabs/Decorado/Flores_Cempasuchil.prefab"), pie, gDeco); break;
                        case 'v': Poner(Deco("Assets/Prefabs/Objetos/Veladora.prefab"), pie, gDeco); break;
                        case 'q': Poner(Deco("Assets/Prefabs/Decorado/Piedras.prefab"), pie, gDeco); break;
                    }
                }
            if (persecucion != null) persecucion.nahual = nahualFinal;

            // neblina baja en todo el monte
            for (float x = 10; x < ancho; x += 20) Poner(neb, new Vector3(x, 0.4f, 0), gDeco, "Neblina");

            // el momento clave: la neblina espesa donde Hachi se pierde
            var sep = new GameObject("Guion: Hachi se pierde en la neblina").AddComponent<SeparacionNeblina>();
            sep.transform.SetParent(raiz);
            sep.puntoHachi = puntoHachi; sep.nahual = nahualFalso;
            var densa = new GameObject("Neblina densa");
            densa.transform.SetParent(sep.transform);
            float xEvento = 0;
            for (int x = 0; x < ancho; x++) for (int r = 0; r < alto; r++) if (Cel(x, r) == 'E') xEvento = x;
            for (float x = xEvento + 2; x < xEvento + 28; x += 3.5f)
                for (int k = 0; k < 2; k++) Poner(neb, new Vector3(x + k * 1.6f, 0.3f + k * 1.4f, 0), densa.transform, "Neblina densa");
            sep.neblinaDensa = densa;

            // director y HUD
            var juego = new GameObject("Juego").AddComponent<Juego>();
            juego.nombreNivel = "El Monte de los Nahuales";
            juego.numeroNivel = 2;
            juego.textoFinal = "Juan cruza el cerro. Allá abajo, el pueblo está de fiesta y una música de banda lo llama...";
            juego.siguienteEscena = Escenas.Nivel3;
            juego.altarInicial = altarInicial;
            juego.camara = seg;
            juego.volumenHerido = vHerido; juego.volumenEbrio = vEbrio; juego.volumenRecuerdo = vRecuerdo;
            juego.totalRecuerdos = nRecuerdo;
            juego.combustibleMinimo = 60f;
            var b = AssetDatabase.LoadAssetAtPath<BancoSonidos>("Assets/Resources/BancoSonidos.asset");
            juego.ambienteEscena = new[] { b.ambMonte, b.ambViento, b.ambGrillos }.Where(c => c != null).ToArray();
            seg.objetivo = juan != null ? juan.transform : null;
            if (juan != null) cam.transform.position = new Vector3(juan.transform.position.x + 7.5f, 2, -10);
            juego.Hud = ConstruirHUD();
            CompletarHUD(juego.Hud);                       // botón «Continuar» del final, hacia el Nivel 3
            CrearRetoUI(juego.Hud);
            CrearEventSystem();

            EditorSceneManager.SaveScene(escena, $"Assets/Scenes/{Escenas.Nivel2}.unity");
            return $"{ancho}×{alto} celdas, {nAltar} altares, {nOfrenda} ofrendas con reto ({string.Join("/", retos.Select(x => x.pares.Count))} parejas), " +
                   $"{nLechuza} Lechuzas, {nRecuerdo} recuerdos, {nPista} pistas, Nahual falso {(nahualFalso ? "✔" : "✖")}, final {(nahualFinal ? "✔" : "✖")}, " +
                   $"Juan {(juan != null ? "✔" : "✖")}, Hachi {(hachi != null ? "✔" : "✖")}";
        }

        // ------------------------------------------------------------------ interfaz del reto de relacionar
        /// <summary>Agrega al HUD (si aún no la tiene) la interfaz del reto de relacionar y su minipausa educativa.</summary>
        public static string CrearRetoUI(HUD hud)
        {
            var cv = hud.transform;
            if (cv.GetComponent<RetoUI>() != null) return "ya estaba";
            var ui = cv.gameObject.AddComponent<RetoUI>();
            Vector2 c = new Vector2(0.5f, 0.5f);
            Color oro = new Color(1f, 0.76f, 0.29f), gris = new Color(0.75f, 0.72f, 0.65f);

            var fondo = UIFab.Fondo("Reto", cv, new Color(0, 0, 0, 0.55f));
            var p = UIFab.Panel("Panel", fondo.transform, new Vector2(456, 232));
            ui.titulo = UIFab.Texto("Titulo", p.transform, "", c, new Vector2(0, 98), new Vector2(400, 20), 22, TextAlignmentOptions.Center, oro);
            ui.instrucciones = UIFab.Texto("Instrucciones", p.transform, "", c, new Vector2(0, 78), new Vector2(420, 14), 11);
            // la veladora que se consume (presión)
            UIFab.Texto("Veladora", p.transform, "Veladora", c, new Vector2(-128, 62), new Vector2(80, 12), 11, TextAlignmentOptions.Right, gris);
            var marco = UIFab.Imagen("Tiempo", p.transform, UIFab.S("HUD_Respiracion_Marco"), c, new Vector2(0, 62), new Vector2(160, 8), Image.Type.Sliced);
            var rel = UIFab.Imagen("Relleno", marco.transform, UIFab.S("HUD_Estamina_Relleno"), c, Vector2.zero, new Vector2(156, 4));
            rel.type = Image.Type.Filled; rel.fillMethod = Image.FillMethod.Horizontal; rel.fillOrigin = (int)Image.OriginHorizontal.Left;
            ui.tiempoRelleno = rel;
            ui.progreso = UIFab.Texto("Progreso", p.transform, "", c, new Vector2(112, 62), new Vector2(40, 12), 11, TextAlignmentOptions.Left, gris);
            UIFab.Texto("ColConceptos", p.transform, "Concepto", c, new Vector2(-122, 46), new Vector2(170, 12), 11, TextAlignmentOptions.Center, oro);
            UIFab.Texto("ColRespuestas", p.transform, "Respuesta", c, new Vector2(84, 46), new Vector2(250, 12), 11, TextAlignmentOptions.Center, oro);
            for (int i = 0; i < RetoUI.MaxFilas; i++)
            {
                float y = 26 - i * 24;
                var mc = UIFab.Imagen($"Concepto{i + 1}", p.transform, UIFab.S("HUD_Respiracion_Marco"), c, new Vector2(-122, y), new Vector2(176, 20), Image.Type.Sliced);
                ui.marcosConcepto[i] = mc;
                ui.textosConcepto[i] = UIFab.Texto("Texto", mc.transform, "", c, new Vector2(0, -1), new Vector2(166, 14), 11, TextAlignmentOptions.Left);
                var mr = UIFab.Imagen($"Respuesta{i + 1}", p.transform, UIFab.S("HUD_Respiracion_Marco"), c, new Vector2(84, y), new Vector2(256, 20), Image.Type.Sliced);
                ui.marcosRespuesta[i] = mr;
                ui.textosRespuesta[i] = UIFab.Texto("Texto", mr.transform, "", c, new Vector2(0, -1), new Vector2(246, 14), 11, TextAlignmentOptions.Left);
                ui.textosRespuesta[i].textWrappingMode = TextWrappingModes.NoWrap;
            }
            ui.ayuda = UIFab.Texto("Ayuda", p.transform, "", c, new Vector2(0, -100), new Vector2(420, 12), 11, TextAlignmentOptions.Center, gris);
            ui.panel = fondo.gameObject;

            // minipausa educativa
            var mp = UIFab.Fondo("Minipausa", cv, new Color(0, 0, 0, 0.7f));
            var pm = UIFab.Panel("Panel", mp.transform, new Vector2(360, 150));
            ui.minipausaTitulo = UIFab.Texto("Titulo", pm.transform, "", c, new Vector2(0, 56), new Vector2(320, 20), 22, TextAlignmentOptions.Center, oro);
            ui.minipausaTexto = UIFab.Texto("Texto", pm.transform, "", c, new Vector2(0, -2), new Vector2(320, 90), 11, TextAlignmentOptions.TopLeft);
            ui.minipausaContinuar = UIFab.Texto("Continuar", pm.transform, "", c, new Vector2(0, -60), new Vector2(320, 12), 11, TextAlignmentOptions.Center, gris);
            ui.panelMinipausa = mp.gameObject;

            // la interfaz del reto va debajo del fundido y de los diálogos
            var fundido = hud.fundido != null ? hud.fundido.transform : null;
            if (fundido != null)
            {
                fondo.transform.SetSiblingIndex(fundido.GetSiblingIndex());
                mp.transform.SetSiblingIndex(fundido.GetSiblingIndex());
            }
            fondo.gameObject.SetActive(false); mp.gameObject.SetActive(false);
            EditorUtility.SetDirty(hud);
            return "reto y minipausa";
        }
    }
}

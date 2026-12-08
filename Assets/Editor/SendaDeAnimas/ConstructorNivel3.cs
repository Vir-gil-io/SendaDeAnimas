// Nivel 3: El Pueblo de la Fiesta Eterna, a partir de Assets/Niveles/Nivel3_Mapa.txt (generado por Tools/AssetGen/nivel3_mapa.py).
// Menú: Senda de Ánimas > Construir Nivel 3 (solo esta escena y sus prefabs).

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
        [MenuItem("Senda de Ánimas/Construir Nivel 3")]
        public static void ConstruirNivel3DesdeMenu() => EditorUtility.DisplayDialog("Senda de Ánimas", ConstruirSoloNivel3(), "OK");

        public static string ConstruirSoloNivel3()
        {
            var log = new System.Text.StringBuilder();
            void Paso(string n, Func<string> f)
            {
                try { log.AppendLine($"✔ {n}: {f()}"); }
                catch (Exception e) { log.AppendLine($"✖ {n}: {e.GetType().Name}: {e.Message}"); Debug.LogException(e); }
            }
            Paso("Banco de sonidos", CrearBanco);
            Paso("Catálogo de recuerdos", CrearCatalogo);
            Paso("Prefabs del Nivel 3", CrearPrefabsNivel3);
            Paso("Nivel 3", ConstruirNivel3);
            Paso("Build Settings", ConfigurarBuild);
            AssetDatabase.SaveAssets();
            Debug.Log("[Senda de Ánimas] Nivel 3 construido\n" + log);
            return log.ToString();
        }

        // ------------------------------------------------------------------ prefabs
        static string CrearPrefabsNivel3()
        {
            var fxChispas = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/FX/FX_ChispasVeladora.prefab");
            GameObject Arte(string prefab, string nombre, Transform padre)
            {
                var f = Instancia(prefab);
                f.name = nombre;
                foreach (var c in f.GetComponents<Collider2D>()) UnityEngine.Object.DestroyImmediate(c);
                foreach (var r in f.GetComponents<Rigidbody2D>()) UnityEngine.Object.DestroyImmediate(r);
                f.transform.SetParent(padre, false);
                f.transform.localPosition = Vector3.zero;
                return f;
            }

            // El Charro Negro en la barra: ofrece la última copa
            var of = new GameObject("El Charro Negro (oferta)");
            var co = of.AddComponent<CharroOferta>();
            co.arte = Arte("Assets/Prefabs/Enemigos/Charro.prefab", "Charro", of.transform);
            var brillo = new GameObject("Resplandor").AddComponent<Light2D>();
            brillo.transform.SetParent(co.arte.transform, false);
            brillo.transform.localPosition = new Vector3(0, 1.3f, 0);
            brillo.lightType = Light2D.LightType.Point; brillo.color = new Color(1f, 0.45f, 0.3f);
            brillo.intensity = 0.8f; brillo.pointLightOuterRadius = 2.6f; brillo.pointLightInnerRadius = 0.2f;
            CapaRec(of, Capa("Enemigo"));
            Guardar(of, "CharroOferta_Jugable");

            // El Charro Negro a caballo: la persecución hasta el Puente del Alba
            var ji = new GameObject("El Charro Negro (a caballo)");
            var cj = ji.AddComponent<CharroJinete>();
            cj.capaSuelo = LayerMask.GetMask("Suelo");
            cj.arte = Arte("Assets/Prefabs/Enemigos/Charro_Caballo.prefab", "Charro a caballo", ji.transform);
            CapaRec(ji, Capa("Enemigo"));
            Guardar(ji, "CharroJinete_Jugable");

            // Ofrenda apagada con secuencia
            var ofr = Instancia("Assets/Prefabs/Objetos/Altar.prefab");
            ofr.name = "Ofrenda apagada (secuencia)";
            CapaRec(ofr, Capa("Interactuable"));
            var o = ofr.AddComponent<OfrendaSecuencia>();
            o.accion = o.accionPendiente = "Ordenar la ofrenda";
            o.castigoCombustible = 0f;                     // sin castigo: aquí cuenta el razonamiento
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
            Guardar(ofr, "OfrendaSecuencia_Jugable");

            AssetDatabase.SaveAssets();
            return "3 prefabs (Charro en la barra, Charro a caballo, ofrenda con secuencia)";
        }

        // ------------------------------------------------------------------ mapa
        class SecuenciaMapa
        {
            public string titulo = "Ofrenda apagada", instrucciones = "", conclusion = "";
            public List<OfrendaReto.Par> pasos = new List<OfrendaReto.Par>();
        }

        static List<SecuenciaMapa> LeerSecuencias(List<string> lineas)
        {
            var lista = new List<SecuenciaMapa>();
            SecuenciaMapa actual = null;
            foreach (var l in lineas)
            {
                if (l == "@secuencia") { actual = new SecuenciaMapa(); lista.Add(actual); continue; }
                if (l.StartsWith("@")) { actual = null; continue; }
                if (actual == null || string.IsNullOrWhiteSpace(l)) continue;
                if (l.StartsWith("titulo=")) actual.titulo = l.Substring(7);
                else if (l.StartsWith("instrucciones=")) actual.instrucciones = l.Substring(14);
                else if (l.StartsWith("conclusion=")) actual.conclusion = l.Substring(11);
                else if (l.Contains(" | "))
                {
                    var p = l.Split(new[] { " | " }, StringSplitOptions.None);
                    var porque = p.Length > 1 ? p[1].Trim() : "";
                    actual.pasos.Add(new OfrendaReto.Par { concepto = p[0].Trim(), respuesta = "", explicacion = porque });
                }
            }
            return lista;
        }

        static string ConstruirNivel3()
        {
            var lineas = File.ReadAllLines("Assets/Niveles/Nivel3_Mapa.txt").ToList();
            var cabecera = lineas.FirstOrDefault(l => l.StartsWith("# ancho=")) ?? "";
            int G = int.Parse(cabecera.Split(' ').First(t => t.StartsWith("suelo=")).Substring(6));
            var filas = lineas.TakeWhile(l => l != "@pistas").Where(l => !l.StartsWith("# ")).ToList();
            int iP = lineas.IndexOf("@pistas"), iC = lineas.IndexOf("@persecucion");
            var pistas = lineas.Skip(iP + 1).Take(iC - iP - 1).ToList();
            string textoPersecucion = lineas.Count > iC + 1 ? lineas[iC + 1] : "";
            var fondos = lineas.Where(l => l.StartsWith("@fondo ")).Select(l => l.Split(' ')).ToList();
            var secuencias = LeerSecuencias(lineas.Skip(iC + 2).ToList());
            int alto = filas.Count, ancho = filas.Max(f => f.Length);
            char Cel(int x, int r) => r >= 0 && r < alto && x >= 0 && x < filas[r].Length ? filas[r][x] : ' ';
            int CY(int r) => G - 1 - r;

            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var (cam, seg) = CrearCamara(new Color(0.07f, 0.05f, 0.1f));
            seg.minX = 0; seg.maxX = ancho; seg.minY = 1.6f; seg.maxY = 5f;

            // anochecer permanente con las luces cálidas de la fiesta
            var luzGlobal = new GameObject("Luz Global (noche de fiesta)").AddComponent<Light2D>();
            luzGlobal.lightType = Light2D.LightType.Global; luzGlobal.intensity = 0.5f; luzGlobal.color = new Color(0.68f, 0.58f, 0.8f);

            CrearVolumen("Volumen Entremedio", "Volumen_Entremedio", 0, 1);
            var vHerido = CrearVolumen("Volumen Herido", "Volumen_Herido", 1, 0);
            var vEbrio = CrearVolumen("Volumen Ebrio", "Volumen_Ebrio", 2, 0);
            var vRecuerdo = CrearVolumen("Volumen Recuerdo", "Volumen_Recuerdo", 3, 0);

            var fondo = new GameObject("Fondo");
            var capasFondo = new[] { ("Pueblo_0_Cielo", 0f, "Fondo", 0), ("Pueblo_1_Capa", 0.12f, "Fondo", 1), ("Pueblo_2_Capa", 0.3f, "Fondo", 2),
                                     ("Pueblo_3_Capa", 0.5f, "Fondo", 3), ("Pueblo_9_Neblina", 1.12f, "FrentePlano", 20) };
            foreach (var (nombre, factor, capa, orden) in capasFondo)
            {
                var go = new GameObject(nombre);
                go.transform.SetParent(fondo.transform);
                go.transform.position = new Vector3(8, nombre.Contains("Neblina") ? 0.4f : 2.1f, 0);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/Backgrounds/Pueblo/{nombre}.png");
                sr.drawMode = SpriteDrawMode.Tiled; sr.size = new Vector2(45f, 270f / PPU);
                sr.sortingLayerName = capa; sr.sortingOrder = orden;
                if (nombre.Contains("Neblina")) sr.color = new Color(1, 1, 1, 0.45f);
                var pc = go.AddComponent<ParallaxCapa>(); pc.factor = factor; pc.camara = cam.transform;
            }

            // tilemaps
            var grid = new GameObject("Grid").AddComponent<Grid>();
            Tilemap Mapa(string nombre, int orden, int capaFisica, bool efector, bool colision = true, string capaOrden = "Escenario")
            {
                var go = new GameObject(nombre);
                go.transform.SetParent(grid.transform);
                go.layer = capaFisica;
                var tm = go.AddComponent<Tilemap>();
                var tr = go.AddComponent<TilemapRenderer>(); tr.sortingLayerName = capaOrden; tr.sortingOrder = orden;
                if (!colision) return tm;
                var tc = go.AddComponent<TilemapCollider2D>();
                var rbt = go.AddComponent<Rigidbody2D>(); rbt.bodyType = RigidbodyType2D.Static;
                if (efector)
                {
                    tc.usedByEffector = true;
                    var ef = go.AddComponent<PlatformEffector2D>(); ef.useOneWay = true; ef.surfaceArc = 160;
                }
                return tm;
            }
            var fachadas = Mapa("Fachadas (fondo)", 10, 0, false, false, "Fondo");
            fachadas.color = new Color(0.62f, 0.58f, 0.7f);
            var suelo = Mapa("Suelo", 0, Capa("Suelo"), false);
            var plataformas = Mapa("Plataformas de madera", 1, Capa("Plataforma"), true);
            TileBase T(string ruta) => AssetDatabase.LoadAssetAtPath<TileBase>(ruta);
            var tEmpedrado = T("Assets/Tiles/Pueblo/Pueblo_Empedrado.asset");
            var tAdobe = T("Assets/Tiles/Pueblo/Pueblo_Adobe.asset");
            var tMadera = T("Assets/Tiles/Pueblo/Pueblo_PisoMadera.asset");
            var tPuI = T("Assets/Tiles/Puente/Puente_Inicio.asset");
            var tPuC = T("Assets/Tiles/Puente/Puente_Centro.asset");
            var tPuF = T("Assets/Tiles/Puente/Puente_Fin.asset");
            var tPI = T("Assets/Tiles/Comun/Plataforma_Izq.asset");
            var tPC = T("Assets/Tiles/Comun/Plataforma_Centro.asset");
            var tPD = T("Assets/Tiles/Comun/Plataforma_Der.asset");
            var tFAdobe = T("Assets/Tiles/Pueblo/Pueblo_Adobe_Fondo.asset");
            var tFMadera = T("Assets/Tiles/Pueblo/Pueblo_PisoMadera_Fondo.asset");
            var tFTeja = T("Assets/Tiles/Pueblo/Pueblo_Teja_Fondo.asset");
            foreach (var f in fondos)
            {
                string tipo = f[1]; int x0 = int.Parse(f[2]), x1 = int.Parse(f[3]), h = int.Parse(f[4]);
                for (int x = x0; x <= x1; x++)
                {
                    for (int y = 0; y < h; y++) fachadas.SetTile(new Vector3Int(x, y, 0), tipo == "madera" ? tFMadera : tFAdobe);
                    fachadas.SetTile(new Vector3Int(x, h, 0), tFTeja);
                }
            }

            var raiz = new GameObject("Nivel").transform;
            Transform Grupo(string n) { var g = new GameObject(n).transform; g.SetParent(raiz); return g; }
            var gEnem = Grupo("Leyendas"); var gObj = Grupo("Objetos"); var gEsc = Grupo("Escondites"); var gDeco = Grupo("Decorado");
            var gZonas = Grupo("Zonas"); var gAltares = Grupo("Altares y ofrendas");

            // decorado sin colisiones (la barra o las mesas no deben cerrar el paso)
            GameObject PonerDeco(string ruta, Vector3 pos, string nombre = null)
            {
                var p = Deco(ruta);
                if (p == null) { Debug.LogWarning("No existe " + ruta); return null; }
                var go = Poner(p, pos, gDeco, nombre);
                foreach (var c in go.GetComponentsInChildren<Collider2D>(true)) UnityEngine.Object.DestroyImmediate(c);
                foreach (var mb in go.GetComponentsInChildren<Interactuable>(true)) UnityEngine.Object.DestroyImmediate(mb);
                return go;
            }

            var muro = SpriteProp("Muro_Neblina");
            var neb = Deco("Assets/Prefabs/FX/FX_Neblina.prefab");
            GameObject juan = null, hachi = null;
            CharroOferta charro = null;
            DisparadorZona persecucion = null;
            Altar altarInicial = null;
            OfrendaReto ultimaOfrenda = null;
            int nAltar = 0, nOfrenda = 0, nPista = 0, nRecuerdo = 0, nSombra = 0, nBotella = 0;
            string[] recuerdosNivel = { "nacimiento_rosita", "anillo_empenado", "cancion_cuna" };

            for (int r = 0; r < alto; r++)
                for (int x = 0; x < ancho; x++)
                {
                    char ch = Cel(x, r);
                    var cel = new Vector3Int(x, CY(r), 0);
                    var pie = new Vector3(x + 0.5f, CY(r), 0);
                    switch (ch)
                    {
                        case '#': suelo.SetTile(cel, tEmpedrado); break;
                        case 'R': suelo.SetTile(cel, tAdobe); break;
                        case 'K': suelo.SetTile(cel, tMadera); break;
                        case 'U':
                            suelo.SetTile(cel, Cel(x - 1, r) != 'U' ? tPuI : Cel(x + 1, r) != 'U' ? tPuF : tPuC);
                            break;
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
                            a.id = $"n3_altar_{nAltar}"; a.esInicio = nAltar == 1;
                            if (nAltar == 1) altarInicial = a;
                            break;
                        }
                        case 'o':
                        {
                            var datos = nOfrenda < secuencias.Count ? secuencias[nOfrenda] : new SecuenciaMapa();
                            nOfrenda++;
                            var o = Poner(P("OfrendaSecuencia_Jugable"), pie, gAltares, $"Ofrenda apagada {nOfrenda} ({datos.titulo})").GetComponent<OfrendaSecuencia>();
                            o.id = $"n3_ofrenda_{nOfrenda}";
                            o.titulo = datos.titulo; o.instrucciones = datos.instrucciones; o.conclusion = datos.conclusion;
                            o.pares = datos.pasos.ToArray();
                            ultimaOfrenda = o;
                            break;
                        }
                        case 'W':
                        {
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
                        case 'B': nBotella++; Poner(P("Botella_Jugable"), pie, gObj, "Botella (tentación)"); break;
                        case '1':
                        case '2':
                        case '3':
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
                        case 'r': Poner(P("Barril_Jugable"), pie, gEsc, "Barril"); break;
                        case 'S': nSombra++; Poner(P("Sombra_Jugable"), pie, gEnem, "Sombra").GetComponent<SombraIA>().radioDeriva = 2.5f; break;
                        case 'Q': charro = Poner(P("CharroOferta_Jugable"), pie, gEnem, "El Charro Negro (en la barra)").GetComponent<CharroOferta>(); break;
                        case 'O':
                        {
                            var z = Zona(gZonas, "Evento: la última copa", pie, new Vector2(1f, 6f), DisparadorZona.Tipo.Evento);
                            z.evento = "oferta";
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
                            persecucion = Zona(gZonas, "Persecución del Charro Negro", pie, new Vector2(1f, 6f), DisparadorZona.Tipo.Persecucion);
                            persecucion.texto = textoPersecucion; persecucion.duracion = 4f;
                            persecucion.aparicionRelativa = new Vector2(-7f, 0f);     // dentro de la cámara: se le ve venir
                            break;
                        }
                        case 'M': Zona(gZonas, "Meta: el Puente del Alba", pie, new Vector2(1.5f, 6f), DisparadorZona.Tipo.MetaNivel); break;
                        case 'k': PonerDeco("Assets/Prefabs/Decorado/Puesto_Kermes.prefab", pie); break;
                        case 't': PonerDeco("Assets/Prefabs/Decorado/Papel_Picado.prefab", pie); break;
                        case 'c': PonerDeco("Assets/Prefabs/Decorado/Calavera_Azucar.prefab", pie); break;
                        case 'd': PonerDeco("Assets/Prefabs/Decorado/Mesa_Comida.prefab", pie); break;
                        case 'n': PonerDeco("Assets/Prefabs/Decorado/Letrero_Cantina.prefab", pie); break;
                        case 'u': PonerDeco("Assets/Prefabs/Objetos/Puerta.prefab", pie); break;
                        case 'w': PonerDeco("Assets/Prefabs/Decorado/Ventana.prefab", pie); break;
                        case 'e': PonerDeco("Assets/Prefabs/Decorado/Mesa_Cantina.prefab", pie); break;
                        case 's': PonerDeco("Assets/Prefabs/Decorado/Silla.prefab", pie); break;
                        case 'y': PonerDeco("Assets/Prefabs/Decorado/Repisa_Botellas.prefab", pie); break;
                        case 'b': PonerDeco("Assets/Prefabs/Decorado/Barra_Cantina.prefab", pie); break;
                        case 'a': PonerDeco("Assets/Prefabs/Objetos/Arco_Alba.prefab", pie); break;
                        case 'v': PonerDeco("Assets/Prefabs/Objetos/Veladora.prefab", pie); break;
                        case 'f': PonerDeco("Assets/Prefabs/Decorado/Flores_Cempasuchil.prefab", pie); break;
                        case 'x': PonerDeco("Assets/Prefabs/Decorado/Cruz_Camino.prefab", pie); break;
                    }
                }

            // el jinete espera fuera de escena hasta la persecución
            var jinete = Poner(P("CharroJinete_Jugable"), charro != null ? charro.transform.position : Vector3.zero, gEnem, "El Charro Negro (a caballo)").GetComponent<CharroJinete>();
            if (persecucion != null) persecucion.charro = jinete;

            for (float x = 10; x < ancho; x += 24) Poner(neb, new Vector3(x, 0.4f, 0), gDeco, "Neblina");

            // director y HUD
            var b = AssetDatabase.LoadAssetAtPath<BancoSonidos>("Assets/Resources/BancoSonidos.asset");
            var juego = new GameObject("Juego").AddComponent<Juego>();
            juego.nombreNivel = "El Pueblo de la Fiesta Eterna";
            juego.numeroNivel = 3;
            juego.textoFinal = "";
            juego.siguienteEscena = "";
            juego.altarInicial = altarInicial;
            juego.camara = seg;
            juego.volumenHerido = vHerido; juego.volumenEbrio = vEbrio; juego.volumenRecuerdo = vRecuerdo;
            juego.totalRecuerdos = nRecuerdo;
            juego.combustibleMinimo = 60f;
            juego.musicaCalma = b.musicaCantina;
            juego.mostrarTiempo = true;
            juego.nombreAciertos = "Pasos";
            juego.ambienteEscena = new[] { b.ambFiesta, b.ambViento }.Where(c => c != null).ToArray();
            juego.conFinales = true;
            juego.ilustracionFinalBueno = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Scenes/Final_Amanecer.png");
            juego.ilustracionFinalMalo = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Scenes/Final_FiestaEterna.png");
            juego.textoFinalBueno = "Juan cruza el Puente del Alba. Hachi se detiene al pie del puente, mueve la cola y se queda atrás.\n" +
                                    "Juan despierta en el hospital: Lupe le toma la mano y Rosita duerme en la silla. En la ventana, " +
                                    "un perro negro con un paliacate rojo lo mira por última vez.";
            juego.textoFinalMalo = "Juan toma la copa y la música ya no se detiene.\nPoco a poco se vuelve una Sombra más de la cantina. " +
                                   "En el mundo real, junto a su cama del hospital, la veladora se apaga.";
            seg.objetivo = juan != null ? juan.transform : null;
            if (juan != null) cam.transform.position = new Vector3(juan.transform.position.x + 7.5f, 2, -10);
            juego.Hud = ConstruirHUD();
            CrearSecuenciaUI(juego.Hud);
            CrearOfertaUI(juego.Hud);
            CrearEventSystem();

            EditorSceneManager.SaveScene(escena, $"Assets/Scenes/{Escenas.Nivel3}.unity");
            return $"{ancho}×{alto} celdas, {nAltar} altares, {nOfrenda} ofrendas con secuencia ({string.Join("/", secuencias.Select(s => s.pasos.Count))} pasos), " +
                   $"{nSombra} Sombras, {nBotella} botellas, {nRecuerdo} recuerdos, {nPista} pistas, Charro {(charro ? "✔" : "✖")}, " +
                   $"persecución {(persecucion ? "✔" : "✖")}, Juan {(juan != null ? "✔" : "✖")}, Hachi {(hachi != null ? "✔" : "✖")}";
        }

        // ------------------------------------------------------------------ interfaz de la secuencia
        public static string CrearSecuenciaUI(HUD hud)
        {
            var cv = hud.transform;
            if (cv.GetComponent<SecuenciaUI>() != null) return "ya estaba";
            var ui = cv.gameObject.AddComponent<SecuenciaUI>();
            Vector2 c = new Vector2(0.5f, 0.5f);
            Color oro = new Color(1f, 0.76f, 0.29f), gris = new Color(0.75f, 0.72f, 0.65f);

            var fondo = UIFab.Fondo("Secuencia", cv, new Color(0, 0, 0, 0.6f));
            var p = UIFab.Panel("Panel", fondo.transform, new Vector2(470, 256));
            ui.titulo = UIFab.Texto("Titulo", p.transform, "", c, new Vector2(0, 108), new Vector2(420, 20), 22, TextAlignmentOptions.Center, oro);
            ui.instrucciones = UIFab.Texto("Instrucciones", p.transform, "", c, new Vector2(0, 88), new Vector2(440, 14), 11);
            ui.progreso = UIFab.Texto("Progreso", p.transform, "", c, new Vector2(200, 108), new Vector2(40, 14), 11, TextAlignmentOptions.Right, gris);
            UIFab.Texto("ColPasos", p.transform, "Pasos revueltos", c, new Vector2(-116, 68), new Vector2(220, 12), 11, TextAlignmentOptions.Center, oro);
            UIFab.Texto("ColOrden", p.transform, "Tu secuencia", c, new Vector2(116, 68), new Vector2(220, 12), 11, TextAlignmentOptions.Center, oro);
            for (int i = 0; i < SecuenciaUI.MaxPasos; i++)
            {
                float y = 48 - i * 21;
                var mp = UIFab.Imagen($"Paso{i + 1}", p.transform, UIFab.S("HUD_Respiracion_Marco"), c, new Vector2(-116, y), new Vector2(222, 18), Image.Type.Sliced);
                ui.marcosPaso[i] = mp;
                ui.textosPaso[i] = UIFab.Texto("Texto", mp.transform, "", c, new Vector2(0, -1), new Vector2(212, 14), 11, TextAlignmentOptions.Left);
                ui.textosPaso[i].textWrappingMode = TextWrappingModes.NoWrap;
                var mo = UIFab.Imagen($"Orden{i + 1}", p.transform, UIFab.S("HUD_Respiracion_Marco"), c, new Vector2(116, y), new Vector2(222, 18), Image.Type.Sliced);
                ui.marcosOrden[i] = mo;
                ui.textosOrden[i] = UIFab.Texto("Texto", mo.transform, "", c, new Vector2(0, -1), new Vector2(212, 14), 11, TextAlignmentOptions.Left);
                ui.textosOrden[i].textWrappingMode = TextWrappingModes.NoWrap;
            }
            ui.nexo = UIFab.Texto("Nexo", p.transform, "", c, new Vector2(0, -90), new Vector2(440, 26), 11, TextAlignmentOptions.Center);
            ui.ayuda = UIFab.Texto("Ayuda", p.transform, "", c, new Vector2(0, -114), new Vector2(440, 12), 11, TextAlignmentOptions.Center, gris);
            ui.panel = fondo.gameObject;

            var rf = UIFab.Fondo("Retroalimentacion", cv, new Color(0, 0, 0, 0.7f));
            var pr = UIFab.Panel("Panel", rf.transform, new Vector2(390, 170));
            ui.retroTitulo = UIFab.Texto("Titulo", pr.transform, "", c, new Vector2(0, 66), new Vector2(350, 20), 22, TextAlignmentOptions.Center, oro);
            ui.retroTexto = UIFab.Texto("Texto", pr.transform, "", c, new Vector2(0, -2), new Vector2(350, 108), 11, TextAlignmentOptions.TopLeft);
            ui.retroContinuar = UIFab.Texto("Continuar", pr.transform, "", c, new Vector2(0, -70), new Vector2(350, 12), 11, TextAlignmentOptions.Center, gris);
            ui.panelRetro = rf.gameObject;

            var fundido = hud.fundido != null ? hud.fundido.transform : null;
            if (fundido != null)
            {
                fondo.transform.SetSiblingIndex(fundido.GetSiblingIndex());
                rf.transform.SetSiblingIndex(fundido.GetSiblingIndex());
            }
            fondo.gameObject.SetActive(false); rf.gameObject.SetActive(false);
            EditorUtility.SetDirty(hud);
            return "secuencia y retroalimentación";
        }

        // ------------------------------------------------------------------ interfaz de la última copa
        public static string CrearOfertaUI(HUD hud)
        {
            var cv = hud.transform;
            if (cv.GetComponent<OfertaUI>() != null) return "ya estaba";
            var ui = cv.gameObject.AddComponent<OfertaUI>();
            Vector2 c = new Vector2(0.5f, 0.5f);
            Color oro = new Color(1f, 0.76f, 0.29f), gris = new Color(0.75f, 0.72f, 0.65f);

            var fondo = UIFab.Fondo("Oferta", cv, new Color(0, 0, 0, 0.45f));
            var p = UIFab.Panel("Panel", fondo.transform, new Vector2(400, 150), new Vector2(0, -50));
            ui.titulo = UIFab.Texto("Titulo", p.transform, "", c, new Vector2(0, 56), new Vector2(360, 20), 22, TextAlignmentOptions.Center, new Color(0.9f, 0.4f, 0.33f));
            ui.texto = UIFab.Texto("Texto", p.transform, "", c, new Vector2(0, 26), new Vector2(360, 34), 11, TextAlignmentOptions.Center);
            ui.opcionRechazar = UIFab.Texto("Rechazar", p.transform, "", c, new Vector2(0, -6), new Vector2(240, 14), 13, TextAlignmentOptions.Left);
            var marco = UIFab.Imagen("BarraRechazo", p.transform, UIFab.S("HUD_Respiracion_Marco"), c, new Vector2(0, -22), new Vector2(200, 8), Image.Type.Sliced);
            var rel = UIFab.Imagen("Relleno", marco.transform, UIFab.S("HUD_Estamina_Relleno"), c, Vector2.zero, new Vector2(196, 4));
            rel.type = Image.Type.Filled; rel.fillMethod = Image.FillMethod.Horizontal; rel.fillOrigin = (int)Image.OriginHorizontal.Left;
            rel.fillAmount = 0; rel.color = oro;
            ui.barraRechazo = rel;
            ui.opcionAceptar = UIFab.Texto("Aceptar", p.transform, "", c, new Vector2(0, -40), new Vector2(240, 14), 13, TextAlignmentOptions.Left);
            ui.ayuda = UIFab.Texto("Ayuda", p.transform, "", c, new Vector2(0, -62), new Vector2(380, 12), 10, TextAlignmentOptions.Center, gris);
            ui.panel = fondo.gameObject;
            var fundido = hud.fundido != null ? hud.fundido.transform : null;
            if (fundido != null) fondo.transform.SetSiblingIndex(fundido.GetSiblingIndex());
            fondo.gameObject.SetActive(false);
            EditorUtility.SetDirty(hud);
            return "oferta del Charro";
        }
    }
}

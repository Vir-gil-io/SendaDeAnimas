// Nivel de prueba en greybox (GDD 4.2): bloques grises sin arte final donde se prueban todas las mecánicas antes de
// llevarlas a los niveles reales. Se conserva para probar cambios sin afectar el juego; no entra en la build.
// Menú: Senda de Ánimas > Construir nivel de prueba (greybox).

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace SendaDeAnimas.EditorTools
{
    public static partial class ConstructorJuego
    {
        public const string EscenaGreybox = "NivelPrueba_Greybox";
        const string CarpetaGreybox = "Assets/Tiles/Greybox";

        // Leyenda: # bloque gris · ~ charco (hace ruido) · = plataforma · J Juan · H Hachi · A altar · L lata · 1 recuerdo
        //          b escondite (carrizal) · S Sombra · Y La Llorona patrullando entre las dos y · ? pista
        static readonly string[] MapaGreybox =
        {
            "#                                                                #",
            "#                                     ===                        #",
            "# H J  A ? ? L ?        ? y ? b     Y       y  ? 1   ?    S      #",
            "##################~~~~~###########################################",
            "##################################################################",
            "##################################################################",
        };

        static readonly string[] PistasGreybox =
        {
            "Zona de caminata: A / D para moverse, Shift para correr, C para agacharse.",
            "Lata de petróleo: E para recogerla (+45 s de farol). F enciende y apaga el farol.",
            "Charco: caminar en el agua hace mucho ruido (radio 8).",
            "Enemigo que patrulla: La Llorona va y viene; el ruido y la luz la atraen.",
            "Escondite: E para esconderse; mantén E para contener la respiración.",
            "Recuerdo: E para recuperarlo (+10 de Voluntad).",
            "Sombra: Hachi gruñe, ladra y la disipa. R: «¡quieto!» / «¡ven!».",
        };

        [MenuItem("Senda de Ánimas/Construir nivel de prueba (greybox)", priority = 110)]
        public static void ConstruirGreyboxDesdeMenu() => EditorUtility.DisplayDialog("Senda de Ánimas", ConstruirGreybox(), "OK");

        /// <summary>Crea la escena NivelPrueba_Greybox con un Rule Tile gris y las piezas jugables del juego.</summary>
        public static string ConstruirGreybox()
        {
            if (_catalogo == null) CrearCatalogo();
            CrearRuleTileGris();

            var filas = MapaGreybox;
            int alto = filas.Length, ancho = filas.Max(f => f.Length);
            char Cel(int x, int r) => r >= 0 && r < alto && x >= 0 && x < filas[r].Length ? filas[r][x] : ' ';
            int CY(int r) => 2 - r;                                         // la fila 2 es el piso donde se para Juan

            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // los tiles se cargan después de crear la escena y de importar los sprites del Rule Tile
            TileBase Tile(string ruta) => AssetDatabase.LoadAssetAtPath<TileBase>(ruta) ?? throw new System.Exception("no se encontró " + ruta);
            var regla = Tile($"{CarpetaGreybox}/Greybox_RuleTile.asset");
            var tCharco = Tile("Assets/Tiles/Rio/Agua_Superficie.asset");
            var tPI = Tile("Assets/Tiles/Comun/Plataforma_Izq.asset");
            var tPC = Tile("Assets/Tiles/Comun/Plataforma_Centro.asset");
            var tPD = Tile("Assets/Tiles/Comun/Plataforma_Der.asset");
            var (cam, seg) = CrearCamara(new Color(0.16f, 0.16f, 0.18f));
            seg.minX = 0; seg.maxX = ancho; seg.minY = 1.6f; seg.maxY = 3f;
            var luz = new GameObject("Luz Global (gris neutro)").AddComponent<Light2D>();
            luz.lightType = Light2D.LightType.Global; luz.intensity = 0.8f; luz.color = Color.white;
            var vHerido = CrearVolumen("Volumen Herido", "Volumen_Herido", 1, 0);
            var vEbrio = CrearVolumen("Volumen Ebrio", "Volumen_Ebrio", 2, 0);
            var vRecuerdo = CrearVolumen("Volumen Recuerdo", "Volumen_Recuerdo", 3, 0);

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
                    go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
                    if (efector)
                    {
                        tc.usedByEffector = true;
                        var ef = go.AddComponent<PlatformEffector2D>(); ef.useOneWay = true; ef.surfaceArc = 160;
                    }
                }
                return tm;
            }
            var suelo = Mapa("Bloques (Rule Tile gris)", "Escenario", 0, Capa("Suelo"), true);
            var plataformas = Mapa("Plataforma", "Escenario", 1, Capa("Plataforma"), true, true);
            var agua = Mapa("Charco", "FrentePlano", 5, 0, false);
            agua.color = new Color(0.75f, 0.8f, 0.9f, 0.7f);

            var raiz = new GameObject("Nivel de prueba").transform;
            Transform Grupo(string n) { var g = new GameObject(n).transform; g.SetParent(raiz); return g; }
            var gEnem = Grupo("Enemigos"); var gObj = Grupo("Objetos"); var gEsc = Grupo("Escondites"); var gZonas = Grupo("Zonas");

            GameObject juan = null, hachi = null;
            Altar altar = null;
            int nPista = 0, nRecuerdo = 0;
            for (int r = 0; r < alto; r++)
                for (int x = 0; x < ancho; x++)
                {
                    char ch = Cel(x, r);
                    var cel = new Vector3Int(x, CY(r), 0);
                    var pie = new Vector3(x + 0.5f, CY(r), 0);
                    switch (ch)
                    {
                        case '#': suelo.SetTile(cel, regla); break;
                        case '~': agua.SetTile(cel, tCharco); suelo.SetTile(cel + Vector3Int.down, regla); break;
                        case '=':
                            bool izq = Cel(x - 1, r) == '=', der = Cel(x + 1, r) == '=';
                            plataformas.SetTile(cel, izq && der ? tPC : (!izq ? tPI : tPD));
                            break;
                        case 'J': juan = Poner(P("Juan_Jugable"), pie, null, "Juan"); break;
                        case 'H': hachi = Poner(P("Hachi_Jugable"), pie + Vector3.up * 0.1f, null, "Hachi"); break;
                        case 'A':
                            altar = Poner(P("Altar_Jugable"), pie, gObj, "Altar").GetComponent<Altar>();
                            altar.id = "altar_prueba"; altar.esInicio = true;
                            break;
                        case 'L': Poner(P("Lata_Jugable"), pie, gObj, "Lata de petróleo"); break;
                        case '1':
                        {
                            var dat = _catalogo.Buscar("dibujo_rosita");
                            var go = Poner(P("Recuerdo_Jugable"), pie + Vector3.up * 0.2f, gObj, "Recuerdo de prueba");
                            var rec = go.GetComponent<Recogible>();
                            rec.idRecuerdo = dat.id; rec.titulo = dat.titulo; rec.texto = dat.texto; rec.ilustracion = dat.ilustracion;
                            if (dat.icono != null) go.GetComponent<SpriteRenderer>().sprite = dat.icono;
                            nRecuerdo++;
                            break;
                        }
                        case 'b': Poner(P("CarrizalRespiracion_Jugable"), pie, gEsc, "Escondite (contener la respiración)"); break;
                        case 'S': Poner(P("Sombra_Jugable"), pie, gEnem, "Sombra").GetComponent<SombraIA>().radioDeriva = 2f; break;
                        case 'Y':
                        {
                            float li = x - 6, ld = x + 6;
                            for (int k = x - 1; k >= 0; k--) if (Cel(k, r) == 'y') { li = k + 0.5f; break; }
                            for (int k = x + 1; k < ancho; k++) if (Cel(k, r) == 'y') { ld = k + 0.5f; break; }
                            var l = Poner(P("Llorona_Jugable"), pie, gEnem, $"Enemigo que patrulla ({li:0}–{ld:0})").GetComponent<LloronaIA>();
                            l.limiteIzq = li; l.limiteDer = ld;
                            break;
                        }
                        case '?':
                        {
                            var z = Zona(gZonas, $"Pista {nPista + 1}", pie, new Vector2(1f, 4f), DisparadorZona.Tipo.Pista);
                            z.texto = nPista < PistasGreybox.Length ? PistasGreybox[nPista] : ""; z.duracion = 6f;
                            nPista++;
                            break;
                        }
                    }
                }

            // el charco: zona de agua que multiplica el ruido de los pasos
            int filaAgua = System.Array.FindIndex(filas, f => f.Contains("~"));
            int x0 = filas[filaAgua].IndexOf('~'), x1 = filas[filaAgua].LastIndexOf('~') + 1;
            var za = new GameObject($"Charco {x0}–{x1}");
            za.transform.SetParent(gZonas);
            za.transform.position = new Vector3((x0 + x1) / 2f, CY(filaAgua), 0);
            var bc = za.AddComponent<BoxCollider2D>(); bc.isTrigger = true; bc.size = new Vector2(x1 - x0, 1.6f); bc.offset = new Vector2(0, 0.6f);
            za.AddComponent<ZonaAgua>();

            var juego = new GameObject("Juego").AddComponent<Juego>();
            juego.nivelDePrueba = true;
            juego.numeroNivel = 0; juego.nombreNivel = "Nivel de prueba (greybox)";
            juego.altarInicial = altar;
            juego.camara = seg;
            juego.volumenHerido = vHerido; juego.volumenEbrio = vEbrio; juego.volumenRecuerdo = vRecuerdo;
            juego.totalRecuerdos = nRecuerdo;
            seg.objetivo = juan != null ? juan.transform : null;
            if (juan != null) cam.transform.position = new Vector3(juan.transform.position.x + 7.5f, 2, -10);
            juego.Hud = ConstruirHUD();
            CrearEventSystem();

            if (suelo.GetUsedTilesCount() == 0 || agua.GetUsedTilesCount() == 0)
                throw new System.Exception($"el terreno quedó vacío (bloques {suelo.GetUsedTilesCount()}, charco {agua.GetUsedTilesCount()})");
            EditorSceneManager.SaveScene(escena, $"Assets/Scenes/{EscenaGreybox}.unity");
            return $"{EscenaGreybox}: {ancho}×{alto} celdas, {nPista} pistas, Juan {(juan != null ? "✔" : "✖")}, Hachi {(hachi != null ? "✔" : "✖")}, " +
                   $"altar {(altar != null ? "✔" : "✖")}; no entra en la build";
        }

        /// <summary>Rule Tile gris: la cara superior es más clara y el relleno más oscuro, según si hay otro bloque encima.</summary>
        static void CrearRuleTileGris()
        {
            Directory.CreateDirectory(CarpetaGreybox);
            Sprite Bloque(string nombre, Color relleno, Color borde, bool tapa)
            {
                string ruta = $"{CarpetaGreybox}/{nombre}.png";
                var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                for (int y = 0; y < 32; y++)
                    for (int x = 0; x < 32; x++)
                    {
                        bool linea = x == 0 || y == 0 || (tapa && y >= 29);
                        tex.SetPixel(x, y, linea ? borde : relleno);
                    }
                File.WriteAllBytes(ruta, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
                var ti = (TextureImporter)AssetImporter.GetAtPath(ruta);
                ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = PPU; ti.filterMode = FilterMode.Point; ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
            }
            var superior = Bloque("Greybox_Superior", new Color(0.55f, 0.55f, 0.57f), new Color(0.72f, 0.72f, 0.74f), true);
            var interior = Bloque("Greybox_Interior", new Color(0.36f, 0.36f, 0.38f), new Color(0.3f, 0.3f, 0.32f), false);

            string rutaRegla = $"{CarpetaGreybox}/Greybox_RuleTile.asset";
            var regla = AssetDatabase.LoadAssetAtPath<RuleTile>(rutaRegla);
            if (regla == null) { regla = ScriptableObject.CreateInstance<RuleTile>(); AssetDatabase.CreateAsset(regla, rutaRegla); }
            regla.m_DefaultSprite = superior;
            regla.m_DefaultColliderType = Tile.ColliderType.Grid;
            regla.m_TilingRules = new List<RuleTile.TilingRule>
            {
                new RuleTile.TilingRule
                {
                    m_Sprites = new[] { interior },
                    m_ColliderType = Tile.ColliderType.Grid,
                    m_NeighborPositions = new List<Vector3Int> { Vector3Int.up },
                    m_Neighbors = new List<int> { RuleTile.TilingRuleOutput.Neighbor.This },
                },
            };
            EditorUtility.SetDirty(regla);
            AssetDatabase.SaveAssets();
        }
    }
}

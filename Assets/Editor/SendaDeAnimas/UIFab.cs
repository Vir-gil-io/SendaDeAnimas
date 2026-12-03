using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SendaDeAnimas.EditorTools
{
    /// <summary>Fábrica de elementos de uGUI en coordenadas de píxel virtual (480×270).</summary>
    public static class UIFab
    {
        static TMP_FontAsset _fuente;
        public static TMP_FontAsset Fuente => _fuente != null ? _fuente : (_fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/SendaPixel SDF.asset"));

        public static Sprite S(string nombre) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/UI/{nombre}.png")
                                                 ?? AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/UI/Teclas/{nombre}.png");

        public static RectTransform Rect(string nombre, Transform padre, Vector2 ancla, Vector2 pivote, Vector2 pos, Vector2 tam)
        {
            var go = new GameObject(nombre, typeof(RectTransform));
            go.transform.SetParent(padre, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = ancla;
            rt.pivot = pivote;
            rt.anchoredPosition = pos;
            rt.sizeDelta = tam;
            return rt;
        }

        public static RectTransform Estirar(string nombre, Transform padre)
        {
            var rt = Rect(nombre, padre, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Imagen(string nombre, Transform padre, Sprite sprite, Vector2 ancla, Vector2 pos, Vector2? tam = null, Image.Type tipo = Image.Type.Simple)
        {
            var rt = Rect(nombre, padre, ancla, new Vector2(0.5f, 0.5f), pos, tam ?? Vector2.one * 16);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = tipo;
            if (tam == null && sprite != null) rt.sizeDelta = sprite.rect.size;
            img.raycastTarget = false;
            return img;
        }

        public static Image Fondo(string nombre, Transform padre, Color color)
        {
            var rt = Estirar(nombre, padre);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static TextMeshProUGUI Texto(string nombre, Transform padre, string texto, Vector2 ancla, Vector2 pos, Vector2 tam,
                                            float tamano = 11, TextAlignmentOptions alin = TextAlignmentOptions.Center, Color? color = null)
        {
            var rt = Rect(nombre, padre, ancla, new Vector2(0.5f, 0.5f), pos, tam);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Fuente;
            t.fontSize = tamano;
            t.text = texto;
            t.alignment = alin;
            t.color = color ?? new Color(0.91f, 0.86f, 0.75f);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            t.extraPadding = false;
            return t;
        }

        public static Button Boton(string nombre, Transform padre, string etiqueta, Vector2 ancla, Vector2 pos, Vector2? tam = null)
        {
            var rt = Rect(nombre, padre, ancla, new Vector2(0.5f, 0.5f), pos, tam ?? new Vector2(124, 18));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = S("Boton_Normal");
            img.type = Image.Type.Sliced;
            var b = rt.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState
            {
                highlightedSprite = S("Boton_Resaltado"), selectedSprite = S("Boton_Resaltado"),
                pressedSprite = S("Boton_Presionado"), disabledSprite = S("Boton_Deshabilitado")
            };
            b.targetGraphic = img;
            rt.gameObject.AddComponent<SonidoBoton>();
            var t = Texto("Etiqueta", rt, etiqueta, new Vector2(0.5f, 0.5f), new Vector2(0, -1), rt.sizeDelta, 11);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return b;
        }

        public static Slider Deslizador(string nombre, Transform padre, string etiqueta, Vector2 ancla, Vector2 pos)
        {
            var fila = Rect(nombre, padre, ancla, new Vector2(0.5f, 0.5f), pos, new Vector2(200, 14));
            Texto("Etiqueta", fila, etiqueta, new Vector2(0, 0.5f), new Vector2(36, -1), new Vector2(72, 14), 11, TextAlignmentOptions.Left);
            var area = Rect("Slider", fila, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(110, 10));
            var s = area.gameObject.AddComponent<Slider>();
            var fondo = Imagen("Fondo", area, S("Slider_Fondo"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 6), Image.Type.Sliced);
            var zona = Rect("ZonaRelleno", area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(106, 6));
            var relleno = Imagen("Relleno", zona, S("Slider_Relleno"), new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 6), Image.Type.Sliced);
            var rr = relleno.rectTransform; rr.anchorMin = new Vector2(0, 0); rr.anchorMax = new Vector2(0, 1); rr.sizeDelta = new Vector2(4, 0);
            var zonaManija = Rect("ZonaManija", area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(102, 10));
            var manija = Imagen("Manija", zonaManija, S("Slider_Manija"), new Vector2(0, 0.5f), Vector2.zero, new Vector2(8, 10));
            manija.raycastTarget = true; fondo.raycastTarget = true;
            s.fillRect = rr;
            s.handleRect = manija.rectTransform;
            s.targetGraphic = manija;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0; s.maxValue = 1; s.value = 0.8f;
            area.gameObject.AddComponent<SonidoBoton>();
            return s;
        }

        public static Image Panel(string nombre, Transform padre, Vector2 tam, Vector2? pos = null)
        {
            var img = Imagen(nombre, padre, S("Panel_PapelPicado"), new Vector2(0.5f, 0.5f), pos ?? Vector2.zero, tam, Image.Type.Sliced);
            img.raycastTarget = true;
            return img;
        }

        /// <summary>Encadena la navegación vertical de una lista de selectables (teclado y mando).</summary>
        public static void NavegacionVertical(params Selectable[] items)
        {
            for (int i = 0; i < items.Length; i++)
            {
                var n = new Navigation { mode = Navigation.Mode.Explicit };
                n.selectOnUp = items[(i - 1 + items.Length) % items.Length];
                n.selectOnDown = items[(i + 1) % items.Length];
                if (items[i] is Slider) { n.selectOnLeft = null; n.selectOnRight = null; }
                items[i].navigation = n;
            }
        }
    }
}

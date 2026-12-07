using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Ayudantes para crear la interfaz por código (textos, imágenes, botones) con la fuente pixel
public static class UIFab
{
    public static readonly Color Oscuro = new Color(0.07f, 0.06f, 0.11f, 0.92f);
    public static readonly Color Dorado = new Color(1f, 0.82f, 0.3f);

    public static Canvas Canvas(string nombre, int orden = 0)
    {
        var go = new GameObject(nombre);
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = orden;
        var s = go.AddComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920, 1080);
        // Expand: siempre cabe el área de 1920x1080 completa, sea cual sea la proporción de la pantalla
        s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        go.AddComponent<GraphicRaycaster>();
        AsegurarEventSystem();
        return c;
    }

    public static void AsegurarEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    public static RectTransform Rect(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = ancla;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        return rt;
    }

    // Panel que cubre todo su padre
    public static Image Fondo(Transform padre, Color color, string nombre = "Fondo")
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.color = color;
        return img;
    }

    public static Text Texto(Transform padre, string texto, int tam, Vector2 ancla, Vector2 pos, Vector2 caja,
                             TextAnchor alineacion = TextAnchor.MiddleCenter, Color? color = null, bool sombra = true)
    {
        var rt = Rect(padre, "Texto", ancla, pos, caja);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Catalogo.I.fuente;
        t.text = Pixel(texto);
        t.fontSize = tam;
        t.alignment = alineacion;
        t.color = color ?? Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.lineSpacing = 1.3f;
        t.raycastTarget = false;
        if (sombra)
        {
            var s = rt.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, 0.9f);
            s.effectDistance = new Vector2(Mathf.Max(2, tam / 10), -Mathf.Max(2, tam / 10));
        }
        return t;
    }

    public static Image Imagen(Transform padre, Sprite s, Vector2 ancla, Vector2 pos, Vector2 tam, Color? color = null)
    {
        var rt = Rect(padre, "Imagen", ancla, pos, tam);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = s;
        img.color = color ?? Color.white;
        img.preserveAspect = s != null;
        img.raycastTarget = false;
        return img;
    }

    public static Button Boton(Transform padre, string texto, Vector2 ancla, Vector2 pos, Vector2 tam, UnityAction accion, int tamTexto = 28)
    {
        var rt = Rect(padre, "Boton " + texto, ancla, pos, tam);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = Color.white;
        var b = rt.gameObject.AddComponent<Button>();
        var col = b.colors;
        col.normalColor = new Color(0.18f, 0.14f, 0.28f, 0.95f);
        col.highlightedColor = new Color(0.45f, 0.3f, 0.65f, 1f);
        col.selectedColor = new Color(0.85f, 0.55f, 0.15f, 1f);
        col.pressedColor = new Color(1f, 0.85f, 0.3f, 1f);
        col.disabledColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);
        col.fadeDuration = 0.05f;
        b.colors = col;
        b.onClick.AddListener(accion);
        b.onClick.AddListener(() => Sonido.Efecto("sfx_confirmar", 0.6f, 0f));
        var t = Texto(rt, texto, tamTexto, new Vector2(0.5f, 0.5f), Vector2.zero, tam - new Vector2(20, 0));
        t.name = "Etiqueta";
        return b;
    }

    public static void Seleccionar(GameObject go)
    {
        var es = EventSystem.current;
        if (es == null) return;
        es.SetSelectedGameObject(null);
        if (go != null) es.SetSelectedGameObject(go);
    }

    public static void CambiarTexto(Button b, string texto)
    {
        var t = b.GetComponentInChildren<Text>();
        if (t != null) t.text = Pixel(texto);
    }

    // En Press Start 2P las mayúsculas con tilde se dibujan pequeñas y parecen minúsculas,
    // así que en los textos del juego se les quita la tilde (la Ñ sí se ve bien)
    public static string Pixel(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        return s.Replace('Á', 'A').Replace('É', 'E').Replace('Í', 'I').Replace('Ó', 'O').Replace('Ú', 'U');
    }
}

// Anima una imagen de la interfaz con una lista de sprites (para mostrar a los luchadores)
public class AnimUI : MonoBehaviour
{
    public Sprite[] cuadros;
    public float fps = 8f;
    private Image m_Img;
    private float m_T;

    private void Awake() { m_Img = GetComponent<Image>(); }

    public void Poner(Sprite[] c, float f = 8f)
    {
        cuadros = c; fps = f; m_T = 0f;
        if (m_Img == null) m_Img = GetComponent<Image>();
        if (c != null && c.Length > 0) m_Img.sprite = c[0];
    }

    private void Update()
    {
        if (cuadros == null || cuadros.Length == 0) return;
        m_T += Time.unscaledDeltaTime;
        m_Img.sprite = cuadros[(int)(m_T * fps) % cuadros.Length];
    }
}

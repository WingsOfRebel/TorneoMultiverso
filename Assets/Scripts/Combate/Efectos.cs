using UnityEngine;

// Un efecto visual corto: se mueve, crece y se desvanece, y luego se destruye
public class EfectoTemporal : MonoBehaviour
{
    public Sprite[] cuadros;
    public float fps = 15f;
    public float vida = 0.3f;
    public Vector3 velocidad;
    public float gravedad;
    public float escalaFinal = 1f;
    public bool desvanecer = true;
    public bool tiempoReal;

    private SpriteRenderer m_Sr;
    private float m_T;
    private Vector3 m_Escala0;
    private Color m_Color0;

    private void Start()
    {
        m_Sr = GetComponent<SpriteRenderer>();
        m_Escala0 = transform.localScale;
        m_Color0 = m_Sr.color;
    }

    private void Update()
    {
        float dt = tiempoReal ? Time.unscaledDeltaTime : Time.deltaTime;
        m_T += dt;
        float k = m_T / vida;
        if (k >= 1f) { Destroy(gameObject); return; }
        if (cuadros != null && cuadros.Length > 1) m_Sr.sprite = cuadros[Mathf.Min(cuadros.Length - 1, (int)(m_T * fps))];
        velocidad.y -= gravedad * dt;
        transform.position += velocidad * dt;
        transform.localScale = Vector3.Lerp(m_Escala0, m_Escala0 * escalaFinal, k);
        if (desvanecer)
        {
            var c = m_Color0;
            c.a = m_Color0.a * (1f - k);
            m_Sr.color = c;
        }
    }
}

// Efectos de la pelea: chispas de golpe, polvo, anillos, humo y la explosión de KO
public static class Efectos
{
    private static EfectoTemporal Crear(Sprite s, Vector3 pos, Color col, float escala, float vida, int orden = 20)
    {
        if (s == null) return null;
        var go = new GameObject("Efecto");
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * escala;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.color = col;
        sr.sortingOrder = orden;
        var e = go.AddComponent<EfectoTemporal>();
        e.vida = vida;
        return e;
    }

    public static void Golpe(Vector3 pos, float fuerza, Color color)
    {
        var cat = Catalogo.I;
        // Brillo de color debajo de la chispa para que el golpe se note más
        var b = Crear(cat.brillo, pos, new Color(color.r, color.g, color.b, 0.75f), 0.45f + fuerza * 0.05f, 0.2f, 21);
        if (b != null) b.escalaFinal = 1.6f;
        var e = Crear(cat.chispa, pos, Color.white, 0.6f + fuerza * 0.05f, 0.18f, 22);
        if (e != null) { e.escalaFinal = 1.8f; e.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 90f)); }
        int n = 3 + Mathf.Min(12, (int)(fuerza / 3f));
        for (int i = 0; i < n; i++)
        {
            var p = Crear(cat.punto, pos, Color.Lerp(color, Color.white, 0.4f), 0.14f, 0.35f, 21);
            if (p == null) continue;
            p.velocidad = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(3f, 6f + fuerza * 0.2f));
            p.escalaFinal = 0.2f;
        }
    }

    public static void Polvo(Vector3 pos)
    {
        var cat = Catalogo.I;
        if (cat.polvo == null || cat.polvo.Length == 0) return;
        var e = Crear(cat.polvo[0], pos + Vector3.up * 0.1f, Color.white, 1f, 0.33f, 19);
        if (e == null) return;
        e.cuadros = cat.polvo;
        e.fps = 18f;
        e.desvanecer = false;
    }

    public static void Anillo(Vector3 pos, Color color, float tam)
    {
        var e = Crear(Catalogo.I.escudo, pos, new Color(color.r, color.g, color.b, 0.9f), 0.15f * tam, 0.3f, 21);
        if (e != null) e.escalaFinal = 4f;
    }

    // Destello grande: brillo de color, estrella blanca y anillo (recuperación, onda, contraataque...)
    public static void Destello(Vector3 pos, Color color, float tam)
    {
        var cat = Catalogo.I;
        var b = Crear(cat.brillo, pos, new Color(color.r, color.g, color.b, 0.9f), 0.7f * tam, 0.35f, 23);
        if (b != null) b.escalaFinal = 1.8f;
        var s = Crear(cat.destello, pos, Color.white, 1.1f * tam, 0.28f, 24);
        if (s != null) { s.escalaFinal = 0.25f; s.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 45f)); }
        var a = Crear(cat.escudo, pos, new Color(color.r, color.g, color.b, 1f), 0.25f * tam, 0.38f, 22);
        if (a != null) a.escalaFinal = 4.5f;
    }

    // Copia que se desvanece de un sprite (estela de la onda o imagen fantasma del luchador)
    public static void Estela(Sprite s, Vector3 pos, Color color, bool flip, float escala, float vida = 0.2f, int orden = 9)
    {
        var e = Crear(s, pos, color, escala, vida, orden);
        if (e == null) return;
        e.escalaFinal = 0.85f;
        e.GetComponent<SpriteRenderer>().flipX = flip;
    }

    public static void Humo(Vector3 pos)
    {
        var e = Crear(Catalogo.I.punto, pos, new Color(1f, 1f, 1f, 0.55f), 0.25f, 0.4f, 8);
        if (e != null) e.escalaFinal = 2.2f;
    }

    // Explosión de KO en el borde de la pantalla
    public static void KO(Vector3 pos, Color color)
    {
        var cat = Catalogo.I;
        var e = Crear(cat.chispa, pos, Color.white, 4f, 0.45f, 30);
        if (e != null) e.escalaFinal = 3f;
        var anillo = Crear(cat.escudo, pos, color, 1f, 0.6f, 29);
        if (anillo != null) anillo.escalaFinal = 7f;
        for (int i = 0; i < 36; i++)
        {
            var p = Crear(cat.punto, pos, Color.Lerp(color, Color.white, Random.Range(0f, 0.5f)), Random.Range(0.2f, 0.45f), Random.Range(0.5f, 0.9f), 28);
            if (p == null) continue;
            p.velocidad = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(6f, 16f));
            p.escalaFinal = 0.1f;
        }
    }
}

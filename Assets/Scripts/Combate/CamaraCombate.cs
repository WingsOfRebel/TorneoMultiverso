using UnityEngine;

// Cámara que se acerca y se aleja para que siempre se vean todos los luchadores
public class CamaraCombate : MonoBehaviour
{
    public Combate combate;
    public float tamMin = 4.6f, tamMax = 8f;

    private Camera m_Cam;
    private Vector3 m_Base, m_Vel;
    private float m_TamVel, m_Sacudida;

    private void Awake()
    {
        m_Cam = GetComponent<Camera>();
        m_Base = transform.position;
    }

    public void Sacudir(float fuerza) { m_Sacudida = Mathf.Max(m_Sacudida, Mathf.Min(fuerza, 3f)); }

    private void LateUpdate()
    {
        if (combate == null || combate.escenario == null) return;
        Rect zona = combate.escenario.zonaCamara;
        bool hay = false;
        Vector2 min = Vector2.zero, max = Vector2.zero;
        foreach (var l in combate.luchadores)
        {
            if (l == null || !l.Activo) continue;
            Vector2 p = (Vector2)l.transform.position + Vector2.up * 0.8f;
            p.x = Mathf.Clamp(p.x, zona.xMin, zona.xMax);
            p.y = Mathf.Clamp(p.y, zona.yMin, zona.yMax);
            if (!hay) { min = max = p; hay = true; }
            else { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
        }
        if (!hay) min = max = new Vector2(0f, 2f);

        Vector2 centro = (min + max) / 2f + Vector2.up * 0.6f;
        float alto = (max.y - min.y) / 2f + 2.2f;
        float ancho = ((max.x - min.x) / 2f + 3f) / m_Cam.aspect;
        float tam = Mathf.Clamp(Mathf.Max(alto, ancho), tamMin, tamMax);
        m_Cam.orthographicSize = Mathf.SmoothDamp(m_Cam.orthographicSize, tam, ref m_TamVel, 0.3f, Mathf.Infinity, Time.unscaledDeltaTime);

        float h = m_Cam.orthographicSize, w = h * m_Cam.aspect;
        centro.x = zona.width > 2f * w ? Mathf.Clamp(centro.x, zona.xMin + w, zona.xMax - w) : zona.center.x;
        centro.y = zona.height > 2f * h ? Mathf.Clamp(centro.y, zona.yMin + h, zona.yMax - h) : zona.center.y;

        m_Base = Vector3.SmoothDamp(m_Base, new Vector3(centro.x, centro.y, -10f), ref m_Vel, 0.22f, Mathf.Infinity, Time.unscaledDeltaTime);
        m_Sacudida = Mathf.MoveTowards(m_Sacudida, 0f, Time.unscaledDeltaTime * 4f);
        Vector3 temblor = (Vector3)(Random.insideUnitCircle * m_Sacudida * 0.18f);
        transform.position = m_Base + temblor;
    }

    // Lleva un punto del mundo al borde visible de la cámara (para la explosión de KO)
    public Vector3 DentroDeVista(Vector3 p, float margen = 0.6f)
    {
        float h = m_Cam.orthographicSize - margen, w = m_Cam.orthographicSize * m_Cam.aspect - margen;
        Vector3 c = m_Base;
        return new Vector3(Mathf.Clamp(p.x, c.x - w, c.x + w), Mathf.Clamp(p.y, c.y - h, c.y + h), 0f);
    }
}

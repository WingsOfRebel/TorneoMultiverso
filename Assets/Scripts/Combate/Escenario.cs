using UnityEngine;

// Datos de un escenario: tamaño del piso, zonas de cámara y de KO, y puntos de inicio
public class Escenario : MonoBehaviour
{
    public string nombre;
    public float ancho = 14f;
    public Rect zonaMuerte;     // si un luchador sale de aquí, pierde una vida
    public Rect zonaCamara;     // la cámara no sale de aquí
    public Vector2[] inicios;
    public Vector2 reaparicion = new Vector2(0f, 5.5f);

    public float BordeIzq => -ancho / 2f;
    public float BordeDer => ancho / 2f;

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(zonaMuerte.center, zonaMuerte.size);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(zonaCamara.center, zonaCamara.size);
    }
}

// El fondo se mueve un poco menos que la cámara para dar profundidad
public class Parallax : MonoBehaviour
{
    public float factor = 0.85f;
    private Transform m_Cam;
    private Vector3 m_Base;

    private void Start()
    {
        m_Cam = Camera.main != null ? Camera.main.transform : null;
        m_Base = transform.position;
    }

    private void LateUpdate()
    {
        if (m_Cam == null) return;
        transform.position = new Vector3(m_Base.x + m_Cam.position.x * factor, m_Base.y + m_Cam.position.y * factor, m_Base.z);
    }
}

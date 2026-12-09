using UnityEngine;

// Bot sencillo: persigue al rival más cercano, ataca de cerca, a veces carga un smash o ataca en carrera,
// lanza su onda o su proyectil de lejos, se cubre con el escudo o contraataca, y trata de volver al escenario si lo sacan.
public class IA : MonoBehaviour
{
    private Luchador m_Yo;
    private ControlBot m_C;
    private Combate m_Combate;
    private Luchador m_Objetivo;
    private float m_Decision, m_CambioObjetivo, m_EscudoHasta;

    public void Iniciar(Luchador yo, ControlBot c, Combate cb)
    {
        m_Yo = yo; m_C = c; m_Combate = cb;
    }

    private void Update()
    {
        if (m_Yo == null || !m_Combate.Activo || !m_Yo.Activo) { m_C?.Soltar(); return; }
        if (Time.time < m_Decision) return;
        m_Decision = Time.time + Random.Range(0.12f, 0.26f);   // tiempo de reacción

        var esc = m_Combate.escenario;
        Vector2 p = m_Yo.transform.position;
        m_C.deseoEscudo = false;

        // Fuera del escenario: volver
        bool fuera = p.x < esc.BordeIzq - 0.1f || p.x > esc.BordeDer + 0.1f || p.y < -0.6f;
        if (fuera)
        {
            float haciaCentro = Mathf.Sign(-p.x);
            m_C.deseoMover = new Vector2(haciaCentro, 0f);
            if (m_Yo.estado == Luchador.Estado.Normal && m_Yo.Velocidad.y < 1f)
            {
                if (m_Yo.saltosAire > 0) m_C.PulsarSalto(0.25f);
                else if (!m_Yo.recuperacionUsada && p.y < 1f)
                {
                    m_C.deseoMover = new Vector2(haciaCentro, 1f);
                    m_C.PulsarEspecial();
                }
            }
            return;
        }

        // Elegir al rival más cercano cada cierto tiempo
        if (m_Objetivo == null || !m_Objetivo.Activo || Time.time > m_CambioObjetivo)
        {
            m_Objetivo = null;
            float mejor = float.MaxValue;
            foreach (var l in m_Combate.luchadores)
            {
                if (l == null || l == m_Yo || !l.Activo || l.vidas <= 0) continue;
                float d = Vector2.Distance(l.transform.position, p);
                if (d < mejor) { mejor = d; m_Objetivo = l; }
            }
            m_CambioObjetivo = Time.time + 1.5f;
        }
        if (m_Objetivo == null) { m_C.deseoMover = Vector2.zero; return; }

        Vector2 d2 = (Vector2)m_Objetivo.transform.position - p;
        float lado = Mathf.Sign(d2.x);

        // Cubrirse si el rival ataca de cerca
        if (Time.time < m_EscudoHasta) { m_C.deseoMover = Vector2.zero; m_C.deseoEscudo = true; return; }
        float defensa = Random.value;
        if (m_Objetivo.Atacando && d2.magnitude < 1.8f && m_Yo.estado == Luchador.Estado.Normal && defensa < 0.1f)
        {
            // Contraataque: abajo + especial
            m_C.deseoMover = new Vector2(0f, -1f);
            m_C.PulsarEspecial();
            return;
        }
        if (m_Objetivo.Atacando && d2.magnitude < 1.8f && m_Yo.EnSuelo && defensa < 0.35f)
        {
            m_EscudoHasta = Time.time + Random.Range(0.25f, 0.45f);
            m_C.deseoMover = Vector2.zero;
            m_C.deseoEscudo = true;
            return;
        }

        if (Mathf.Abs(d2.x) > 1.2f)
        {
            Vector2 mover = new Vector2(lado, 0f);
            // No tirarse del borde persiguiendo
            if ((p.x < esc.BordeIzq + 0.7f && lado < 0) || (p.x > esc.BordeDer - 0.7f && lado > 0)) mover.x = 0f;
            m_C.deseoMover = mover;
            if (Mathf.Abs(d2.y) < 1f && Mathf.Abs(d2.x) > 3f && Random.value < 0.12f)
            {
                // De lejos: su proyectil propio (lado + especial) o la onda de energía (especial solo)
                bool propio = m_Yo.datos.tipoEspecial == TipoEspecial.Proyectil && Random.value < 0.5f;
                m_C.deseoMover = new Vector2(lado * (propio ? 1f : 0.4f), 0f);
                m_C.PulsarEspecial();
            }
            else if (m_Yo.EnSuelo && mover.x != 0f && Mathf.Abs(d2.x) < 3f && Mathf.Abs(d2.y) < 0.8f
                     && Mathf.Abs(m_Yo.Velocidad.x) > m_Yo.datos.velocidad * 0.7f && Random.value < 0.3f)
                m_C.PulsarAtaque(0.05f);   // ataque en carrera
            else if (d2.y > 1.4f && m_Yo.EnSuelo && Random.value < 0.35f) m_C.PulsarSalto(0.3f);
            else if (d2.y > 1.4f && !m_Yo.EnSuelo && m_Yo.saltosAire > 0 && Random.value < 0.2f) m_C.PulsarSalto(0.2f);
        }
        else
        {
            // De cerca: mirar al rival y atacar
            m_C.deseoMover = new Vector2(lado * 0.35f, 0f);
            float r = Random.value;
            if (d2.y > 1.1f) { m_C.deseoMover = new Vector2(0f, 1f); m_C.PulsarAtaque(0.05f); }
            else if (r < 0.5f) { if (Random.value < 0.5f) m_C.deseoMover = new Vector2(lado, 0f); m_C.PulsarAtaque(0.05f); }
            else if (r < 0.7f) m_C.PulsarAtaque(Random.Range(0.3f, 0.8f));
            else if (r < 0.8f) { m_C.deseoMover = new Vector2(lado, 0f); m_C.PulsarEspecial(); }   // especial propio
            else if (r < 0.88f) m_C.PulsarSalto(0.15f);
        }
    }
}

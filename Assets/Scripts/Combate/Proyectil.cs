using UnityEngine;

// Proyectil de un especial (bala, vapor o sangre). Avanza recto y golpea al primer rival.
public class Proyectil : MonoBehaviour
{
    private Luchador m_Dueno;
    private DatosLuchador m_D;
    private SpriteRenderer m_Sr;
    private float m_Dir, m_Vida, m_T;

    public void Iniciar(Luchador dueno, Vector3 pos, float dir)
    {
        m_Dueno = dueno;
        m_D = dueno.datos;
        m_Dir = dir;
        m_Vida = m_D.proyectilVida;
        transform.position = pos;
        transform.localScale = Vector3.one * m_D.proyectilEscala;
        m_Sr = gameObject.AddComponent<SpriteRenderer>();
        m_Sr.sprite = m_D.proyectil[0];
        m_Sr.flipX = dir < 0f;
        m_Sr.sortingOrder = 18;
    }

    private void Update()
    {
        m_T += Time.deltaTime;
        if (m_D.proyectil.Length > 1) m_Sr.sprite = m_D.proyectil[(int)(m_T * 12f) % m_D.proyectil.Length];
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        transform.position += new Vector3(m_Dir * m_D.proyectilVelocidad * dt, 0f, 0f);
        m_Vida -= dt;
        if (m_Vida <= 0f) { Destroy(gameObject); return; }

        Vector2 caja = m_D.proyectilCaja * m_D.proyectilEscala;
        foreach (var h in Physics2D.OverlapBoxAll(transform.position, caja, 0f, Combate.MascaraLuchador))
        {
            var l = h.GetComponent<Luchador>();
            if (l == null || l == m_Dueno || !l.Activo) continue;
            if (l.RecibirGolpe(m_D.especial, m_Dueno, 1f, m_Dir))
            {
                Destroy(gameObject);
                return;
            }
        }
        if (Physics2D.OverlapBox(transform.position, caja * 0.5f, 0f, Combate.MascaraEscenario) != null)
        {
            Efectos.Golpe(transform.position, 3f, Color.white);
            Destroy(gameObject);
        }
    }
}

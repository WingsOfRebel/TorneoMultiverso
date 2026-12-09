using System.Collections.Generic;
using UnityEngine;

// Proyectil: el especial propio (bala, vapor o sangre) o la onda de energía de cada luchador.
// Avanza recto, golpea al primer rival y choca con otros proyectiles.
public class Proyectil : MonoBehaviour
{
    private static readonly List<Proyectil> s_Activos = new List<Proyectil>();

    private Luchador m_Dueno;
    private Ataque m_Ataque;
    private Sprite[] m_Cuadros, m_Nucleo;
    private SpriteRenderer m_Sr, m_SrNucleo;
    private Vector2 m_Caja;
    private Color m_Color = Color.white;
    private float m_Dir, m_Vel, m_Vida, m_T, m_RelojEstela, m_Escala;
    private bool m_EsOnda, m_Muerto;

    // Especial propio del luchador
    public void Iniciar(Luchador dueno, Vector3 pos, float dir)
    {
        var d = dueno.datos;
        Preparar(dueno, pos, dir, d.especial, d.proyectil, d.proyectilVelocidad, d.proyectilVida, d.proyectilEscala, d.proyectilCaja);
    }

    // Onda de energía: halo del color del luchador con un núcleo blanco encima
    public void IniciarOnda(Luchador dueno, Vector3 pos, float dir)
    {
        var cat = Catalogo.I;
        var d = dueno.datos;
        m_EsOnda = true;
        m_Color = d.colorOnda;
        Preparar(dueno, pos, dir, d.onda, cat.ondaHalo, 9f, 1.25f, 1.7f, new Vector2(0.55f, 0.45f));
        m_Sr.color = new Color(m_Color.r, m_Color.g, m_Color.b, 0.95f);
        m_Nucleo = cat.ondaNucleo;
        var n = new GameObject("Nucleo");
        n.transform.SetParent(transform, false);
        m_SrNucleo = n.AddComponent<SpriteRenderer>();
        m_SrNucleo.sprite = m_Nucleo != null && m_Nucleo.Length > 0 ? m_Nucleo[0] : null;
        m_SrNucleo.flipX = dir < 0f;
        m_SrNucleo.sortingOrder = 19;
        m_SrNucleo.color = Color.Lerp(Color.white, m_Color, 0.15f);
    }

    private void Preparar(Luchador dueno, Vector3 pos, float dir, Ataque a, Sprite[] cuadros, float vel, float vida, float escala, Vector2 caja)
    {
        m_Dueno = dueno;
        m_Ataque = a;
        m_Cuadros = cuadros;
        m_Dir = dir;
        m_Vel = vel;
        m_Vida = vida;
        m_Escala = escala;
        m_Caja = caja * escala;
        transform.position = pos;
        transform.localScale = Vector3.one * escala;
        m_Sr = gameObject.AddComponent<SpriteRenderer>();
        m_Sr.sprite = cuadros != null && cuadros.Length > 0 ? cuadros[0] : null;
        m_Sr.flipX = dir < 0f;
        m_Sr.sortingOrder = 18;
        s_Activos.Add(this);
    }

    private void OnDestroy() { s_Activos.Remove(this); }

    private void Quitar()
    {
        m_Muerto = true;
        Destroy(gameObject);
    }

    private void Update()
    {
        m_T += Time.deltaTime;
        int i = (int)(m_T * 12f);
        if (m_Cuadros != null && m_Cuadros.Length > 1) m_Sr.sprite = m_Cuadros[i % m_Cuadros.Length];
        if (m_SrNucleo != null && m_Nucleo != null && m_Nucleo.Length > 1) m_SrNucleo.sprite = m_Nucleo[i % m_Nucleo.Length];
        if (m_EsOnda)
        {
            // Late un poco y deja una estela del mismo color
            transform.localScale = Vector3.one * m_Escala * (1f + 0.08f * Mathf.Sin(m_T * 30f));
            m_RelojEstela -= Time.deltaTime;
            if (m_RelojEstela <= 0f)
            {
                Efectos.Estela(m_Sr.sprite, transform.position, new Color(m_Color.r, m_Color.g, m_Color.b, 0.45f), m_Dir < 0f, m_Escala, 0.18f, 17);
                m_RelojEstela = 0.035f;
            }
        }
    }

    private void FixedUpdate()
    {
        if (m_Muerto) return;
        float dt = Time.fixedDeltaTime;
        transform.position += new Vector3(m_Dir * m_Vel * dt, 0f, 0f);
        m_Vida -= dt;
        if (m_Vida <= 0f)
        {
            if (m_EsOnda) Efectos.Destello(transform.position, m_Color, 0.6f);
            Quitar();
            return;
        }

        // Dos proyectiles de distintos luchadores se anulan al chocar
        foreach (var otro in s_Activos)
        {
            if (otro == this || otro == null || otro.m_Muerto || otro.m_Dueno == m_Dueno) continue;
            if (((Vector2)(otro.transform.position - transform.position)).magnitude < 0.6f)
            {
                Efectos.Destello((transform.position + otro.transform.position) / 2f, Color.Lerp(m_Color, otro.m_Color, 0.5f), 1.2f);
                Sonido.Efecto("sfx_escudo", 0.7f);
                otro.Quitar();
                Quitar();
                return;
            }
        }

        foreach (var h in Physics2D.OverlapBoxAll(transform.position, m_Caja, 0f, Combate.MascaraLuchador))
        {
            var l = h.GetComponent<Luchador>();
            if (l == null || l == m_Dueno || !l.Activo) continue;
            if (l.RecibirGolpe(m_Ataque, m_Dueno, 1f, m_Dir))
            {
                if (m_EsOnda) Efectos.Destello(transform.position, m_Color, 1.4f);
                Quitar();
                return;
            }
        }
        if (Physics2D.OverlapBox(transform.position, m_Caja * 0.5f, 0f, Combate.MascaraEscenario) != null)
        {
            if (m_EsOnda) Efectos.Destello(transform.position, m_Color, 0.9f);
            else Efectos.Golpe(transform.position, 3f, Color.white);
            Quitar();
        }
    }
}

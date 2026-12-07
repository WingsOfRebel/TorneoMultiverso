using System.Collections.Generic;
using UnityEngine;

// Reproduce animaciones cuadro por cuadro (listas de sprites)
public class AnimadorSprite : MonoBehaviour
{
    public SpriteRenderer sr;
    public bool pausado;

    private readonly Dictionary<string, Sprite[]> m_Anims = new Dictionary<string, Sprite[]>();
    private Sprite[] m_Actual;
    private float m_Tiempo, m_Fps;
    private bool m_Bucle;

    public string Nombre { get; private set; }
    public int Cuadro { get; private set; }

    public void Cargar(DatosLuchador d)
    {
        m_Anims.Clear();
        foreach (var a in d.animaciones)
            if (a.cuadros != null && a.cuadros.Length > 0) m_Anims[a.nombre] = a.cuadros;
    }

    public bool Tiene(string n) => n != null && m_Anims.ContainsKey(n);
    public int Cuadros(string n) => Tiene(n) ? m_Anims[n].Length : 0;

    public void Reproducir(string n, float fps, bool bucle, bool reiniciar = false)
    {
        if (!Tiene(n)) n = "idle";
        if (!Tiene(n)) return;
        if (n == Nombre && !reiniciar && m_Fps > 0) { m_Fps = fps; m_Bucle = bucle; return; }
        Nombre = n;
        m_Actual = m_Anims[n];
        m_Tiempo = 0;
        m_Fps = fps;
        m_Bucle = bucle;
        Cuadro = 0;
        sr.sprite = m_Actual[0];
    }

    // Muestra un cuadro fijo (sin avanzar)
    public void Fijar(string n, int cuadro)
    {
        if (!Tiene(n)) n = "idle";
        if (!Tiene(n)) return;
        Nombre = n;
        m_Actual = m_Anims[n];
        m_Fps = 0;
        Cuadro = Mathf.Clamp(cuadro, 0, m_Actual.Length - 1);
        sr.sprite = m_Actual[Cuadro];
    }

    private void Update()
    {
        if (pausado || m_Actual == null || m_Fps <= 0) return;
        m_Tiempo += Time.deltaTime;
        int c = (int)(m_Tiempo * m_Fps);
        c = m_Bucle ? c % m_Actual.Length : Mathf.Min(c, m_Actual.Length - 1);
        if (c != Cuadro)
        {
            Cuadro = c;
            sr.sprite = m_Actual[c];
        }
    }
}

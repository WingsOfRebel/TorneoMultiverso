using System.Collections.Generic;
using UnityEngine;

// Música, efectos y narrador. Se crea solo la primera vez que se usa y vive entre escenas.
public class Sonido : MonoBehaviour
{
    private static Sonido s_Instancia;
    private static Sonido I
    {
        get
        {
            if (s_Instancia == null)
            {
                var go = new GameObject("Sonido");
                DontDestroyOnLoad(go);
                s_Instancia = go.AddComponent<Sonido>();
            }
            return s_Instancia;
        }
    }

    private AudioSource m_Musica, m_Voz;
    private AudioSource[] m_Efectos;
    private int m_Siguiente;
    private readonly Dictionary<string, AudioClip> m_Clips = new Dictionary<string, AudioClip>();
    private readonly Queue<AudioClip> m_Cola = new Queue<AudioClip>();
    private string m_MusicaActual;

    private void Awake()
    {
        m_Musica = gameObject.AddComponent<AudioSource>();
        m_Musica.loop = true;
        m_Voz = gameObject.AddComponent<AudioSource>();
        m_Efectos = new AudioSource[10];
        for (int i = 0; i < m_Efectos.Length; i++) m_Efectos[i] = gameObject.AddComponent<AudioSource>();
        foreach (var c in Resources.LoadAll<AudioClip>("Audio")) m_Clips[c.name] = c;
        foreach (var c in Resources.LoadAll<AudioClip>("Audio/Narrador")) m_Clips[c.name] = c;
    }

    private void Update()
    {
        // El narrador dice las frases en orden, una detrás de otra
        if (!m_Voz.isPlaying && m_Cola.Count > 0)
        {
            m_Voz.clip = m_Cola.Dequeue();
            m_Voz.Play();
        }
    }

    public static void Efecto(string nombre, float volumen = 1f, float variacion = 0.06f)
    {
        var s = I;
        if (!s.m_Clips.TryGetValue(nombre, out var clip)) return;
        var fuente = s.m_Efectos[s.m_Siguiente];
        s.m_Siguiente = (s.m_Siguiente + 1) % s.m_Efectos.Length;
        fuente.pitch = 1f + Random.Range(-variacion, variacion);
        fuente.volume = volumen;
        fuente.clip = clip;
        fuente.Play();
    }

    // Agrega una frase a la cola del narrador
    public static void Narrar(string nombre)
    {
        var s = I;
        if (s.m_Clips.TryGetValue(nombre, out var clip)) s.m_Cola.Enqueue(clip);
    }

    // Corta lo que esté diciendo y dice esta frase ya
    public static void NarrarYa(string nombre)
    {
        var s = I;
        s.m_Cola.Clear();
        s.m_Voz.Stop();
        Narrar(nombre);
    }

    public static void Musica(string nombre, float volumen = 0.45f, bool bucle = true)
    {
        var s = I;
        if (s.m_MusicaActual == nombre && s.m_Musica.isPlaying) return;
        if (!s.m_Clips.TryGetValue(nombre, out var clip)) return;
        s.m_MusicaActual = nombre;
        s.m_Musica.clip = clip;
        s.m_Musica.loop = bucle;
        s.m_Musica.volume = volumen;
        s.m_Musica.Play();
    }

    public static void DetenerMusica()
    {
        var s = I;
        s.m_Musica.Stop();
        s.m_MusicaActual = null;
    }
}

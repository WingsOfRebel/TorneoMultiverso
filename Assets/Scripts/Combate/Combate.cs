using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Controla la pelea: arma el escenario y los luchadores, la cuenta regresiva, los KO,
// la reaparición, el HUD con % y vidas, la pausa y la pantalla de ganador.
public class Combate : MonoBehaviour
{
    public static int MascaraLuchador, MascaraSuelo, MascaraEscenario;

    public Escenario escenario;
    public readonly List<Luchador> luchadores = new List<Luchador>();
    public bool Activo { get; private set; }

    private CamaraCombate m_Camara;
    private bool m_Terminado, m_Pausado;
    private readonly List<Luchador> m_Eliminados = new List<Luchador>();

    // HUD
    private Canvas m_Canvas;
    private Text m_Centro;
    private Text[] m_Porcentajes, m_Etiquetas;
    private RectTransform[] m_PctRt;
    private Image[][] m_Vidas;
    private float[] m_Pop;
    private GameObject m_PanelPausa;

    private void Awake()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 1f / 60f;
        int capaL = LayerMask.NameToLayer("Luchador");
        int capaE = LayerMask.NameToLayer("Escenario");
        int capaP = LayerMask.NameToLayer("Plataforma");
        if (capaL < 0 || capaE < 0 || capaP < 0) Debug.LogError("Faltan las capas. Ejecuta Torneo > Construir todo.");
        MascaraLuchador = 1 << capaL;
        MascaraEscenario = 1 << capaE;
        MascaraSuelo = (1 << capaE) | (1 << capaP);
        Physics2D.IgnoreLayerCollision(capaL, capaL, true);
    }

    private void Start()
    {
        var cat = Catalogo.I;
        int iEsc = Partida.escenario >= 0 && Partida.escenario < cat.escenarios.Length ? Partida.escenario : Random.Range(0, cat.escenarios.Length);
        escenario = Instantiate(cat.escenarios[iEsc].prefab).GetComponent<Escenario>();

        var cam = Camera.main;
        cam.orthographic = true;
        cam.orthographicSize = 6f;
        cam.transform.position = new Vector3(0f, 2f, -10f);
        m_Camara = cam.gameObject.AddComponent<CamaraCombate>();
        m_Camara.combate = this;

        int n = Mathf.Clamp(Partida.cantidad, 2, 4);
        for (int i = 0; i < n; i++)
        {
            var cfg = Partida.jugadores[i];
            int idx = cfg.luchador >= 0 && cfg.luchador < cat.luchadores.Length ? cfg.luchador : Random.Range(0, cat.luchadores.Length);
            var datos = cat.luchadores[idx];
            bool repetido = luchadores.Exists(x => x.datos == datos);
            var go = new GameObject(Partida.Etiqueta(i) + " " + datos.nombre);
            go.transform.position = escenario.inicios[i % escenario.inicios.Length];
            var l = go.AddComponent<Luchador>();
            var control = ControlJugador.Crear(cfg);
            l.Iniciar(datos, control, i, Mathf.Max(1, Partida.vidas), this, repetido);
            l.MirarHacia(0f);
            if (control is ControlBot bot) go.AddComponent<IA>().Iniciar(l, bot, this);
            luchadores.Add(l);
        }

        CrearHUD();
        Sonido.Musica("musica_combate", 0.4f);
        StartCoroutine(CuentaRegresiva());
    }

    private IEnumerator CuentaRegresiva()
    {
        Activo = false;
        yield return new WaitForSeconds(0.5f);
        Sonido.NarrarYa("countdown_3_2_1_fight");
        float t0 = Time.time;
        string[] textos = { "3", "2", "1", "¡PELEA!" };
        float[] momentos = { 0.05f, 1.03f, 2.01f, 2.95f };
        for (int k = 0; k < textos.Length; k++)
        {
            while (Time.time - t0 < momentos[k]) yield return null;
            MostrarCentro(textos[k], k == 3 ? UIFab.Dorado : Color.white, k == 3 ? 130 : 170);
            if (k == 3) Activo = true;
        }
        yield return new WaitForSeconds(0.8f);
        if (!m_Terminado) m_Centro.text = "";
    }

    private void MostrarCentro(string texto, Color color, int tam)
    {
        m_Centro.text = texto;
        m_Centro.color = color;
        m_Centro.fontSize = tam;
    }

    public void Sacudir(float fuerza) { if (m_Camara != null) m_Camara.Sacudir(fuerza); }
    public void GolpeRecibido(Luchador l) { if (m_Pop != null) m_Pop[l.numero] = 1f; }

    // ---------------- KO ----------------

    private void FixedUpdate()
    {
        if (m_Terminado || escenario == null) return;
        for (int i = 0; i < luchadores.Count; i++)
        {
            var l = luchadores[i];
            if (l.Activo && !escenario.zonaMuerte.Contains(l.transform.position)) KO(l);
        }
    }

    private void KO(Luchador l)
    {
        Efectos.KO(m_Camara.DentroDeVista(l.transform.position), l.color);
        Sonido.Efecto("sfx_ko", 1f, 0f);
        m_Camara.Sacudir(3f);
        if (l.ultimoAtacante != null && l.ultimoAtacante != l) l.ultimoAtacante.kos++;
        l.Morir();
        if (l.vidas > 0) StartCoroutine(Reaparecer(l));
        else m_Eliminados.Add(l);
        int vivos = luchadores.FindAll(x => x.vidas > 0).Count;
        if (vivos <= 1) StartCoroutine(Fin());
    }

    private IEnumerator Reaparecer(Luchador l)
    {
        yield return new WaitForSeconds(1.6f);
        if (m_Terminado) yield break;
        l.Reaparecer(escenario.reaparicion + new Vector2((l.numero - 1.5f) * 1.3f, 0f));
    }

    private IEnumerator Fin()
    {
        if (m_Terminado) yield break;
        m_Terminado = true;
        var ganador = luchadores.Find(x => x.vidas > 0);
        if (ganador == null) ganador = m_Eliminados.Count > 0 ? m_Eliminados[m_Eliminados.Count - 1] : luchadores[0];

        Sonido.NarrarYa("game_over");
        MostrarCentro("¡FIN DEL JUEGO!", UIFab.Dorado, 100);
        Time.timeScale = 0.3f;
        yield return new WaitForSecondsRealtime(1.6f);
        Time.timeScale = 1f;
        Activo = false;
        yield return new WaitForSecondsRealtime(0.5f);
        m_Centro.text = "";

        Sonido.DetenerMusica();
        Sonido.Musica("musica_victoria", 0.5f, false);
        Sonido.Narrar(ganador.esBot ? "computer_bot" : "player_" + (ganador.numero + 1));
        Sonido.Narrar("winner");
        MostrarResultados(ganador);
    }

    // ---------------- Pausa ----------------

    private void Update()
    {
        if (m_Terminado || (!Activo && !m_Pausado)) return;
        bool pausa = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        foreach (var g in Gamepad.all) if (g.startButton.wasPressedThisFrame) pausa = true;
        if (pausa) Pausar(!m_Pausado);
    }

    private void Pausar(bool si)
    {
        m_Pausado = si;
        Activo = !si;
        Time.timeScale = si ? 0f : 1f;
        m_PanelPausa.SetActive(si);
        if (si) UIFab.Seleccionar(m_PanelPausa.GetComponentInChildren<Button>().gameObject);
    }

    // ---------------- HUD ----------------

    private void CrearHUD()
    {
        var cat = Catalogo.I;
        m_Canvas = UIFab.Canvas("HUD", 5);
        var t = m_Canvas.transform;
        m_Centro = UIFab.Texto(t, "", 160, new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(1800, 300));

        int n = luchadores.Count;
        m_Porcentajes = new Text[n]; m_Etiquetas = new Text[n]; m_PctRt = new RectTransform[n];
        m_Vidas = new Image[n][]; m_Pop = new float[n];
        float esp = 450f, x0 = -(n - 1) * esp / 2f;
        for (int i = 0; i < n; i++)
        {
            var l = luchadores[i];
            Color c = l.color;
            var panel = UIFab.Rect(t, "Panel " + Partida.Etiqueta(i), new Vector2(0.5f, 0f), new Vector2(x0 + i * esp, 92), new Vector2(410, 150));
            panel.gameObject.AddComponent<Image>().color = new Color(c.r * 0.3f, c.g * 0.3f, c.b * 0.3f, 0.82f);
            UIFab.Imagen(panel, cat.blanco, new Vector2(0.5f, 1f), new Vector2(0, -4), new Vector2(410, 8), c).preserveAspect = false;
            UIFab.Imagen(panel, l.datos.retrato, new Vector2(0f, 0.5f), new Vector2(72, -4), new Vector2(116, 116));
            UIFab.Texto(panel, Partida.Etiqueta(i) + (l.esBot ? " BOT" : ""), 20, new Vector2(0f, 1f), new Vector2(110, -30), new Vector2(200, 30), TextAnchor.MiddleLeft, c);
            UIFab.Texto(panel, l.datos.nombre.ToUpper(), 16, new Vector2(1f, 0f), new Vector2(-130, 24), new Vector2(250, 30), TextAnchor.MiddleRight);
            m_Porcentajes[i] = UIFab.Texto(panel, "0%", 54, new Vector2(1f, 0.5f), new Vector2(-120, 6), new Vector2(230, 70), TextAnchor.MiddleRight);
            m_PctRt[i] = m_Porcentajes[i].rectTransform;
            int nv = Mathf.Min(l.vidas, 8);
            m_Vidas[i] = new Image[nv];
            for (int k = 0; k < nv; k++)
                m_Vidas[i][k] = UIFab.Imagen(panel, cat.punto, new Vector2(1f, 1f), new Vector2(-26 - k * 30, -30), new Vector2(22, 22), c);
            m_Etiquetas[i] = UIFab.Texto(t, Partida.Etiqueta(i), 22, Vector2.zero, Vector2.zero, new Vector2(160, 40), TextAnchor.MiddleCenter, c);
        }
        CrearPausa();
    }

    private static Color ColorPorcentaje(float p)
    {
        if (p < 60f) return Color.Lerp(Color.white, new Color(1f, 0.88f, 0.45f), p / 60f);
        if (p < 120f) return Color.Lerp(new Color(1f, 0.88f, 0.45f), new Color(1f, 0.5f, 0.2f), (p - 60f) / 60f);
        return Color.Lerp(new Color(1f, 0.5f, 0.2f), new Color(0.85f, 0.08f, 0.08f), Mathf.Clamp01((p - 120f) / 80f));
    }

    private void LateUpdate()
    {
        if (m_Porcentajes == null) return;
        var cam = Camera.main;
        float escala = m_Canvas.scaleFactor;
        for (int i = 0; i < luchadores.Count; i++)
        {
            var l = luchadores[i];
            bool eliminado = l.vidas <= 0 && !l.Activo;
            m_Porcentajes[i].text = eliminado ? "--" : Mathf.FloorToInt(l.porcentaje) + "%";
            m_Porcentajes[i].color = eliminado ? Color.gray : ColorPorcentaje(l.porcentaje);
            if (m_Pop[i] > 0f) m_Pop[i] = Mathf.Max(0f, m_Pop[i] - Time.unscaledDeltaTime * 5f);
            m_PctRt[i].localScale = Vector3.one * (1f + m_Pop[i] * 0.45f);
            for (int k = 0; k < m_Vidas[i].Length; k++) m_Vidas[i][k].enabled = k < l.vidas;

            // Etiqueta J1..J4 sobre la cabeza (o en el borde si está fuera de la pantalla)
            var et = m_Etiquetas[i];
            if (!l.Activo) { et.enabled = false; continue; }
            et.enabled = true;
            Vector3 sp = cam.WorldToScreenPoint(l.transform.position + Vector3.up * (l.datos.cuerpo.y + 0.45f));
            string etiqueta = Partida.Etiqueta(i);
            float m = 40f;
            if (sp.x < m) { sp.x = m; etiqueta = "<" + etiqueta; }
            else if (sp.x > Screen.width - m) { sp.x = Screen.width - m; etiqueta += ">"; }
            if (sp.y > Screen.height - m) { sp.y = Screen.height - m; etiqueta = "^" + etiqueta; }
            else if (sp.y < m) { sp.y = m; etiqueta = "v" + etiqueta; }
            et.text = etiqueta;
            et.rectTransform.anchoredPosition = new Vector2(sp.x, sp.y) / escala;
        }
    }

    private void CrearPausa()
    {
        var c = UIFab.Canvas("Pausa", 20);
        m_PanelPausa = c.gameObject;
        UIFab.Fondo(c.transform, new Color(0f, 0f, 0f, 0.65f));
        UIFab.Texto(c.transform, "PAUSA", 90, new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(1200, 140), TextAnchor.MiddleCenter, UIFab.Dorado);
        UIFab.Boton(c.transform, "CONTINUAR", new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(560, 90), () => Pausar(false));
        UIFab.Boton(c.transform, "MENÚ PRINCIPAL", new Vector2(0.5f, 0.5f), new Vector2(0, -100), new Vector2(560, 90), () =>
        {
            Time.timeScale = 1f;
            Sonido.DetenerMusica();
            SceneManager.LoadScene("00 Menu");
        });
        m_PanelPausa.SetActive(false);
    }

    // ---------------- Resultados ----------------

    private void MostrarResultados(Luchador ganador)
    {
        // Se esconde el HUD (paneles de % y etiquetas J1..J4) para que no quede detrás de los botones
        m_Canvas.gameObject.SetActive(false);
        var c = UIFab.Canvas("Resultados", 30);
        var t = c.transform;
        UIFab.Fondo(t, new Color(0.03f, 0.02f, 0.06f, 0.86f));
        UIFab.Texto(t, "¡GANADOR!", 84, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(1600, 130), TextAnchor.MiddleCenter, UIFab.Dorado);

        // Ganador grande a la izquierda
        var fig = UIFab.Imagen(t, ganador.datos.retrato, new Vector2(0.5f, 0.5f), new Vector2(-470, 40), new Vector2(520, 520));
        fig.gameObject.AddComponent<AnimUI>().Poner(ganador.datos.Anim("idle"), 8f);
        UIFab.Texto(t, ganador.datos.nombre.ToUpper(), 46, new Vector2(0.5f, 0.5f), new Vector2(-470, -260), new Vector2(800, 60), TextAnchor.MiddleCenter, Color.white);
        UIFab.Texto(t, (ganador.esBot ? "BOT " : "JUGADOR ") + (ganador.numero + 1), 30, new Vector2(0.5f, 0.5f), new Vector2(-470, -320), new Vector2(800, 50), TextAnchor.MiddleCenter, ganador.color);

        // Clasificación a la derecha
        var orden = new List<Luchador> { ganador };
        foreach (var l in luchadores) if (l != ganador && l.vidas > 0) orden.Add(l);
        for (int i = m_Eliminados.Count - 1; i >= 0; i--) if (!orden.Contains(m_Eliminados[i])) orden.Add(m_Eliminados[i]);
        UIFab.Texto(t, "PUESTO   JUGADOR        KOs  CAÍDAS", 20, new Vector2(0.5f, 0.5f), new Vector2(330, 230), new Vector2(900, 40), TextAnchor.MiddleLeft, new Color(0.8f, 0.8f, 0.9f));
        for (int i = 0; i < orden.Count; i++)
        {
            var l = orden[i];
            float y = 160 - i * 90;
            UIFab.Imagen(t, l.datos.retrato, new Vector2(0.5f, 0.5f), new Vector2(-80, y), new Vector2(70, 70));
            string fila = $"{i + 1}.  {Partida.Etiqueta(l.numero),-3} {l.datos.nombre.ToUpper(),-12} {l.kos,3}  {l.caidas,5}";
            UIFab.Texto(t, fila, 24, new Vector2(0.5f, 0.5f), new Vector2(380, y), new Vector2(820, 60), TextAnchor.MiddleLeft, i == 0 ? UIFab.Dorado : l.color);
        }

        var revancha = UIFab.Boton(t, "REVANCHA", new Vector2(0.5f, 0f), new Vector2(-260, 110), new Vector2(460, 90), () => SceneManager.LoadScene(SceneManager.GetActiveScene().name));
        UIFab.Boton(t, "MENÚ", new Vector2(0.5f, 0f), new Vector2(260, 110), new Vector2(460, 90), () => { Sonido.DetenerMusica(); SceneManager.LoadScene("00 Menu"); });
        UIFab.Seleccionar(revancha.gameObject);
        Debug.Log($"Torneo: ganó {Partida.Etiqueta(ganador.numero)} con {ganador.datos.nombre}");
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menús del juego: título, configurar partida (2 a 4 jugadores, control de cada uno, vidas),
// selección de personaje con un cursor por jugador, selección de escenario, controles y créditos.
public class MenuPrincipal : MonoBehaviour
{
    private enum Pantalla { Titulo, Config, Personajes, Escenario, Controles, Creditos }

    private const int Columnas = 7;
    private Pantalla m_Pantalla;
    private Transform m_Raiz;
    private readonly Dictionary<Pantalla, GameObject> m_Paneles = new Dictionary<Pantalla, GameObject>();
    private Catalogo m_Cat;

    // Configuración
    private Button m_BCantidad, m_BVidas, m_BContinuar;
    private readonly Button[] m_BJug = new Button[4];
    private Text m_AvisoConfig;

    // Personajes
    private readonly ControlJugador[] m_Controles = new ControlJugador[4];
    private readonly int[] m_Cursor = new int[4];
    private RectTransform[] m_Celdas;
    private readonly RectTransform[] m_Marcas = new RectTransform[4];
    private readonly GameObject[] m_Slots = new GameObject[4];
    private readonly AnimUI[] m_SlotAnim = new AnimUI[4];
    private readonly Text[] m_SlotNombre = new Text[4], m_SlotTitulo = new Text[4], m_SlotEstado = new Text[4], m_SlotControl = new Text[4];
    private Text m_AvisoListos;

    // Escenario
    private int m_CursorEsc;
    private RectTransform[] m_CeldasEsc;
    private RectTransform m_MarcaEsc;
    private Text m_NombreEsc, m_HomenajeEsc;

    private void Start()
    {
        Time.timeScale = 1f;
        m_Cat = Catalogo.I;
        var canvas = UIFab.Canvas("Menu");
        m_Raiz = canvas.transform;
        var fondo = UIFab.Fondo(m_Raiz, new Color(0.35f, 0.32f, 0.45f), "FondoEscenario");
        fondo.sprite = m_Cat.escenarios[Random.Range(0, m_Cat.escenarios.Length)].vista;
        UIFab.Fondo(m_Raiz, new Color(0.04f, 0.03f, 0.08f, 0.55f), "Oscurecer");

        CrearTitulo();
        CrearConfig();
        CrearPersonajes();
        CrearEscenario();
        CrearControles();
        CrearCreditos();
        Mostrar(Pantalla.Titulo);
        Sonido.Musica("musica_menu", 0.4f);
    }

    private GameObject Panel(Pantalla p)
    {
        var rt = UIFab.Rect(m_Raiz, "Panel " + p, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080));
        m_Paneles[p] = rt.gameObject;
        return rt.gameObject;
    }

    private void Mostrar(Pantalla p)
    {
        m_Pantalla = p;
        foreach (var kv in m_Paneles) kv.Value.SetActive(kv.Key == p);
        switch (p)
        {
            case Pantalla.Titulo: UIFab.Seleccionar(m_Paneles[p].GetComponentInChildren<Button>().gameObject); break;
            case Pantalla.Config: RefrescarConfig(); UIFab.Seleccionar(m_BCantidad.gameObject); break;
            case Pantalla.Personajes: EntrarPersonajes(); break;
            case Pantalla.Escenario: EntrarEscenario(); break;
            default: UIFab.Seleccionar(m_Paneles[p].GetComponentInChildren<Button>().gameObject); break;
        }
    }

    // ---------------- Título ----------------

    private void CrearTitulo()
    {
        var t = Panel(Pantalla.Titulo).transform;
        UIFab.Texto(t, "TORNEO", 70, new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(1600, 100));
        UIFab.Texto(t, "MULTIVERSO", 120, new Vector2(0.5f, 1f), new Vector2(0, -280), new Vector2(1800, 160), TextAnchor.MiddleCenter, UIFab.Dorado);
        UIFab.Texto(t, "Guerreros de cuatro mundos. Un solo campeón.", 22, new Vector2(0.5f, 1f), new Vector2(0, -385), new Vector2(1600, 40), TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.95f));

        // Cuatro luchadores al azar decorando el título
        var lista = new List<DatosLuchador>(m_Cat.luchadores);
        for (int i = 0; i < 4 && lista.Count > 0; i++)
        {
            int k = Random.Range(0, lista.Count);
            var d = lista[k];
            lista.RemoveAt(k);
            float x = i < 2 ? -720 + i * 230 : 490 + (i - 2) * 230;
            var img = UIFab.Imagen(t, d.retrato, new Vector2(0.5f, 0.5f), new Vector2(x, -120), new Vector2(300, 300));
            img.gameObject.AddComponent<AnimUI>().Poner(d.Anim("idle"), 7f);
            if (i >= 2) img.rectTransform.localScale = new Vector3(-1, 1, 1);
        }

        UIFab.Boton(t, "JUGAR", new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(480, 86), () => Mostrar(Pantalla.Config), 32);
        UIFab.Boton(t, "CONTROLES", new Vector2(0.5f, 0.5f), new Vector2(0, -125), new Vector2(480, 86), () => Mostrar(Pantalla.Controles));
        UIFab.Boton(t, "CRÉDITOS", new Vector2(0.5f, 0.5f), new Vector2(0, -230), new Vector2(480, 86), () => Mostrar(Pantalla.Creditos));
        UIFab.Boton(t, "SALIR", new Vector2(0.5f, 0.5f), new Vector2(0, -335), new Vector2(480, 86), Application.Quit);
        UIFab.Texto(t, "Edwin Flete · Wascar Pujols · Angel Baez  -  UTESA 2026", 16, new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(1800, 30), TextAnchor.MiddleCenter, new Color(0.8f, 0.8f, 0.85f));
    }

    // ---------------- Configurar partida ----------------

    private void CrearConfig()
    {
        var t = Panel(Pantalla.Config).transform;
        UIFab.Texto(t, "CONFIGURAR PARTIDA", 56, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(1600, 90), TextAnchor.MiddleCenter, UIFab.Dorado);
        m_BCantidad = UIFab.Boton(t, "", new Vector2(0.5f, 0.5f), new Vector2(0, 280), new Vector2(760, 80), () =>
        {
            Partida.cantidad = Partida.cantidad >= 4 ? 2 : Partida.cantidad + 1;
            RefrescarConfig();
        });
        for (int i = 0; i < 4; i++)
        {
            int j = i;
            m_BJug[i] = UIFab.Boton(t, "", new Vector2(0.5f, 0.5f), new Vector2(0, 170 - i * 95), new Vector2(760, 80), () => CambiarControl(j));
            m_BJug[i].GetComponentInChildren<Text>().color = Partida.Colores[i];
        }
        m_BVidas = UIFab.Boton(t, "", new Vector2(0.5f, 0.5f), new Vector2(0, -230), new Vector2(760, 80), () =>
        {
            Partida.vidas = Partida.vidas >= 5 ? 1 : Partida.vidas + 1;
            RefrescarConfig();
        });
        m_AvisoConfig = UIFab.Texto(t, "", 20, new Vector2(0.5f, 0.5f), new Vector2(0, -315), new Vector2(1500, 40), TextAnchor.MiddleCenter, new Color(1f, 0.5f, 0.5f));
        m_BContinuar = UIFab.Boton(t, "CONTINUAR", new Vector2(0.5f, 0.5f), new Vector2(200, -410), new Vector2(380, 80), () => Mostrar(Pantalla.Personajes));
        UIFab.Boton(t, "VOLVER", new Vector2(0.5f, 0.5f), new Vector2(-200, -410), new Vector2(380, 80), () => Mostrar(Pantalla.Titulo));
        UIFab.Texto(t, "Presiona cada botón para cambiar la opción", 16, new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(1600, 30), TextAnchor.MiddleCenter, new Color(0.75f, 0.75f, 0.85f));
    }

    // Opciones de control: teclado 1, teclado 2, cada mando conectado y bot
    private void CambiarControl(int i)
    {
        var opciones = new List<ConfigJugador>
        {
            new ConfigJugador { control = TipoControl.Teclado1 },
            new ConfigJugador { control = TipoControl.Teclado2 },
        };
        for (int m = 0; m < Gamepad.all.Count; m++) opciones.Add(new ConfigJugador { control = TipoControl.Mando, mando = m });
        opciones.Add(new ConfigJugador { control = TipoControl.Bot });
        var c = Partida.jugadores[i];
        int actual = opciones.FindIndex(o => o.control == c.control && (o.control != TipoControl.Mando || o.mando == c.mando));
        var sig = opciones[(actual + 1) % opciones.Count];
        c.control = sig.control;
        c.mando = sig.mando;
        RefrescarConfig();
    }

    private void RefrescarConfig()
    {
        UIFab.CambiarTexto(m_BCantidad, "JUGADORES: " + Partida.cantidad);
        UIFab.CambiarTexto(m_BVidas, "VIDAS: " + Partida.vidas);
        bool repetido = false;
        for (int i = 0; i < 4; i++)
        {
            bool visible = i < Partida.cantidad;
            m_BJug[i].gameObject.SetActive(visible);
            UIFab.CambiarTexto(m_BJug[i], Partida.Etiqueta(i) + ":  " + Partida.NombreControl(Partida.jugadores[i]));
            if (!visible || Partida.jugadores[i].control == TipoControl.Bot) continue;
            for (int k = 0; k < i; k++)
            {
                var a = Partida.jugadores[i]; var b = Partida.jugadores[k];
                if (a.control == b.control && (a.control != TipoControl.Mando || a.mando == b.mando)) repetido = true;
            }
        }
        m_BContinuar.interactable = !repetido;
        m_AvisoConfig.color = repetido ? new Color(1f, 0.5f, 0.5f) : new Color(0.7f, 0.9f, 0.7f);
        m_AvisoConfig.text = repetido ? "Dos jugadores tienen el mismo control" : "Mandos conectados: " + Gamepad.all.Count;
    }

    // ---------------- Selección de personaje ----------------

    private void CrearPersonajes()
    {
        var t = Panel(Pantalla.Personajes).transform;
        UIFab.Texto(t, "ELIGE A TU LUCHADOR", 52, new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(1600, 80), TextAnchor.MiddleCenter, UIFab.Dorado);
        int total = m_Cat.luchadores.Length + 1;   // + aleatorio
        m_Celdas = new RectTransform[total];
        for (int i = 0; i < total; i++)
        {
            int fila = i / Columnas, col = i % Columnas;
            int enFila = Mathf.Min(Columnas, total - fila * Columnas);
            float x = (col - (enFila - 1) / 2f) * 175f;
            float y = 300 - fila * 185;
            var celda = UIFab.Rect(t, "Celda " + i, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(160, 170));
            celda.gameObject.AddComponent<Image>().color = new Color(0.1f, 0.08f, 0.16f, 0.9f);
            int indice = i;
            var b = celda.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => ElegirConRaton(indice));
            if (i < m_Cat.luchadores.Length)
            {
                var d = m_Cat.luchadores[i];
                UIFab.Imagen(celda, d.retrato, new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(124, 124));
                UIFab.Texto(celda, d.nombre.ToUpper(), 12, new Vector2(0.5f, 0f), new Vector2(0, 16), new Vector2(160, 24));
            }
            else
            {
                UIFab.Texto(celda, "?", 90, new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(150, 120), TextAnchor.MiddleCenter, UIFab.Dorado);
                UIFab.Texto(celda, "ALEATORIO", 12, new Vector2(0.5f, 0f), new Vector2(0, 16), new Vector2(160, 24));
            }
            m_Celdas[i] = celda;
        }

        // Marcas de cada jugador (J1 arriba a la izquierda, J2 arriba a la derecha, etc.)
        for (int j = 0; j < 4; j++)
        {
            var marca = UIFab.Rect(t, "Marca J" + (j + 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 32));
            marca.gameObject.AddComponent<Image>().color = Partida.Colores[j];
            UIFab.Texto(marca, Partida.Etiqueta(j), 16, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 32), TextAnchor.MiddleCenter, Color.black, false);
            m_Marcas[j] = marca;
        }

        // Cajas de cada jugador abajo
        for (int j = 0; j < 4; j++)
        {
            var slot = UIFab.Rect(t, "Slot J" + (j + 1), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(430, 330));
            Color c = Partida.Colores[j];
            slot.gameObject.AddComponent<Image>().color = new Color(c.r * 0.28f, c.g * 0.28f, c.b * 0.28f, 0.92f);
            UIFab.Imagen(slot, m_Cat.blanco, new Vector2(0.5f, 1f), new Vector2(0, -4), new Vector2(430, 8), c).preserveAspect = false;
            var fig = UIFab.Imagen(slot, null, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(230, 230));
            fig.preserveAspect = true;
            m_SlotAnim[j] = fig.gameObject.AddComponent<AnimUI>();
            m_SlotControl[j] = UIFab.Texto(slot, "", 14, new Vector2(0.5f, 1f), new Vector2(0, -26), new Vector2(420, 24), TextAnchor.MiddleCenter, c);
            m_SlotNombre[j] = UIFab.Texto(slot, "", 26, new Vector2(0.5f, 0f), new Vector2(0, 78), new Vector2(420, 34));
            m_SlotTitulo[j] = UIFab.Texto(slot, "", 12, new Vector2(0.5f, 0f), new Vector2(0, 48), new Vector2(420, 24), TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.9f));
            m_SlotEstado[j] = UIFab.Texto(slot, "", 18, new Vector2(0.5f, 0f), new Vector2(0, 18), new Vector2(420, 26), TextAnchor.MiddleCenter, UIFab.Dorado);
            m_Slots[j] = slot.gameObject;
        }
        m_AvisoListos = UIFab.Texto(t, "", 22, new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(1600, 36), TextAnchor.MiddleCenter, Color.white);
    }

    private void EntrarPersonajes()
    {
        UIFab.Seleccionar(null);
        int n = Partida.cantidad;
        float esp = 450f, x0 = -(n - 1) * esp / 2f;
        for (int j = 0; j < 4; j++)
        {
            bool visible = j < n;
            m_Slots[j].SetActive(visible);
            m_Marcas[j].gameObject.SetActive(false);
            if (!visible) continue;
            ((RectTransform)m_Slots[j].transform).anchoredPosition = new Vector2(x0 + j * esp, 185);
            var cfg = Partida.jugadores[j];
            m_SlotControl[j].text = Partida.Etiqueta(j) + " · " + Partida.NombreControl(cfg);
            if (cfg.control == TipoControl.Bot)
            {
                m_Controles[j] = null;
                cfg.luchador = Random.Range(0, m_Cat.luchadores.Length);
                cfg.listo = true;
            }
            else
            {
                m_Controles[j] = ControlJugador.Crear(cfg);
                cfg.listo = false;
                if (cfg.luchador >= 0) m_Cursor[j] = cfg.luchador;
                m_Marcas[j].gameObject.SetActive(true);
            }
            ActualizarSlot(j);
        }
        Sonido.NarrarYa("choose_your_fighter");
    }

    private int PrimerHumano()
    {
        for (int j = 0; j < Partida.cantidad; j++) if (Partida.jugadores[j].control != TipoControl.Bot) return j;
        return -1;
    }

    private void ElegirConRaton(int indice)
    {
        int j = PrimerHumano();
        if (j < 0 || Partida.jugadores[j].listo) return;
        m_Cursor[j] = indice;
        Confirmar(j);
    }

    private void Confirmar(int j)
    {
        var cfg = Partida.jugadores[j];
        cfg.luchador = m_Cursor[j] >= m_Cat.luchadores.Length ? Random.Range(0, m_Cat.luchadores.Length) : m_Cursor[j];
        cfg.listo = true;
        Sonido.Efecto("sfx_confirmar", 0.7f, 0f);
        Sonido.NarrarYa("player_" + (j + 1));
        ActualizarSlot(j);
    }

    private void ActualizarSlot(int j)
    {
        var cfg = Partida.jugadores[j];
        int idx = cfg.listo ? cfg.luchador : m_Cursor[j];
        if (idx >= 0 && idx < m_Cat.luchadores.Length)
        {
            var d = m_Cat.luchadores[idx];
            m_SlotAnim[j].Poner(d.Anim("idle"), 8f);
            m_SlotAnim[j].GetComponent<Image>().color = Color.white;
            m_SlotNombre[j].text = UIFab.Pixel(d.nombre.ToUpper());
            m_SlotTitulo[j].text = d.titulo;
        }
        else
        {
            m_SlotAnim[j].Poner(null);
            m_SlotAnim[j].GetComponent<Image>().color = new Color(0, 0, 0, 0);
            m_SlotNombre[j].text = "?";
            m_SlotTitulo[j].text = "Luchador aleatorio";
        }
        m_SlotEstado[j].text = cfg.control == TipoControl.Bot ? "BOT" : cfg.listo ? "¡LISTO!" : "ELIGIENDO...";
    }

    private void UpdatePersonajes()
    {
        int n = Partida.cantidad;
        int total = m_Celdas.Length;
        bool todosListos = true;
        for (int j = 0; j < n; j++) if (!Partida.jugadores[j].listo) todosListos = false;
        int humanos = 0;

        for (int j = 0; j < n; j++)
        {
            var c = m_Controles[j];
            if (c == null) continue;
            humanos++;
            c.Leer();
            var cfg = Partida.jugadores[j];
            if (!cfg.listo)
            {
                int antes = m_Cursor[j];
                int fila = m_Cursor[j] / Columnas, col = m_Cursor[j] % Columnas;
                if (c.izqBajado) m_Cursor[j] = (m_Cursor[j] - 1 + total) % total;
                if (c.derBajado) m_Cursor[j] = (m_Cursor[j] + 1) % total;
                if (c.arribaBajado || c.abajoBajado)
                {
                    int filas = Mathf.CeilToInt(total / (float)Columnas);
                    fila = (fila + (c.abajoBajado ? 1 : filas - 1)) % filas;
                    m_Cursor[j] = Mathf.Min(fila * Columnas + col, total - 1);
                }
                if (m_Cursor[j] != antes) { Sonido.Efecto("sfx_cursor", 0.5f, 0f); ActualizarSlot(j); }
                if (c.confirmar) Confirmar(j);
                else if (c.cancelar && j == PrimerHumano()) { Sonido.Efecto("sfx_cancelar", 0.6f, 0f); Mostrar(Pantalla.Config); return; }
            }
            else
            {
                if (c.cancelar) { cfg.listo = false; Sonido.Efecto("sfx_cancelar", 0.6f, 0f); ActualizarSlot(j); }
                else if (c.confirmar && todosListos) { Mostrar(Pantalla.Escenario); return; }
            }
        }

        // Sin jugadores humanos: Enter o un botón de cualquier mando empieza
        if (humanos == 0 && (Keyboard.current?.enterKey.wasPressedThisFrame == true || (Gamepad.current?.buttonSouth.wasPressedThisFrame ?? false)))
        { Mostrar(Pantalla.Escenario); return; }

        // Mover las marcas a su celda
        for (int j = 0; j < n; j++)
        {
            if (m_Controles[j] == null) continue;
            var celda = m_Celdas[Partida.jugadores[j].listo ? Mathf.Min(Partida.jugadores[j].luchador, total - 1) : m_Cursor[j]];
            Vector2 esquina = new Vector2(j % 2 == 0 ? -46 : 46, j < 2 ? 70 : -40);
            m_Marcas[j].anchoredPosition = celda.anchoredPosition + esquina;
            m_Marcas[j].localScale = Vector3.one * (Partida.jugadores[j].listo ? 1f : 1f + Mathf.PingPong(Time.unscaledTime * 2f, 0.15f));
        }

        bool listos = true;
        for (int j = 0; j < n; j++) if (!Partida.jugadores[j].listo) listos = false;
        m_AvisoListos.text = listos ? (humanos == 0 ? "PRESIONA ENTER PARA CONTINUAR" : "¡TODOS LISTOS! PRESIONA ATAQUE PARA CONTINUAR") : "";
        m_AvisoListos.color = Color.Lerp(Color.white, UIFab.Dorado, Mathf.PingPong(Time.unscaledTime * 2f, 1f));
    }

    // ---------------- Selección de escenario ----------------

    private void CrearEscenario()
    {
        var t = Panel(Pantalla.Escenario).transform;
        UIFab.Texto(t, "ELIGE EL ESCENARIO", 52, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(1600, 80), TextAnchor.MiddleCenter, UIFab.Dorado);
        int total = m_Cat.escenarios.Length + 1;
        m_CeldasEsc = new RectTransform[total];
        for (int i = 0; i < total; i++)
        {
            float x = (i - (total - 1) / 2f) * 340f;
            var celda = UIFab.Rect(t, "Escenario " + i, new Vector2(0.5f, 0.5f), new Vector2(x, 120), new Vector2(320, 200));
            var img = celda.gameObject.AddComponent<Image>();
            img.color = new Color(0.1f, 0.08f, 0.16f, 0.95f);
            int indice = i;
            var b = celda.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { m_CursorEsc = indice; ElegirEscenario(); });
            if (i < m_Cat.escenarios.Length)
            {
                var vista = UIFab.Imagen(celda, m_Cat.escenarios[i].vista, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(304, 171));
                vista.preserveAspect = true;
            }
            else UIFab.Texto(celda, "?", 100, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 180), TextAnchor.MiddleCenter, UIFab.Dorado);
            m_CeldasEsc[i] = celda;
        }
        m_MarcaEsc = UIFab.Rect(t, "Marca escenario", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(340, 220));
        var imgMarca = m_MarcaEsc.gameObject.AddComponent<Image>();
        imgMarca.color = new Color(1f, 0.82f, 0.3f, 0.45f);
        imgMarca.raycastTarget = false;
        m_MarcaEsc.SetAsFirstSibling();
        m_NombreEsc = UIFab.Texto(t, "", 46, new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(1600, 70));
        m_HomenajeEsc = UIFab.Texto(t, "", 20, new Vector2(0.5f, 0.5f), new Vector2(0, -160), new Vector2(1600, 40), TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.95f));
        UIFab.Texto(t, "Ataque / Enter: elegir     Especial / Esc: volver", 18, new Vector2(0.5f, 0f), new Vector2(0, 60), new Vector2(1600, 30), TextAnchor.MiddleCenter, new Color(0.75f, 0.75f, 0.85f));
    }

    private void EntrarEscenario()
    {
        UIFab.Seleccionar(null);
        if (m_CursorEsc >= m_CeldasEsc.Length) m_CursorEsc = 0;
        ActualizarEscenario();
        Sonido.NarrarYa("select_the_arena");
    }

    private void ActualizarEscenario()
    {
        m_MarcaEsc.anchoredPosition = m_CeldasEsc[m_CursorEsc].anchoredPosition;
        if (m_CursorEsc < m_Cat.escenarios.Length)
        {
            m_NombreEsc.text = UIFab.Pixel(m_Cat.escenarios[m_CursorEsc].nombre.ToUpper());
            m_HomenajeEsc.text = m_Cat.escenarios[m_CursorEsc].homenaje;
        }
        else { m_NombreEsc.text = "ALEATORIO"; m_HomenajeEsc.text = "Que decida el multiverso"; }
    }

    private void UpdateEscenario()
    {
        // Cualquier jugador humano puede mover el cursor
        for (int j = 0; j < Partida.cantidad; j++)
        {
            var c = m_Controles[j];
            if (c == null) continue;
            c.Leer();
            int total = m_CeldasEsc.Length;
            if (c.izqBajado) { m_CursorEsc = (m_CursorEsc - 1 + total) % total; Sonido.Efecto("sfx_cursor", 0.5f, 0f); ActualizarEscenario(); }
            if (c.derBajado) { m_CursorEsc = (m_CursorEsc + 1) % total; Sonido.Efecto("sfx_cursor", 0.5f, 0f); ActualizarEscenario(); }
            if (c.confirmar) { ElegirEscenario(); return; }
            if (c.cancelar) { Sonido.Efecto("sfx_cancelar", 0.6f, 0f); Mostrar(Pantalla.Personajes); return; }
        }
        if (PrimerHumano() < 0 && Keyboard.current != null)
        {
            var k = Keyboard.current;
            int total = m_CeldasEsc.Length;
            if (k.leftArrowKey.wasPressedThisFrame) { m_CursorEsc = (m_CursorEsc - 1 + total) % total; ActualizarEscenario(); }
            if (k.rightArrowKey.wasPressedThisFrame) { m_CursorEsc = (m_CursorEsc + 1) % total; ActualizarEscenario(); }
            if (k.enterKey.wasPressedThisFrame) ElegirEscenario();
        }
    }

    private void ElegirEscenario()
    {
        Partida.escenario = m_CursorEsc < m_Cat.escenarios.Length ? m_CursorEsc : Random.Range(0, m_Cat.escenarios.Length);
        Sonido.Efecto("sfx_confirmar", 0.7f, 0f);
        Sonido.DetenerMusica();
        SceneManager.LoadScene("01 Combate");
    }

    // ---------------- Controles y créditos ----------------

    private void CrearControles()
    {
        var t = Panel(Pantalla.Controles).transform;
        UIFab.Fondo(t, new Color(0.05f, 0.04f, 0.09f, 0.85f));
        UIFab.Texto(t, "CONTROLES", 56, new Vector2(0.5f, 1f), new Vector2(0, -90), new Vector2(1600, 80), TextAnchor.MiddleCenter, UIFab.Dorado);
        string col1 =
            "TECLADO 1\n\n" +
            "Mover:      A  D\n" +
            "Saltar:     W (dos veces = doble salto)\n" +
            "Bajar:      S\n" +
            "Ataque:     F\n" +
            "Especial:   G\n" +
            "Escudo:     H\n" +
            "Pausa:      Esc\n\n" +
            "TECLADO 2\n\n" +
            "Mover:      Flechas\n" +
            "Ataque:     K  o  Num 1\n" +
            "Especial:   L  o  Num 2\n" +
            "Escudo:     Ñ  o  Num 3";
        string col2 =
            "MANDO (PS / XBOX)\n\n" +
            "Mover:      Stick o cruceta\n" +
            "Saltar:     Cruz / A\n" +
            "Ataque:     Cuadrado / X\n" +
            "Especial:   Triángulo o Círculo\n" +
            "Escudo:     L1 R1 L2 R2\n" +
            "Smash:      Stick derecho\n\n" +
            "TÉCNICAS\n\n" +
            "Mantén ataque: SMASH cargado\n" +
            "Especial solo: onda de energía\n" +
            "Lado + especial: especial propio\n" +
            "Arriba + especial: recuperación\n" +
            "Abajo + especial: contraataque\n" +
            "Corriendo + ataque: ataque en carrera\n" +
            "Escudo + lado: rodar\n" +
            "Abajo en plataforma: bajarla\n" +
            "Abajo en el aire: caída rápida";
        UIFab.Texto(t, col1, 20, new Vector2(0.5f, 0.5f), new Vector2(-430, 20), new Vector2(820, 700), TextAnchor.UpperLeft);
        UIFab.Texto(t, col2, 20, new Vector2(0.5f, 0.5f), new Vector2(430, 20), new Vector2(820, 700), TextAnchor.UpperLeft);
        UIFab.Texto(t, "Más daño = sales volando más lejos. Pierdes una vida al salir de la pantalla.", 18, new Vector2(0.5f, 0f), new Vector2(0, 170), new Vector2(1700, 30), TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.95f));
        UIFab.Boton(t, "VOLVER", new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(400, 80), () => Mostrar(Pantalla.Titulo));
    }

    private void CrearCreditos()
    {
        var t = Panel(Pantalla.Creditos).transform;
        UIFab.Fondo(t, new Color(0.05f, 0.04f, 0.09f, 0.85f));
        UIFab.Texto(t, "CRÉDITOS", 56, new Vector2(0.5f, 1f), new Vector2(0, -90), new Vector2(1600, 80), TextAnchor.MiddleCenter, UIFab.Dorado);
        string texto =
            "EQUIPO\n" +
            "Edwin Jesús Flete Cruz (1-22-1805)\n" +
            "Wascar Pujols (1-22-0075)\n" +
            "Angel Baez (1-22-0074)\n\n" +
            "UTESA - Programación de Video Juegos (INF-910-001)\n" +
            "Profesor: Iván Mendoza\n\n" +
            "ARTE\n" +
            "Personajes y fondos: CraftPix.net (paquetes gratuitos)\n" +
            "Tiles y efectos de energía: pixel art propio\n\n" +
            "SONIDO\n" +
            "Narrador: Mr. Happy, de VoiceBosch (CC-BY-SA 4.0)\n" +
            "Música y efectos: hechos por código para este juego\n" +
            "Fuente: Press Start 2P, de CodeMan38 (OFL)";
        UIFab.Texto(t, texto, 20, new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(1600, 720), TextAnchor.UpperCenter);
        UIFab.Boton(t, "VOLVER", new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(400, 80), () => Mostrar(Pantalla.Titulo));
    }

    private void Update()
    {
        if (m_Pantalla == Pantalla.Personajes) UpdatePersonajes();
        else if (m_Pantalla == Pantalla.Escenario) UpdateEscenario();
    }
}

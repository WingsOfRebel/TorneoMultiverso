using System.Collections.Generic;
using UnityEngine;

// Un luchador en la pelea: movimiento, saltos, ataques, smash cargado, ataque en carrera, onda de energía,
// especial propio, recuperación, contraataque, escudo, rodar, recibir golpes (% de daño y empuje) y reaparecer.
public class Luchador : MonoBehaviour
{
    public enum Estado { Normal, Preparando, Cargando, Atacando, Escudo, Rodando, Aturdido, Indefenso, EscudoRoto, Fuera, Reapareciendo, Contra }

    public DatosLuchador datos;
    public ControlJugador control;
    public int numero;
    public Color color;
    public bool esBot;
    public float porcentaje;
    public int vidas;
    public int kos, caidas;
    public Luchador ultimoAtacante;
    public Estado estado = Estado.Normal;
    public bool recuperacionUsada;
    public int saltosAire = 1;

    public bool EnSuelo { get; private set; }
    public bool MirandoDerecha { get; private set; } = true;
    public Vector2 Velocidad => m_Vel + m_Empuje;
    public bool Invencible => m_Invencible > 0f;
    public bool Atacando => estado == Estado.Atacando || estado == Estado.Cargando || estado == Estado.Preparando;
    public bool Activo => estado != Estado.Fuera;
    public float Escudo01 => m_EscudoVida / EscudoMax;
    // Ventana del contraataque en la que un golpe recibido se devuelve
    public bool ContraActivo => estado == Estado.Contra && m_Tiempo >= ContraDesde && m_Tiempo <= ContraHasta;

    private const float EscudoMax = 50f;
    private const float ContraDesde = 0.05f, ContraHasta = 0.42f, ContraFin = 0.75f;
    private Rigidbody2D m_Rb;
    private BoxCollider2D m_Col;
    private SpriteRenderer m_Sr, m_Escudo, m_PlataformaReaparicion;
    private AnimadorSprite m_Anim;
    private Combate m_Combate;
    private Color m_Tinte = Color.white;

    private Vector2 m_Vel, m_Empuje;
    private float m_Congelado, m_Aturdido, m_Invencible, m_EscudoVida = EscudoMax;
    private float m_Tiempo, m_Carga, m_Espera, m_RelojAbajo, m_RelojPlataforma, m_RelojRodar, m_RelojHumo, m_ProximoDisparo;
    private float m_TiempoCorriendo, m_RelojPolvo, m_EsperaRodar, m_RelojFantasma;
    private Ataque m_Ataque;
    private float m_Mult = 1f;
    private bool m_EsEspecial, m_EsRecuperacion, m_EsCarrera, m_EsContra, m_EsOnda, m_OndaLanzada, m_CaidaRapida, m_SaltoCortado, m_EmbestidaAire;
    private Proyectil m_OndaActiva;   // solo una onda en pantalla por luchador
    private int m_Disparos, m_DirRodar;
    private Vector2 m_DirPreparada;
    private Collider2D m_PlataformaBajo, m_PlataformaIgnorada;
    private readonly HashSet<Luchador> m_Golpeados = new HashSet<Luchador>();
    private readonly ContactPoint2D[] m_Contactos = new ContactPoint2D[8];
    private ContactFilter2D m_Filtro;

    // Entradas guardadas entre Update y FixedUpdate
    private bool b_Salto, b_Ataque, b_Soltado, b_Especial, b_Izq, b_Der;
    private Vector2 b_Smash;

    public void Iniciar(DatosLuchador d, ControlJugador c, int n, int vidasIniciales, Combate cb, bool conTinte)
    {
        datos = d; control = c; numero = n; vidas = vidasIniciales; m_Combate = cb;
        color = Partida.Colores[n];
        esBot = c is ControlBot;
        if (conTinte) m_Tinte = Color.Lerp(Color.white, color, 0.45f);
        gameObject.layer = LayerMask.NameToLayer("Luchador");

        m_Rb = gameObject.AddComponent<Rigidbody2D>();
        m_Rb.gravityScale = 0;
        m_Rb.freezeRotation = true;
        m_Rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        m_Rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        m_Col = gameObject.AddComponent<BoxCollider2D>();
        m_Col.size = d.cuerpo;
        m_Col.offset = new Vector2(0, d.cuerpo.y / 2f);
        m_Col.sharedMaterial = new PhysicsMaterial2D("SinFriccion") { friction = 0f, bounciness = 0f };
        m_Filtro = new ContactFilter2D { useLayerMask = true, layerMask = Combate.MascaraSuelo, useTriggers = false };

        var visual = new GameObject("Sprite");
        visual.transform.SetParent(transform, false);
        m_Sr = visual.AddComponent<SpriteRenderer>();
        m_Sr.sortingOrder = 10 + n;
        m_Anim = visual.AddComponent<AnimadorSprite>();
        m_Anim.sr = m_Sr;
        m_Anim.Cargar(d);
        m_Anim.Reproducir("idle", 8, true);

        var esc = new GameObject("Escudo");
        esc.transform.SetParent(transform, false);
        esc.transform.localPosition = new Vector3(0, d.cuerpo.y * 0.5f, 0);
        m_Escudo = esc.AddComponent<SpriteRenderer>();
        m_Escudo.sprite = Catalogo.I.escudo;
        m_Escudo.color = new Color(color.r, color.g, color.b, 0.75f);
        m_Escudo.sortingOrder = 16;
        m_Escudo.enabled = false;

        var pl = new GameObject("PlataformaReaparicion");
        pl.transform.SetParent(transform, false);
        pl.transform.localPosition = new Vector3(0, -0.06f, 0);
        pl.transform.localScale = new Vector3(1.6f / 0.125f, 0.12f / 0.125f, 1);   // el sprite blanco mide 4 px a 32 px/u
        m_PlataformaReaparicion = pl.AddComponent<SpriteRenderer>();
        m_PlataformaReaparicion.sprite = Catalogo.I.blanco;
        m_PlataformaReaparicion.color = color;
        m_PlataformaReaparicion.sortingOrder = 9;
        m_PlataformaReaparicion.enabled = false;
    }

    public void MirarHacia(float x) { MirandoDerecha = x > transform.position.x; }

    // ---------------- Entrada ----------------

    private void Update()
    {
        if (control != null && estado != Estado.Fuera && m_Combate.Activo)
        {
            control.Leer();
            if (control.saltoBajado) b_Salto = true;
            if (control.ataqueBajado) b_Ataque = true;
            if (control.ataqueSoltado) b_Soltado = true;
            if (control.especialBajado) b_Especial = true;
            if (control.izqBajado) b_Izq = true;
            if (control.derBajado) b_Der = true;
            if (control.smash != Vector2.zero) b_Smash = control.smash;
        }
        ActualizarVisual();
    }

    private Vector2 Mover => control != null && m_Combate.Activo ? control.mover : Vector2.zero;
    private bool Mantiene(bool v) => control != null && m_Combate.Activo && v;

    // ---------------- Física y estados ----------------

    private void FixedUpdate()
    {
        if (estado == Estado.Fuera) return;
        float dt = Time.fixedDeltaTime;

        // Pausa al golpear (hitlag): todo se congela un instante
        if (m_Congelado > 0f)
        {
            m_Congelado -= dt;
            m_Rb.linearVelocity = Vector2.zero;
            m_Anim.pausado = true;
            return;
        }
        m_Anim.pausado = false;

        ComprobarSuelo();
        if (m_Invencible > 0f) m_Invencible -= dt;
        if (m_EsperaRodar > 0f) m_EsperaRodar -= dt;
        if (m_RelojPlataforma > 0f)
        {
            m_RelojPlataforma -= dt;
            if (m_RelojPlataforma <= 0f && m_PlataformaIgnorada != null)
            {
                Physics2D.IgnoreCollision(m_Col, m_PlataformaIgnorada, false);
                m_PlataformaIgnorada = null;
            }
        }
        if (estado != Estado.Escudo) m_EscudoVida = Mathf.Min(EscudoMax, m_EscudoVida + 10f * dt);

        Vector2 mover = Mover;
        switch (estado)
        {
            case Estado.Normal: EstadoNormal(mover, dt); break;
            case Estado.Preparando: EstadoPreparando(mover, dt); break;
            case Estado.Cargando: EstadoCargando(dt); break;
            case Estado.Atacando: EstadoAtacando(mover, dt); break;
            case Estado.Escudo: EstadoEscudo(mover, dt); break;
            case Estado.Rodando: EstadoRodando(dt); break;
            case Estado.Contra: EstadoContra(dt); break;
            case Estado.Aturdido:
                m_Aturdido -= dt;
                if (EnSuelo) m_Vel.x = Mathf.MoveTowards(m_Vel.x, 0, 20f * dt);
                if (m_Aturdido <= 0f) estado = Estado.Normal;
                break;
            case Estado.EscudoRoto:
                m_Aturdido -= dt;
                m_Vel.x = Mathf.MoveTowards(m_Vel.x, 0, 20f * dt);
                if (m_Aturdido <= 0f) estado = Estado.Normal;
                break;
            case Estado.Indefenso:
                m_Vel.x = Mathf.MoveTowards(m_Vel.x, mover.x * datos.velocidadAire * 0.7f, 15f * dt);
                break;
            case Estado.Reapareciendo:
                m_Vel = Vector2.zero;
                m_Espera -= dt;
                if (m_Espera <= 0f || mover.sqrMagnitude > 0.25f || b_Salto || b_Ataque || b_Especial)
                {
                    estado = Estado.Normal;
                    m_PlataformaReaparicion.enabled = false;
                }
                break;
        }

        // Gravedad
        if (estado != Estado.Reapareciendo)
        {
            float caida = m_CaidaRapida ? datos.caidaMax * 1.6f : datos.caidaMax;
            if (!EnSuelo || m_Vel.y > 0f) m_Vel.y = Mathf.Max(m_Vel.y - datos.gravedad * dt, -caida);
            else m_Vel.y = -1f;   // pegado al suelo
        }

        // El empuje de los golpes se va frenando
        m_Empuje = Vector2.MoveTowards(m_Empuje, Vector2.zero, 22f * dt);
        if (EnSuelo && m_Empuje.y < 0f) m_Empuje.y = 0f;
        m_Rb.linearVelocity = m_Vel + m_Empuje;

        // Estela de humo cuando sale volando fuerte
        if (m_Empuje.magnitude > 14f)
        {
            m_RelojHumo -= dt;
            if (m_RelojHumo <= 0f) { Efectos.Humo(transform.position + Vector3.up * datos.cuerpo.y * 0.5f); m_RelojHumo = 0.05f; }
        }

        b_Salto = b_Ataque = b_Soltado = b_Especial = b_Izq = b_Der = false;
        b_Smash = Vector2.zero;
    }

    private void ComprobarSuelo()
    {
        bool antes = EnSuelo;
        EnSuelo = false;
        m_PlataformaBajo = null;
        int n = m_Rb.GetContacts(m_Filtro, m_Contactos);
        for (int i = 0; i < n; i++)
        {
            var c = m_Contactos[i];
            if (c.collider == m_PlataformaIgnorada || c.normal.y < 0.6f) continue;
            EnSuelo = true;
            if (c.collider.GetComponent<PlatformEffector2D>() != null) m_PlataformaBajo = c.collider;
        }
        if ((m_Vel + m_Empuje).y > 0.5f) EnSuelo = false;
        if (EnSuelo && !antes) Aterrizar();
    }

    private void Aterrizar()
    {
        saltosAire = 1;
        recuperacionUsada = false;
        m_EmbestidaAire = false;
        bool fuerte = m_CaidaRapida || m_Vel.y < -6f;
        m_CaidaRapida = false;
        if (estado == Estado.Indefenso) estado = Estado.Normal;
        if (estado == Estado.Atacando && !m_EsEspecial && !m_EsContra && !m_EsCarrera && !m_EsOnda) estado = Estado.Normal;   // cancelar el aéreo al caer
        if (fuerte) { Efectos.Polvo(transform.position); Sonido.Efecto("sfx_aterrizar", 0.6f); }
    }

    private void EstadoNormal(Vector2 mover, float dt)
    {
        if (Mathf.Abs(mover.x) > 0.3f) MirandoDerecha = mover.x > 0f;
        float objetivo = mover.x * (EnSuelo ? datos.velocidad : datos.velocidadAire);
        m_Vel.x = Mathf.MoveTowards(m_Vel.x, objetivo, (EnSuelo ? 70f : 35f) * dt);

        // Cuánto tiempo lleva corriendo (para el ataque en carrera)
        if (EnSuelo && Mathf.Abs(mover.x) > 0.5f && Mathf.Abs(m_Vel.x) > datos.velocidad * 0.7f) m_TiempoCorriendo += dt;
        else m_TiempoCorriendo = 0f;

        // Bajar de una plataforma manteniendo abajo
        if (EnSuelo && m_PlataformaBajo != null && mover.y < -0.6f)
        {
            m_RelojAbajo += dt;
            if (m_RelojAbajo > 0.1f) Atravesar();
        }
        else m_RelojAbajo = 0f;

        // Caída rápida
        if (!EnSuelo && mover.y < -0.7f && m_Vel.y < 3f && !m_CaidaRapida)
        {
            m_CaidaRapida = true;
            m_Vel.y = -datos.caidaMax * 1.6f;
        }
        // Salto corto si se suelta rápido
        if (!EnSuelo && m_Vel.y > 0f && !m_SaltoCortado && !Mantiene(control.saltoMantenido))
        {
            m_Vel.y *= 0.55f;
            m_SaltoCortado = true;
        }

        if (b_Salto) Saltar();

        if (b_Smash != Vector2.zero)
        {
            if (Mathf.Abs(b_Smash.x) > 0.3f) MirandoDerecha = b_Smash.x > 0f;
            if (!EnSuelo) IniciarAtaque(b_Smash.y > 0.6f ? datos.arriba : datos.aereo);
            else if (b_Smash.y > 0.6f) IniciarAtaque(datos.arriba, 1.15f);
            else IniciarAtaque(datos.smash);
        }
        else if (b_Especial)
        {
            if (mover.y > 0.6f) Recuperacion(mover);
            else if (mover.y < -0.6f) Contraataque();
            else if (Mathf.Abs(mover.x) > 0.5f) Especial();   // lado + especial: el especial propio
            else LanzarOnda();                                   // especial solo: la onda de energía
        }
        else if (b_Ataque)
        {
            if (Mathf.Abs(mover.x) > 0.3f) MirandoDerecha = mover.x > 0f;
            if (!EnSuelo) IniciarAtaque(mover.y > 0.6f ? datos.arriba : datos.aereo);
            else if (mover.y > 0.6f) IniciarAtaque(datos.arriba);
            else if (m_TiempoCorriendo > 0.2f && Mathf.Abs(mover.x) > 0.5f && Mathf.Sign(mover.x) == Mathf.Sign(m_Vel.x)) AtaqueCarrera();
            else
            {
                // Esperar un instante: si se suelta es golpe normal, si se mantiene se carga el smash
                estado = Estado.Preparando;
                m_Tiempo = 0f;
                m_DirPreparada = mover;
                if (b_Soltado) EstadoPreparando(mover, 0f);
            }
        }
        else if (EnSuelo && Mantiene(control.escudoMantenido) && m_EscudoVida > 5f)
        {
            estado = Estado.Escudo;
            m_Vel.x = 0f;
        }
    }

    private void EstadoPreparando(Vector2 mover, float dt)
    {
        m_Vel.x = Mathf.MoveTowards(m_Vel.x, 0f, 40f * dt);
        m_Tiempo += dt;
        if (!EnSuelo) { estado = Estado.Normal; return; }
        bool mantenido = Mantiene(control.ataqueMantenido) && !b_Soltado;
        if (!mantenido)
        {
            bool lado = Mathf.Abs(m_DirPreparada.x) > 0.5f || Mathf.Abs(mover.x) > 0.5f;
            IniciarAtaque(lado ? datos.lateral : datos.jab);
        }
        else if (m_Tiempo >= 0.13f)
        {
            estado = Estado.Cargando;
            m_Carga = 0f;
            Sonido.Efecto("sfx_carga", 0.5f, 0f);
        }
    }

    private void EstadoCargando(float dt)
    {
        m_Vel.x = Mathf.MoveTowards(m_Vel.x, 0f, 40f * dt);
        m_Carga += dt;
        bool mantenido = Mantiene(control.ataqueMantenido) && !b_Soltado;
        if (!mantenido || m_Carga >= 1f)
        {
            IniciarAtaque(datos.smash, 1f + 0.45f * Mathf.Clamp01(m_Carga));
            if (m_Carga > 0.3f) Efectos.Destello(Pecho, new Color(1f, 0.95f, 0.45f), 0.6f + m_Carga * 0.6f);
        }
    }

    private void IniciarAtaque(Ataque a, float mult = 1f, bool especial = false, bool recuperacion = false)
    {
        if (a == null || string.IsNullOrEmpty(a.anim)) return;
        estado = Estado.Atacando;
        m_Ataque = a;
        m_Mult = mult;
        m_Tiempo = 0f;
        m_EsEspecial = especial;
        m_EsRecuperacion = recuperacion;
        m_EsCarrera = m_EsContra = m_EsOnda = m_OndaLanzada = false;
        m_Disparos = 0;
        m_Golpeados.Clear();
        int n = Mathf.Max(1, m_Anim.Cuadros(a.anim));
        m_ProximoDisparo = a.activoDesde * a.duracion / n;
        m_Anim.Reproducir(a.anim, n / a.duracion, false, true);
        if (!especial && !recuperacion) Sonido.Efecto("sfx_corte", 0.55f);
    }

    private void EstadoAtacando(Vector2 mover, float dt)
    {
        m_Tiempo += dt;
        int n = Mathf.Max(1, m_Anim.Cuadros(m_Ataque.anim));
        int cuadro = Mathf.Min(n - 1, (int)(m_Tiempo / m_Ataque.duracion * n));
        bool activo = cuadro >= m_Ataque.activoDesde && cuadro <= m_Ataque.activoHasta;
        float dir = MirandoDerecha ? 1f : -1f;

        if (m_EsEspecial && datos.tipoEspecial == TipoEspecial.Embestida)
        {
            if (activo)
            {
                m_Vel.x = dir * (EnSuelo ? 11f : 9f);
                if (!EnSuelo) m_Vel.y = Mathf.Max(m_Vel.y, 0.5f);
            }
            else m_Vel.x = Mathf.MoveTowards(m_Vel.x, 0f, 30f * dt);
        }
        else if (m_EsCarrera)
        {
            // Se desliza y va frenando, levantando polvo
            m_Vel.x = Mathf.MoveTowards(m_Vel.x, 0f, datos.velocidad * 2.6f * dt);
            m_RelojPolvo -= dt;
            if (EnSuelo && Mathf.Abs(m_Vel.x) > 1.5f && m_RelojPolvo <= 0f) { Efectos.Polvo(transform.position); m_RelojPolvo = 0.07f; }
        }
        else if (EnSuelo) m_Vel.x = Mathf.MoveTowards(m_Vel.x, 0f, 30f * dt);
        else if (m_EsOnda) m_Vel.x = Mathf.MoveTowards(m_Vel.x, 0f, 8f * dt);
        else if (!m_EsRecuperacion) m_Vel.x = Mathf.MoveTowards(m_Vel.x, mover.x * datos.velocidadAire, 20f * dt);

        // Imágenes fantasma del color del jugador mientras sube con la recuperación
        if (m_EsRecuperacion && m_Vel.y > 1f)
        {
            m_RelojFantasma -= dt;
            if (m_RelojFantasma <= 0f)
            {
                Efectos.Estela(m_Sr.sprite, transform.position, new Color(color.r, color.g, color.b, 0.55f), m_Sr.flipX, 1f, 0.25f, 9);
                m_RelojFantasma = 0.04f;
            }
        }

        if (m_EsOnda)
        {
            if (activo && !m_OndaLanzada) { SoltarOnda(); m_OndaLanzada = true; }
        }
        else if (m_EsEspecial && datos.tipoEspecial == TipoEspecial.Proyectil)
        {
            if (m_Disparos < datos.proyectilRafaga && m_Tiempo >= m_ProximoDisparo)
            {
                Disparar();
                m_Disparos++;
                m_ProximoDisparo = m_Tiempo + 0.09f;
            }
        }
        else if (activo) RevisarGolpes();

        // (si un contraataque lo golpeó en este mismo cuadro ya no está atacando)
        if (estado == Estado.Atacando && m_Tiempo >= m_Ataque.duracion)
        {
            estado = m_EsRecuperacion && !EnSuelo ? Estado.Indefenso : Estado.Normal;
            m_Mult = 1f;
        }
    }

    private void Saltar()
    {
        if (EnSuelo)
        {
            m_Vel.y = datos.salto;
            EnSuelo = false;
            m_SaltoCortado = false;
            Efectos.Polvo(transform.position);
            Sonido.Efecto("sfx_salto", 0.5f);
        }
        else if (saltosAire > 0)
        {
            saltosAire--;
            m_Vel.y = datos.salto * 0.92f;
            m_CaidaRapida = false;
            m_SaltoCortado = true;
            Efectos.Anillo(transform.position, Color.white, 0.9f);
            Efectos.Destello(transform.position + Vector3.up * 0.1f, Color.white, 0.5f);
            Sonido.Efecto("sfx_doble_salto", 0.5f);
        }
    }

    private void Atravesar()
    {
        if (m_PlataformaBajo == null) return;
        m_PlataformaIgnorada = m_PlataformaBajo;
        Physics2D.IgnoreCollision(m_Col, m_PlataformaIgnorada, true);
        m_RelojPlataforma = 0.35f;
        m_RelojAbajo = 0f;
        EnSuelo = false;
        m_Vel.y = -2f;
    }

    private void Especial()
    {
        if (datos.tipoEspecial == TipoEspecial.Embestida && !EnSuelo)
        {
            if (m_EmbestidaAire) return;
            m_EmbestidaAire = true;
        }
        IniciarAtaque(datos.especial, 1f, true);
        Sonido.Efecto(datos.sonidoEspecial, 0.7f);
        if (datos.tipoEspecial == TipoEspecial.Embestida) Efectos.Destello(Pecho, color, 0.8f);
    }

    private Vector3 Pecho => transform.position + Vector3.up * datos.cuerpo.y * 0.55f;

    // Especial solo: prepara la onda de energía; sale en el cuadro activo del golpe
    private void LanzarOnda()
    {
        if (m_OndaActiva != null || datos.onda == null || string.IsNullOrEmpty(datos.onda.anim)) return;
        IniciarAtaque(datos.onda, 1f, false);
        m_EsOnda = true;
        if (!EnSuelo) m_Vel.y = Mathf.Max(m_Vel.y, 1f);   // en el aire se queda flotando un instante
        float dir = MirandoDerecha ? 1f : -1f;
        Efectos.Destello(Pecho + new Vector3(dir * 0.3f, 0f, 0f), datos.colorOnda, 0.5f);
    }

    private void SoltarOnda()
    {
        float dir = MirandoDerecha ? 1f : -1f;
        Vector3 origen = transform.position + new Vector3(dir * (datos.cuerpo.x * 0.5f + 0.55f), datos.cuerpo.y * 0.55f, 0f);
        var p = new GameObject("Onda").AddComponent<Proyectil>();
        p.IniciarOnda(this, origen, dir);
        m_OndaActiva = p;
        Efectos.Destello(origen, datos.colorOnda, 1.1f);
        Sonido.Efecto("sfx_magia", 0.8f);
    }

    private void Recuperacion(Vector2 mover)
    {
        if (recuperacionUsada) return;
        recuperacionUsada = true;
        if (Mathf.Abs(mover.x) > 0.3f) MirandoDerecha = mover.x > 0f;
        IniciarAtaque(datos.recuperacion, 1f, false, true);
        m_Vel.y = datos.salto * 1.3f;
        m_Vel.x = mover.x * 3.5f;
        m_CaidaRapida = false;
        m_SaltoCortado = true;
        m_RelojFantasma = 0f;
        // Destello grande del color del jugador para que se note la recuperación
        Efectos.Destello(Pecho, color, 1.6f);
        Efectos.Anillo(transform.position, color, 1.4f);
        Sonido.Efecto("sfx_recuperacion", 0.6f);
    }

    // Atacar mientras corre: se lanza hacia adelante con el ataque lateral
    private void AtaqueCarrera()
    {
        IniciarAtaque(datos.carrera);
        m_EsCarrera = true;
        m_Vel.x = (MirandoDerecha ? 1f : -1f) * datos.velocidad * 1.4f;
        m_TiempoCorriendo = 0f;
        m_RelojPolvo = 0f;
        Efectos.Polvo(transform.position);
    }

    // Abajo + especial: se pone en guardia; si lo golpean en la ventana, devuelve el golpe
    private void Contraataque()
    {
        estado = Estado.Contra;
        m_Tiempo = 0f;
        m_Vel.x *= 0.3f;
        Efectos.Destello(Pecho, new Color(0.8f, 0.9f, 1f), 0.9f);
        Sonido.Efecto("sfx_magia", 0.6f);
    }

    private void EstadoContra(float dt)
    {
        m_Tiempo += dt;
        m_Vel.x = Mathf.MoveTowards(m_Vel.x, 0f, (EnSuelo ? 50f : 10f) * dt);
        if (m_Tiempo >= ContraFin) estado = Estado.Normal;   // si nadie lo golpeó, queda abierto un momento
    }

    private void Contraatacar(Luchador atacante, Ataque recibido, float mult)
    {
        MirarHacia(atacante.transform.position.x);
        float dir = MirandoDerecha ? 1f : -1f;
        // El golpe de vuelta es más fuerte que el que recibió
        var c = datos.contra;
        var golpe = new Ataque
        {
            anim = c.anim, duracion = c.duracion, activoDesde = c.activoDesde, activoHasta = c.activoHasta,
            cajaCentro = c.cajaCentro, cajaTamano = c.cajaTamano, crecimiento = c.crecimiento, angulo = c.angulo, sonido = c.sonido,
            dano = Mathf.Max(c.dano, recibido.dano * mult * 1.3f),
            baseKb = Mathf.Max(c.baseKb, recibido.baseKb * mult * 1.2f),
        };
        IniciarAtaque(golpe);
        m_EsContra = true;
        Vector3 pecho = transform.position + Vector3.up * datos.cuerpo.y * 0.55f;
        Efectos.Anillo(pecho, Color.white, 2.2f);
        Efectos.Destello(pecho, Color.white, 2f);
        Sonido.Efecto("sfx_escudo", 0.9f, 0f);

        // Si el atacante está cerca le llega el golpe; si fue un proyectil de lejos, solo se bloquea
        Vector2 d = atacante.transform.position - transform.position;
        if (Mathf.Abs(d.x) < 2.6f && Mathf.Abs(d.y) < 2f)
        {
            m_Golpeados.Add(atacante);
            if (atacante.RecibirGolpe(golpe, this, 1f, dir))
            {
                m_Congelado = Mathf.Min(0.2f, 0.05f + golpe.dano * 0.006f);
                m_Combate.Sacudir(0.6f);
            }
        }
    }

    private void Disparar()
    {
        if (datos.proyectil == null || datos.proyectil.Length == 0) return;
        float dir = MirandoDerecha ? 1f : -1f;
        var go = new GameObject("Proyectil");
        var p = go.AddComponent<Proyectil>();
        Vector3 origen = transform.position + new Vector3(dir * (datos.cuerpo.x * 0.5f + 0.25f), datos.cuerpo.y * 0.58f, 0f);
        p.Iniciar(this, origen, dir);
    }

    private void EstadoEscudo(Vector2 mover, float dt)
    {
        m_Vel.x = Mathf.MoveTowards(m_Vel.x, 0f, 60f * dt);
        m_EscudoVida -= 9f * dt;
        if (m_EscudoVida <= 0f) { RomperEscudo(); return; }
        if (!Mantiene(control.escudoMantenido) || !EnSuelo) { estado = Estado.Normal; return; }
        if (b_Salto) { estado = Estado.Normal; Saltar(); return; }
        if ((b_Izq || b_Der) && m_EsperaRodar <= 0f)
        {
            // Rodar hacia un lado sin recibir daño (después hay que esperar un momento para volver a rodar)
            estado = Estado.Rodando;
            m_DirRodar = b_Der ? 1 : -1;
            m_RelojRodar = 0.35f;
            m_Invencible = Mathf.Max(m_Invencible, 0.3f);
        }
    }

    private void EstadoRodando(float dt)
    {
        m_Vel.x = m_DirRodar * 6.5f;
        m_RelojRodar -= dt;
        if (m_RelojRodar <= 0f)
        {
            estado = Estado.Normal;
            m_EsperaRodar = 0.6f;
            m_Vel.x = 0f;
            MirandoDerecha = m_DirRodar < 0;
        }
    }

    private void RomperEscudo()
    {
        estado = Estado.EscudoRoto;
        m_Aturdido = 2.2f;
        m_EscudoVida = EscudoMax * 0.4f;
        m_Vel = new Vector2(0f, 9f);
        Efectos.Anillo(transform.position + Vector3.up * datos.cuerpo.y * 0.5f, color, 2f);
        Efectos.Destello(Pecho, color, 1.5f);
        Sonido.Efecto("sfx_escudo_roto", 0.9f, 0f);
    }

    // ---------------- Golpes ----------------

    private void RevisarGolpes()
    {
        float dir = MirandoDerecha ? 1f : -1f;
        Vector2 c = m_Ataque.cajaCentro;
        Vector2 centro = (Vector2)transform.position + new Vector2(c.x * dir, c.y);
        var golpeados = Physics2D.OverlapBoxAll(centro, m_Ataque.cajaTamano, 0f, Combate.MascaraLuchador);
        foreach (var h in golpeados)
        {
            var otro = h.GetComponent<Luchador>();
            if (otro == null || otro == this || m_Golpeados.Contains(otro) || !otro.Activo) continue;
            m_Golpeados.Add(otro);
            if (otro.RecibirGolpe(m_Ataque, this, m_Mult, dir))
                m_Congelado = Mathf.Min(0.2f, 0.05f + m_Ataque.dano * m_Mult * 0.006f);
        }
    }

    // Devuelve true si el golpe conectó (aunque sea en el escudo)
    public bool RecibirGolpe(Ataque a, Luchador atacante, float mult, float dir)
    {
        if (estado == Estado.Fuera || Invencible) return false;
        if (estado == Estado.Atacando && m_EsContra) return false;   // mientras devuelve el golpe no lo tocan
        if (ContraActivo && atacante != null && atacante != this)
        {
            Contraatacar(atacante, a, mult);
            return true;
        }
        float lag = Mathf.Min(0.2f, 0.05f + a.dano * mult * 0.006f);
        Vector3 punto = transform.position + new Vector3(-dir * datos.cuerpo.x * 0.3f, datos.cuerpo.y * 0.55f, 0f);

        if (estado == Estado.Escudo)
        {
            m_EscudoVida -= a.dano * mult * 1.4f;
            m_Empuje = new Vector2(dir * (1.5f + a.dano * 0.12f), 0f);
            m_Congelado = lag;
            Efectos.Golpe(punto, 4f, Color.white);
            Sonido.Efecto("sfx_escudo", 0.7f);
            if (m_EscudoVida <= 0f) RomperEscudo();
            return true;
        }

        porcentaje = Mathf.Min(999f, porcentaje + a.dano * mult);
        float kb = (a.baseKb * mult + porcentaje * a.crecimiento * (0.85f + 0.15f * mult)) * 100f / datos.peso;
        float ang = a.angulo * Mathf.Deg2Rad;
        m_Empuje = new Vector2(Mathf.Cos(ang) * dir, Mathf.Sin(ang)) * kb;
        m_Vel = Vector2.zero;
        m_Aturdido = Mathf.Max(0.18f, kb * 0.026f);
        estado = Estado.Aturdido;
        m_CaidaRapida = false;
        recuperacionUsada = false;
        m_EmbestidaAire = false;
        saltosAire = 1;
        m_Congelado = lag;
        if (atacante != null && atacante != this) ultimoAtacante = atacante;
        m_Anim.Reproducir("hurt", 10f, false, true);

        Efectos.Golpe(punto, kb, atacante != null ? atacante.color : Color.white);
        if (kb < 9f) Sonido.Efecto("sfx_golpe_debil", 0.7f);
        else if (kb < 18f) Sonido.Efecto("sfx_golpe_medio", 0.8f);
        else { Sonido.Efecto("sfx_golpe_fuerte", 1f); m_Combate.Sacudir(kb / 12f); }
        m_Combate.GolpeRecibido(this);
        return true;
    }

    // ---------------- KO y reaparición ----------------

    public void Morir()
    {
        estado = Estado.Fuera;
        m_Rb.simulated = false;
        m_Sr.enabled = false;
        m_Escudo.enabled = false;
        m_PlataformaReaparicion.enabled = false;
        vidas--;
        caidas++;
    }

    public void Reaparecer(Vector2 pos)
    {
        transform.position = pos;
        m_Rb.position = pos;
        m_Rb.simulated = true;
        m_Rb.linearVelocity = Vector2.zero;
        m_Sr.enabled = true;
        porcentaje = 0f;
        m_Vel = m_Empuje = Vector2.zero;
        estado = Estado.Reapareciendo;
        m_Espera = 2.5f;
        m_Invencible = 4.5f;
        m_EscudoVida = EscudoMax;
        recuperacionUsada = false;
        saltosAire = 1;
        ultimoAtacante = null;
        m_PlataformaReaparicion.enabled = true;
        Efectos.Anillo(transform.position + Vector3.up * datos.cuerpo.y * 0.5f, color, 2.5f);
        Efectos.Destello(Pecho, color, 1.8f);
        Sonido.Efecto("sfx_reaparecer", 0.7f, 0f);
    }

    // ---------------- Visual ----------------

    private void ActualizarVisual()
    {
        if (estado == Estado.Fuera || m_Sr == null) return;
        m_Sr.flipX = !MirandoDerecha;

        Color c = m_Tinte;
        if (estado == Estado.Cargando) c = Color.Lerp(m_Tinte, new Color(1f, 1f, 0.4f), Mathf.PingPong(Time.time * 8f, 1f) * 0.75f);
        if (estado == Estado.EscudoRoto) c = Color.Lerp(m_Tinte, new Color(1f, 0.55f, 0.55f), Mathf.PingPong(Time.time * 4f, 1f));
        if (estado == Estado.Indefenso) c *= new Color(0.6f, 0.6f, 0.72f, 1f);
        if (Invencible && estado != Estado.Rodando) c.a = Mathf.Repeat(Time.time * 10f, 1f) > 0.5f ? 0.45f : 1f;
        if (estado == Estado.Rodando) c.a = 0.55f;
        if (estado == Estado.Contra) c *= new Color(0.8f, 0.9f, 1f, 1f);
        m_Sr.color = c;

        // El anillo del escudo también sirve de destello blanco durante la ventana del contraataque
        bool contra = ContraActivo;
        m_Escudo.enabled = estado == Estado.Escudo || contra;
        if (m_Escudo.enabled)
        {
            // El sprite del escudo mide 2 unidades; se encoge cuando se gasta
            float s = contra ? 1.25f : Mathf.Lerp(0.35f, 1f, Escudo01) * 1.15f;
            m_Escudo.transform.localScale = Vector3.one * s * datos.cuerpo.y / 2f;
            m_Escudo.color = contra ? new Color(1f, 1f, 1f, 0.45f + 0.45f * Mathf.PingPong(Time.time * 10f, 1f))
                                    : new Color(color.r, color.g, color.b, 0.75f);
        }

        switch (estado)
        {
            case Estado.Normal:
            case Estado.Reapareciendo:
                if (EnSuelo || estado == Estado.Reapareciendo)
                {
                    if (Mathf.Abs(m_Vel.x) > 0.6f) m_Anim.Reproducir("run", 12f, true);
                    else m_Anim.Reproducir("idle", 8f, true);
                }
                else AnimAire();
                break;
            case Estado.Indefenso: AnimAire(); break;
            case Estado.Preparando:
            case Estado.Cargando: m_Anim.Fijar(datos.smash.anim, 0); break;
            case Estado.Escudo:
                if (m_Anim.Tiene("shield")) m_Anim.Fijar("shield", m_Anim.Cuadros("shield") - 1);
                else m_Anim.Fijar("idle", 0);
                break;
            case Estado.Rodando: m_Anim.Reproducir("run", 16f, true); break;
            case Estado.Contra:
                if (m_Anim.Tiene("shield")) m_Anim.Fijar("shield", m_Anim.Cuadros("shield") - 1);
                else m_Anim.Fijar(datos.lateral.anim, 0);
                break;
            case Estado.Aturdido:
            case Estado.EscudoRoto: m_Anim.Reproducir("hurt", 8f, false); break;
        }
    }

    private void AnimAire()
    {
        int n = m_Anim.Cuadros("jump");
        if (n < 4) { m_Anim.Reproducir("jump", 10f, true); return; }
        float vy = (m_Vel + m_Empuje).y;
        float t = Mathf.InverseLerp(datos.salto, -datos.caidaMax, vy);
        m_Anim.Fijar("jump", 1 + Mathf.RoundToInt(t * (n - 3)));
    }

    // Caja de golpe actual (para depurar en la vista de escena)
    private void OnDrawGizmos()
    {
        if (estado != Estado.Atacando || m_Ataque == null) return;
        float dir = MirandoDerecha ? 1f : -1f;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position + new Vector3(m_Ataque.cajaCentro.x * dir, m_Ataque.cajaCentro.y, 0), m_Ataque.cajaTamano);
    }
}

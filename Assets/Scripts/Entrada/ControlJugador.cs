using UnityEngine;
using UnityEngine.InputSystem;

// Entrada de un jugador: teclado (dos esquemas), mando o bot.
// Cada cuadro se llama a Leer() y luego se consultan los campos.
public abstract class ControlJugador
{
    public Vector2 mover;
    public bool saltoBajado, saltoMantenido;
    public bool ataqueBajado, ataqueMantenido, ataqueSoltado;
    public bool especialBajado;
    public bool escudoMantenido;
    public bool pausaBajada;
    public Vector2 smash;   // stick derecho: dirección solo en el cuadro en que se empuja

    // Para menús y para rodar con el escudo
    public bool izqBajado, derBajado, arribaBajado, abajoBajado, confirmar, cancelar;

    private Vector2 m_MoverAnterior;

    public abstract void Leer();

    protected void CalcularBordes()
    {
        izqBajado = mover.x < -0.5f && m_MoverAnterior.x >= -0.5f;
        derBajado = mover.x > 0.5f && m_MoverAnterior.x <= 0.5f;
        arribaBajado = mover.y > 0.5f && m_MoverAnterior.y <= 0.5f;
        abajoBajado = mover.y < -0.5f && m_MoverAnterior.y >= -0.5f;
        m_MoverAnterior = mover;
    }

    protected void Limpiar()
    {
        mover = Vector2.zero; smash = Vector2.zero;
        saltoBajado = saltoMantenido = ataqueBajado = ataqueMantenido = ataqueSoltado = false;
        especialBajado = escudoMantenido = pausaBajada = confirmar = cancelar = false;
        CalcularBordes();
    }

    public static ControlJugador Crear(ConfigJugador c)
    {
        switch (c.control)
        {
            case TipoControl.Teclado1: return new ControlTeclado(1);
            case TipoControl.Teclado2: return new ControlTeclado(2);
            case TipoControl.Mando: return new ControlMando(c.mando);
            default: return new ControlBot();
        }
    }
}

// Teclado. Esquema 1: WASD + F (ataque), G (especial), H (escudo).
// Esquema 2: flechas + K (ataque), L (especial), Ñ (escudo); también sirve el teclado numérico 1, 2, 3.
public class ControlTeclado : ControlJugador
{
    private readonly int m_Esquema;
    public ControlTeclado(int esquema) { m_Esquema = esquema; }

    private static bool Pulsada(Keyboard k, params Key[] teclas)
    {
        foreach (var t in teclas) if (k[t].isPressed) return true;
        return false;
    }

    private static bool Bajada(Keyboard k, params Key[] teclas)
    {
        foreach (var t in teclas) if (k[t].wasPressedThisFrame) return true;
        return false;
    }

    private static bool Soltada(Keyboard k, params Key[] teclas)
    {
        foreach (var t in teclas) if (k[t].wasReleasedThisFrame) return true;
        return false;
    }

    public override void Leer()
    {
        var k = Keyboard.current;
        if (k == null) { Limpiar(); return; }
        Key izq, der, arr, aba;
        Key[] ataque, especial, escudo, ok, atras;
        if (m_Esquema == 1)
        {
            izq = Key.A; der = Key.D; arr = Key.W; aba = Key.S;
            ataque = new[] { Key.F }; especial = new[] { Key.G }; escudo = new[] { Key.H };
            ok = new[] { Key.F, Key.Enter, Key.Space }; atras = new[] { Key.G, Key.Escape };
        }
        else
        {
            izq = Key.LeftArrow; der = Key.RightArrow; arr = Key.UpArrow; aba = Key.DownArrow;
            ataque = new[] { Key.K, Key.Numpad1 }; especial = new[] { Key.L, Key.Numpad2 }; escudo = new[] { Key.Semicolon, Key.Numpad3 };
            ok = new[] { Key.K, Key.Numpad1, Key.NumpadEnter }; atras = new[] { Key.L, Key.Numpad2, Key.Backspace };
        }
        mover = new Vector2((k[der].isPressed ? 1 : 0) - (k[izq].isPressed ? 1 : 0),
                            (k[arr].isPressed ? 1 : 0) - (k[aba].isPressed ? 1 : 0));
        saltoBajado = k[arr].wasPressedThisFrame;
        saltoMantenido = k[arr].isPressed;
        ataqueBajado = Bajada(k, ataque);
        ataqueMantenido = Pulsada(k, ataque);
        ataqueSoltado = Soltada(k, ataque);
        especialBajado = Bajada(k, especial);
        escudoMantenido = Pulsada(k, escudo);
        pausaBajada = m_Esquema == 1 ? k[Key.Escape].wasPressedThisFrame : false;
        smash = Vector2.zero;
        confirmar = Bajada(k, ok);
        cancelar = Bajada(k, atras);
        CalcularBordes();
    }
}

// Mando (PlayStation, Xbox o genérico).
// Stick izquierdo o cruceta: mover. Cruz/A: saltar. Cuadrado/X: ataque. Triángulo/Y o Círculo/B: especial.
// L1, R1, L2, R2: escudo. Stick derecho: smash directo. Options/Start: pausa.
public class ControlMando : ControlJugador
{
    private readonly int m_Indice;
    private Vector2 m_DerechoAnterior;
    public ControlMando(int indice) { m_Indice = indice; }

    public Gamepad Mando => m_Indice >= 0 && m_Indice < Gamepad.all.Count ? Gamepad.all[m_Indice] : null;

    public override void Leer()
    {
        var g = Mando;
        if (g == null) { Limpiar(); return; }
        Vector2 cruceta = g.dpad.ReadValue();
        Vector2 stick = g.leftStick.ReadValue();
        Vector2 m = cruceta.sqrMagnitude > 0.1f ? cruceta : stick;
        if (Mathf.Abs(m.x) < 0.25f) m.x = 0;
        if (Mathf.Abs(m.y) < 0.25f) m.y = 0;
        mover = Vector2.ClampMagnitude(m, 1f);
        saltoBajado = g.buttonSouth.wasPressedThisFrame;
        saltoMantenido = g.buttonSouth.isPressed;
        ataqueBajado = g.buttonWest.wasPressedThisFrame;
        ataqueMantenido = g.buttonWest.isPressed;
        ataqueSoltado = g.buttonWest.wasReleasedThisFrame;
        especialBajado = g.buttonNorth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame;
        escudoMantenido = g.leftShoulder.isPressed || g.rightShoulder.isPressed || g.leftTrigger.ReadValue() > 0.5f || g.rightTrigger.ReadValue() > 0.5f;
        pausaBajada = g.startButton.wasPressedThisFrame;
        Vector2 der = g.rightStick.ReadValue();
        smash = der.magnitude > 0.65f && m_DerechoAnterior.magnitude <= 0.65f ? der.normalized : Vector2.zero;
        m_DerechoAnterior = der;
        confirmar = g.buttonSouth.wasPressedThisFrame || g.buttonWest.wasPressedThisFrame;
        cancelar = g.buttonEast.wasPressedThisFrame;
        CalcularBordes();
    }
}

// Bot: la IA decide qué "botones" apretar y por cuánto tiempo
public class ControlBot : ControlJugador
{
    public Vector2 deseoMover;
    public bool deseoEscudo;
    private float m_AtaqueHasta, m_EspecialHasta, m_SaltoHasta;
    private bool m_AtaqueAntes, m_EspecialAntes, m_SaltoAntes;

    public void PulsarAtaque(float mantener) { m_AtaqueHasta = Time.time + mantener; }
    public void PulsarEspecial() { m_EspecialHasta = Time.time + 0.05f; }
    public void PulsarSalto(float mantener) { m_SaltoHasta = Time.time + mantener; }
    public void Soltar() { m_AtaqueHasta = m_EspecialHasta = m_SaltoHasta = 0; deseoMover = Vector2.zero; deseoEscudo = false; }

    public override void Leer()
    {
        mover = deseoMover;
        bool ataque = Time.time < m_AtaqueHasta;
        bool especial = Time.time < m_EspecialHasta;
        bool salto = Time.time < m_SaltoHasta;
        ataqueBajado = ataque && !m_AtaqueAntes;
        ataqueSoltado = !ataque && m_AtaqueAntes;
        ataqueMantenido = ataque;
        especialBajado = especial && !m_EspecialAntes;
        saltoBajado = salto && !m_SaltoAntes;
        saltoMantenido = salto;
        escudoMantenido = deseoEscudo;
        m_AtaqueAntes = ataque; m_EspecialAntes = especial; m_SaltoAntes = salto;
        smash = Vector2.zero;
        pausaBajada = confirmar = cancelar = false;
        CalcularBordes();
    }
}

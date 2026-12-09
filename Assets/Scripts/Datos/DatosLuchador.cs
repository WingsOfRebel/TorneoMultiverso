using System;
using UnityEngine;

// Tipo de ataque especial de cada luchador
public enum TipoEspecial { Embestida, Proyectil }

// Una animación: lista de cuadros (sprites) con su nombre
[Serializable]
public class Animacion
{
    public string nombre;
    public Sprite[] cuadros;
}

// Datos de un ataque: qué animación usa, cuánto dura, en qué cuadros golpea y con qué fuerza
[Serializable]
public class Ataque
{
    public string anim;
    public float duracion = 0.35f;          // segundos de toda la animación
    public int activoDesde, activoHasta;    // cuadros en los que la caja de golpe está activa
    public Vector2 cajaCentro;              // en unidades, mirando a la derecha, desde los pies
    public Vector2 cajaTamano = Vector2.one;
    public float dano = 5f;                 // % de daño
    public float baseKb = 4f;               // empuje base
    public float crecimiento = 0.06f;       // cuánto crece el empuje con el % del rival
    public float angulo = 40f;              // ángulo de salida en grados
    public string sonido = "sfx_golpe_medio";
}

// Todo lo que define a un luchador: animaciones, estadísticas y movimientos
[CreateAssetMenu(menuName = "Torneo/Datos Luchador")]
public class DatosLuchador : ScriptableObject
{
    [Header("Identidad")]
    public string id;
    public string nombre;
    public string titulo;
    public string mundo;
    [TextArea(3, 8)] public string historia;
    public Sprite retrato;
    public Animacion[] animaciones;

    [Header("Cuerpo y movimiento")]
    public Vector2 cuerpo = new Vector2(0.6f, 1.5f);   // caja de choque (ancho, alto)
    public float peso = 100f;
    public float velocidad = 6f;
    public float velocidadAire = 5f;
    public float salto = 12.5f;
    public float gravedad = 34f;
    public float caidaMax = 13f;

    [Header("Movimientos")]
    public Ataque jab, lateral, arriba, aereo, smash, especial, recuperacion;
    public Ataque carrera;   // atacar mientras corre
    public Ataque contra;    // golpe de vuelta del contraataque
    public Ataque onda;      // especial normal: onda de energía (tipo hadouken)
    public Color colorOnda = Color.white;
    public TipoEspecial tipoEspecial;
    public string sonidoEspecial = "sfx_embestida";

    [Header("Proyectil (si el especial dispara)")]
    public Sprite[] proyectil;
    public float proyectilVelocidad = 14f;
    public float proyectilVida = 0.9f;
    public float proyectilEscala = 1f;
    public int proyectilRafaga = 1;
    public Vector2 proyectilCaja = new Vector2(0.4f, 0.3f);

    public Sprite[] Anim(string nombreAnim)
    {
        if (animaciones == null) return null;
        foreach (var a in animaciones) if (a.nombre == nombreAnim) return a.cuadros;
        return null;
    }
}

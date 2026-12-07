using System;
using UnityEngine;

public enum TipoControl { Teclado1, Teclado2, Mando, Bot }

// Configuración de un jugador para la próxima pelea
[Serializable]
public class ConfigJugador
{
    public TipoControl control;
    public int mando;          // índice del mando (si control = Mando)
    public int luchador = -1;  // índice en el catálogo (-1 = aleatorio)
    public bool listo;
}

// Datos que pasan del menú a la pelea
public static class Partida
{
    public static int cantidad = 2;     // de 2 a 4 jugadores
    public static int vidas = 3;
    public static int escenario = -1;   // -1 = aleatorio
    public static ConfigJugador[] jugadores =
    {
        new ConfigJugador { control = TipoControl.Teclado1 },
        new ConfigJugador { control = TipoControl.Teclado2 },
        new ConfigJugador { control = TipoControl.Bot },
        new ConfigJugador { control = TipoControl.Bot },
    };

    // Colores de jugador como en Smash: rojo, azul, amarillo y verde
    public static readonly Color[] Colores =
    {
        new Color(0.95f, 0.27f, 0.27f),
        new Color(0.27f, 0.55f, 1f),
        new Color(1f, 0.84f, 0.2f),
        new Color(0.3f, 0.88f, 0.38f),
    };

    public static string Etiqueta(int i) => "J" + (i + 1);

    public static string NombreControl(ConfigJugador c)
    {
        switch (c.control)
        {
            case TipoControl.Teclado1: return "TECLADO 1";
            case TipoControl.Teclado2: return "TECLADO 2";
            case TipoControl.Mando: return "MANDO " + (c.mando + 1);
            default: return "BOT";
        }
    }
}

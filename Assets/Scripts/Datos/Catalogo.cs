using System;
using UnityEngine;

// Información de un escenario para los menús
[Serializable]
public class EscenarioInfo
{
    public string nombre;
    public string homenaje;
    public GameObject prefab;
    public Sprite vista;
}

// Lista de todo el contenido del juego. La herramienta del editor la llena (Resources/Catalogo).
public class Catalogo : ScriptableObject
{
    public DatosLuchador[] luchadores;
    public EscenarioInfo[] escenarios;
    public Font fuente;
    public Sprite escudo, punto, blanco, chispa, brillo, destello;
    public Sprite[] polvo, ondaHalo, ondaNucleo;

    private static Catalogo s_Instancia;
    public static Catalogo I
    {
        get
        {
            if (s_Instancia == null) s_Instancia = Resources.Load<Catalogo>("Catalogo");
            return s_Instancia;
        }
    }
}

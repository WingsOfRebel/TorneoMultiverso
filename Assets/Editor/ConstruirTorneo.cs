using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Herramienta del editor: menú "Torneo > Construir todo".
// Configura los sprites, crea los datos de los 12 luchadores (animaciones, cajas de golpe y estadísticas),
// los 4 escenarios, el catálogo, las escenas del menú y de la pelea, y los ajustes de compilación.
public static class ConstruirTorneo
{
    private const string Arte = "Assets/Arte";
    private const string Generado = "Assets/Generado";
    private const string Plantilla = "Assets/Scenes/SampleScene.unity";
    private const string EscenaMenu = "Assets/Scenes/00 Menu.unity";
    private const string EscenaCombate = "Assets/Scenes/01 Combate.unity";
    private const float PPU = 48f;
    private static readonly StringBuilder s_Rep = new StringBuilder();

    // ---------- Datos que escribió el script de Python (Resources/luchadores.json) ----------
    [Serializable] private class JTira { public string nombre; public int n, hitIzq, hitDer, hitAbajo, hitArriba, activoDesde, activoHasta, alcance; }
    [Serializable] private class JLuchador { public string id; public int escala, alto, ancho, cuerpoIzq, cuerpoDer, cuerpoAlto; public JTira[] tiras; }
    [Serializable] private class JDatos { public int ppu; public JLuchador[] luchadores; }

    // ---------- Definición de cada luchador ----------
    private class Def
    {
        public string id, nombre, titulo, mundo, historia;
        public float peso = 100, velocidad = 6, salto = 12.5f, fuerza = 1f;
        public string jab = "attack1", lateral = "attack2", arriba = "attack3", aereo = "attack2", smash = "attack3", especial = "attack1";
        public string onda;                    // animación para lanzar la onda (si no se pone, usa la del golpe rápido)
        public Color colorOnda = Color.white;  // color de la onda de energía
        public TipoEspecial tipo = TipoEspecial.Embestida;
        public string sonidoEsp = "sfx_embestida";
        public float durEsp = 0.5f;
        // Proyectil
        public string proyectil;
        public float pVel = 14, pVida = 0.9f, pEscala = 1, pDano = 5, pKb = 3, pCrec = 0.03f, pAng = 15;
        public int pRafaga = 1;
        public Vector2 pCaja = new Vector2(0.4f, 0.3f);
    }

    private static readonly Def[] Defs =
    {
        new Def { id = "Lenador", nombre = "Leñador", titulo = "El Hacha del Bosque", mundo = "Bosque de Pinos", colorOnda = new Color(0.35f, 1f, 0.45f),
            historia = "Protegía su bosque de las máquinas del Barón de Vapor. Cuando un portal se abrió entre los pinos, tomó su hacha y lo cruzó para demostrar que la fuerza de un leñador vale en cualquier mundo.",
            peso = 110, velocidad = 5.6f, salto = 12.5f, fuerza = 1.08f, jab = "attack1", lateral = "attack2", arriba = "attack3", aereo = "attack2", smash = "attack1", especial = "attack2" },
        new Def { id = "Ladron", nombre = "Ladrón de Tumbas", titulo = "El Saqueador Veloz", mundo = "Minas abandonadas", colorOnda = new Color(1f, 0.82f, 0.3f),
            historia = "Vive de lo que encuentra bajo tierra. Escuchó que el campeón del torneo se lleva un tesoro de otro mundo, y nadie corre más rápido que él cuando hay oro de por medio.",
            peso = 85, velocidad = 6.8f, salto = 13.2f, fuerza = 0.92f, jab = "attack1", lateral = "attack2", arriba = "attack3", aereo = "attack1", smash = "attack2", especial = "attack3" },
        new Def { id = "Baron", nombre = "Barón de Vapor", titulo = "Señor de la Fábrica", mundo = "Fábrica de vapor", colorOnda = new Color(1f, 0.55f, 0.15f),
            historia = "El dueño de la fábrica y el villano de su mundo. Su armadura de vapor lo hace lento pero muy pesado. Entró al torneo para llevar sus máquinas a todos los mundos.",
            peso = 125, velocidad = 4.8f, salto = 11.5f, fuerza = 1.15f, jab = "attack1", lateral = "attack3", arriba = "attack2", aereo = "attack3", smash = "attack2", especial = "attack1",
            tipo = TipoEspecial.Proyectil, sonidoEsp = "sfx_vapor", proyectil = "vapor", pVel = 7, pVida = 0.55f, pEscala = 1f, pDano = 7, pKb = 6, pCrec = 0.07f, pAng = 50, pCaja = new Vector2(1.2f, 0.7f) },
        new Def { id = "Kaito", colorOnda = new Color(1f, 0.38f, 0.2f), nombre = "Kaito", titulo = "Puño del Amanecer", mundo = "Aldea de la Montaña",
            historia = "Un peleador que entrena desde niño solo con sus manos. No usa armas: dice que un verdadero guerrero solo necesita voluntad. Vino al torneo a medirse con los mejores.",
            peso = 100, velocidad = 6.2f, salto = 13f, fuerza = 1f, jab = "attack1", lateral = "attack2", arriba = "attack2", aereo = "attack2", smash = "attack3", especial = "attack1" },
        new Def { id = "Takeshi", colorOnda = new Color(0.35f, 0.65f, 1f), nombre = "Takeshi", titulo = "La Espada Silenciosa", mundo = "Aldea de la Montaña",
            historia = "Guardián de un templo que juró proteger una espada legendaria. Cree que el torneo es la prueba final de su honor y no piensa perder.",
            peso = 105, velocidad = 5.6f, salto = 12.5f, fuerza = 1.06f, jab = "attack3", lateral = "attack1", arriba = "attack2", aereo = "attack3", smash = "attack2", especial = "attack1" },
        new Def { id = "Kage", colorOnda = new Color(0.72f, 0.42f, 1f), nombre = "Kage", titulo = "La Sombra Veloz", mundo = "Aldea de la Montaña",
            historia = "Un ninja que se mueve sin hacer ruido. Nadie sabe quién lo envió al torneo ni qué busca en realidad. Es ligero y muy rápido, pero sale volando con facilidad.",
            peso = 82, velocidad = 7.2f, salto = 13.8f, fuerza = 0.9f, jab = "attack2", lateral = "attack1", arriba = "attack3", aereo = "attack2", smash = "attack1", especial = "attack3" },
        new Def { id = "Lucian", colorOnda = new Color(0.75f, 0.92f, 1f), nombre = "Lucian", titulo = "El Vampiro Converso", mundo = "Castillo de la Noche Eterna",
            historia = "Era un caballero hasta que la Condesa lo convirtió en vampiro. Pelea para recuperar su humanidad, aunque cada noche le cuesta más resistir.",
            peso = 108, velocidad = 5.4f, salto = 12.4f, fuerza = 1.05f, jab = "attack2", lateral = "attack3", arriba = "attack3", aereo = "attack2", smash = "attack1", especial = "attack1" },
        new Def { id = "Carmilla", colorOnda = new Color(0.95f, 0.15f, 0.3f), nombre = "Carmilla", titulo = "La Condesa de Sangre", mundo = "Castillo de la Noche Eterna",
            historia = "La dueña del castillo. Lanza esferas de sangre desde lejos y prefiere que otros se ensucien las manos. Quiere sentarse en el trono del multiverso.",
            peso = 90, velocidad = 5.4f, salto = 12.6f, fuerza = 0.98f, jab = "attack1", lateral = "attack2", arriba = "attack4", aereo = "attack1", smash = "attack4", especial = "attack2",
            tipo = TipoEspecial.Proyectil, sonidoEsp = "sfx_magia", proyectil = "sangre", pVel = 9, pVida = 1f, pEscala = 1f, pDano = 9, pKb = 5, pCrec = 0.08f, pAng = 40, pCaja = new Vector2(0.6f, 0.6f) },
        new Def { id = "Lilith", colorOnda = new Color(1f, 0.45f, 0.8f), nombre = "Lilith", titulo = "La Joven Vampira", mundo = "Castillo de la Noche Eterna",
            historia = "La más joven del castillo. Se escapó para conocer el mundo y terminó en el torneo. Es ágil y atrevida, y le encanta provocar a la Condesa.",
            peso = 88, velocidad = 6.4f, salto = 13.4f, fuerza = 0.95f, jab = "attack1", lateral = "attack2", arriba = "attack4", aereo = "attack3", smash = "attack1", especial = "attack2" },
        new Def { id = "Vito", colorOnda = new Color(1f, 0.95f, 0.35f), nombre = "Vito", titulo = "El Pistolero", mundo = "La Ciudad de la Niebla",
            historia = "El jefe de la banda de la ciudad. Nunca pelea limpio y siempre guarda una bala de sobra. Para él, el torneo es solo otro negocio.",
            peso = 98, velocidad = 5.8f, salto = 12.4f, fuerza = 1f, jab = "attack1", lateral = "attack1", arriba = "attack1", aereo = "attack1", smash = "attack1", especial = "shot",
            tipo = TipoEspecial.Proyectil, sonidoEsp = "sfx_disparo", durEsp = 0.4f, proyectil = "bala", pVel = 18, pVida = 0.8f, pEscala = 1.4f, pDano = 5, pKb = 3, pCrec = 0.03f, pAng = 15, pCaja = new Vector2(0.45f, 0.25f) },
        new Def { id = "Bruno", colorOnda = new Color(0.3f, 1f, 0.85f), nombre = "Bruno", titulo = "El Matón", mundo = "La Ciudad de la Niebla",
            historia = "El brazo fuerte de la banda de Vito. No le gustan las armas: prefiere arreglarlo todo a puñetazos. Es pesado y difícil de sacar del escenario.",
            peso = 118, velocidad = 5.2f, salto = 11.8f, fuerza = 1.12f, jab = "attack2", lateral = "attack1", arriba = "attack3", aereo = "attack2", smash = "attack1", especial = "attack3" },
        new Def { id = "Sal", colorOnda = new Color(0.3f, 0.9f, 1f), nombre = "Sal", titulo = "Metralla", mundo = "La Ciudad de la Niebla",
            historia = "Carga su ametralladora a todas partes. Lo que le falta de puntería lo compensa con cantidad de balas: su especial dispara una ráfaga de tres.",
            peso = 100, velocidad = 5.4f, salto = 12.2f, fuerza = 0.95f, jab = "attack1", lateral = "attack1", arriba = "attack1", aereo = "attack1", smash = "attack1", especial = "shot",
            tipo = TipoEspecial.Proyectil, sonidoEsp = "sfx_disparo", durEsp = 0.7f, proyectil = "bala", pVel = 16, pVida = 0.7f, pEscala = 1.4f, pDano = 3, pKb = 2, pCrec = 0.025f, pAng = 12, pRafaga = 3, pCaja = new Vector2(0.45f, 0.25f) },
    };

    [MenuItem("Torneo/Construir todo")]
    public static void ConstruirTodo()
    {
        s_Rep.Clear();
        if (!File.Exists(Plantilla)) { EditorUtility.DisplayDialog("Torneo", "No encuentro " + Plantilla, "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        try
        {
            EditorUtility.DisplayProgressBar("Torneo Multiverso", "Capas", 0.05f);
            AsegurarCapa(8, "Luchador");
            AsegurarCapa(9, "Escenario");
            AsegurarCapa(10, "Plataforma");
            Carpeta(Generado + "/Luchadores");
            Carpeta(Generado + "/Escenarios");
            EditorUtility.DisplayProgressBar("Torneo Multiverso", "Configurando sprites", 0.15f);
            ConfigurarSprites();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorUtility.DisplayProgressBar("Torneo Multiverso", "Luchadores", 0.5f);
            var luchadores = CrearLuchadores();
            EditorUtility.DisplayProgressBar("Torneo Multiverso", "Escenarios", 0.7f);
            var escenarios = CrearEscenarios();
            CrearCatalogo(luchadores, escenarios);
            EditorUtility.DisplayProgressBar("Torneo Multiverso", "Escenas", 0.85f);
            CrearEscena(EscenaMenu, () => new GameObject("Menu").AddComponent<MenuPrincipal>());
            CrearEscena(EscenaCombate, () => new GameObject("Combate").AddComponent<Combate>());
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(EscenaMenu, true), new EditorBuildSettingsScene(EscenaCombate, true) };
            AjustesJugador();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(EscenaMenu, OpenSceneMode.Single);
            Log("LISTO. Abre la escena 00 Menu y dale a Play.");
        }
        catch (Exception e)
        {
            Log("ERROR: " + e);
            Debug.LogException(e);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            File.WriteAllText("Torneo_construccion.txt", s_Rep.ToString());
        }
    }

    private static void Log(string t) { s_Rep.AppendLine(t); Debug.Log("Torneo: " + t); }

    private static void Carpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
        Carpeta(padre);
        AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
    }

    // ---------------- Capas ----------------

    private static void AsegurarCapa(int indice, string nombre)
    {
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var capa = tm.FindProperty("layers").GetArrayElementAtIndex(indice);
        if (capa.stringValue == nombre) return;
        if (!string.IsNullOrEmpty(capa.stringValue)) Log("AVISO: la capa " + indice + " se llamaba " + capa.stringValue);
        capa.stringValue = nombre;
        tm.ApplyModifiedProperties();
        Log("Capa " + indice + " = " + nombre);
    }

    // ---------------- Sprites ----------------

    private static void ConfigurarSprites()
    {
        int cambiados = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Arte }))
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                float ppu; SpriteAlignment al;
                if (ruta.Contains("/Luchadores/")) { ppu = PPU; al = SpriteAlignment.BottomCenter; }
                else if (ruta.Contains("/Efectos/")) { ppu = PPU; al = SpriteAlignment.Center; }
                else if (ruta.Contains("/Tiles/")) { ppu = 32f; al = SpriteAlignment.Center; }
                else if (ruta.Contains("/UI/")) { ppu = 32f; al = SpriteAlignment.Center; }
                else if (ruta.Contains("/Escenarios/")) { ppu = 100f; al = SpriteAlignment.Center; }
                else continue;
                if (ruta.EndsWith("retrato.png")) al = SpriteAlignment.Center;

                var ti = AssetImporter.GetAtPath(ruta) as TextureImporter;
                if (ti == null) continue;
                var s = new TextureImporterSettings();
                ti.ReadTextureSettings(s);
                bool igual = ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Single &&
                             Mathf.Approximately(s.spritePixelsPerUnit, ppu) && s.spriteAlignment == (int)al &&
                             ti.filterMode == FilterMode.Point && ti.textureCompression == TextureImporterCompression.Uncompressed && !ti.mipmapEnabled;
                if (igual) continue;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.ReadTextureSettings(s);
                s.spritePixelsPerUnit = ppu;
                s.spriteAlignment = (int)al;
                s.spriteMeshType = SpriteMeshType.FullRect;
                s.filterMode = FilterMode.Point;
                s.mipmapEnabled = false;
                s.alphaIsTransparency = true;
                ti.SetTextureSettings(s);
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.maxTextureSize = 2048;
                ti.SaveAndReimport();
                cambiados++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        Log("Sprites configurados ahora: " + cambiados);
    }

    private static Sprite S(string ruta)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
        if (s == null) Log("AVISO: falta el sprite " + ruta);
        return s;
    }

    private static Sprite[] Secuencia(string carpeta, string prefijo)
    {
        var lista = new List<Sprite>();
        for (int i = 0; i < 64; i++)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{carpeta}/{prefijo}_{i:00}.png");
            if (s == null) break;
            lista.Add(s);
        }
        return lista.ToArray();
    }

    // ---------------- Luchadores ----------------

    private static JTira Tira(JLuchador j, string nombre)
    {
        var t = j.tiras.FirstOrDefault(x => x.nombre == nombre) ?? j.tiras.FirstOrDefault(x => x.nombre == "attack1") ?? j.tiras[0];
        return t;
    }

    private static Ataque CrearAtaque(JLuchador j, string tira, float dur, float dano, float kb, float crec, float ang, string sonido, float fuerza, string tipoCaja)
    {
        var t = Tira(j, tira);
        var a = new Ataque
        {
            anim = t.nombre, duracion = dur,
            activoDesde = Mathf.Clamp(t.activoDesde, 0, t.n - 1), activoHasta = Mathf.Clamp(Mathf.Max(t.activoHasta, t.activoDesde), 0, t.n - 1),
            dano = dano * fuerza, baseKb = kb * fuerza, crecimiento = crec, angulo = ang, sonido = sonido,
        };
        float ancho = (j.cuerpoDer - j.cuerpoIzq) / PPU, alto = j.cuerpoAlto / PPU;
        float x0 = t.hitIzq / PPU, x1 = t.hitDer / PPU, y0 = t.hitAbajo / PPU, y1 = t.hitArriba / PPU;
        switch (tipoCaja)
        {
            case "arriba":
                a.cajaCentro = new Vector2(0.05f, alto * 0.95f);
                a.cajaTamano = new Vector2(ancho * 1.6f + 0.35f, alto * 0.75f);
                break;
            case "aereo":
                a.cajaCentro = new Vector2((x0 + x1) / 2f, alto * 0.55f);
                a.cajaTamano = new Vector2(Mathf.Max(0.6f, (x1 - x0) * 1.15f), alto * 0.85f);
                break;
            case "cuerpo":
                a.cajaCentro = new Vector2(0f, alto * 0.6f);
                a.cajaTamano = new Vector2(ancho * 1.8f + 0.2f, alto * 1.2f);
                break;
            default:
                a.cajaCentro = new Vector2((x0 + x1) / 2f, (y0 + y1) / 2f);
                a.cajaTamano = new Vector2(Mathf.Max(0.5f, (x1 - x0) * 1.12f), Mathf.Max(0.6f, (y1 - y0) * 1.05f));
                break;
        }
        return a;
    }

    private static DatosLuchador[] CrearLuchadores()
    {
        var json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/luchadores.json");
        if (json == null) throw new Exception("Falta Assets/Resources/luchadores.json");
        var datos = JsonUtility.FromJson<JDatos>(json.text);
        var lista = new List<DatosLuchador>();
        foreach (var def in Defs)
        {
            var j = datos.luchadores.FirstOrDefault(x => x.id == def.id);
            if (j == null) { Log("AVISO: no hay datos de " + def.id); continue; }
            string carpeta = Arte + "/Luchadores/" + def.id;
            var d = ScriptableObject.CreateInstance<DatosLuchador>();
            d.id = def.id; d.nombre = def.nombre; d.titulo = def.titulo; d.mundo = def.mundo; d.historia = def.historia;
            d.retrato = S(carpeta + "/retrato.png");
            d.animaciones = j.tiras.Select(t => new Animacion { nombre = t.nombre, cuadros = Secuencia(carpeta, t.nombre) }).ToArray();
            d.cuerpo = new Vector2((j.cuerpoDer - j.cuerpoIzq) / PPU * 0.75f, j.cuerpoAlto / PPU * 0.95f);
            d.peso = def.peso; d.velocidad = def.velocidad; d.velocidadAire = def.velocidad * 0.85f; d.salto = def.salto;
            d.gravedad = 33f + (def.peso - 100f) * 0.08f;
            d.caidaMax = 12.5f + (def.peso - 100f) * 0.03f;
            float f = def.fuerza;
            d.jab = CrearAtaque(j, def.jab, 0.28f, 3f, 3f, 0.03f, 35f, "sfx_golpe_debil", f, "frente");
            d.lateral = CrearAtaque(j, def.lateral, 0.38f, 7f, 5f, 0.09f, 38f, "sfx_golpe_medio", f, "frente");
            d.arriba = CrearAtaque(j, def.arriba, 0.42f, 8f, 5.5f, 0.09f, 85f, "sfx_golpe_medio", f, "arriba");
            d.aereo = CrearAtaque(j, def.aereo, 0.4f, 8f, 5f, 0.085f, 45f, "sfx_golpe_medio", f, "aereo");
            d.smash = CrearAtaque(j, def.smash, 0.55f, 15f, 8f, 0.19f, 40f, "sfx_golpe_fuerte", f, "frente");

            // Ataque en carrera: los cuadros del lateral, activo casi todo el deslizamiento, lanza hacia arriba
            d.carrera = CrearAtaque(j, def.lateral, 0.45f, 9f, 6f, 0.08f, 62f, "sfx_golpe_medio", f, "frente");
            int nCarrera = Tira(j, def.lateral).n;
            d.carrera.activoDesde = Mathf.Min(1, nCarrera - 1);
            d.carrera.activoHasta = nCarrera - 1;

            // Golpe de vuelta del contraataque: los cuadros del smash, con una caja más grande
            d.contra = CrearAtaque(j, def.smash, 0.42f, 10f, 7f, 0.13f, 38f, "sfx_golpe_fuerte", f, "frente");
            d.contra.activoDesde = 0;
            d.contra.activoHasta = Tira(j, def.smash).n - 1;
            d.contra.cajaTamano *= 1.25f;

            // Onda de energía (especial solo): se lanza con la animación del golpe rápido; el daño lo hace el proyectil
            d.onda = CrearAtaque(j, def.onda ?? def.jab, 0.5f, 8f, 5f, 0.075f, 35f, "sfx_golpe_medio", f, "frente");
            d.colorOnda = def.colorOnda;
            d.tipoEspecial = def.tipo;
            d.sonidoEspecial = def.sonidoEsp;
            if (def.tipo == TipoEspecial.Embestida)
            {
                d.especial = CrearAtaque(j, def.especial, def.durEsp, 10f, 6.5f, 0.11f, 35f, "sfx_golpe_medio", f, "frente");
                int n = Tira(j, def.especial).n;
                d.especial.activoDesde = Mathf.Min(1, n - 1);
                d.especial.activoHasta = Mathf.Max(d.especial.activoDesde, n - 2);
            }
            else
            {
                d.especial = CrearAtaque(j, def.especial, def.durEsp, def.pDano, def.pKb, def.pCrec, def.pAng, "sfx_golpe_debil", 1f, "frente");
                d.proyectil = Secuencia(Arte + "/Efectos", def.proyectil);
                d.proyectilVelocidad = def.pVel; d.proyectilVida = def.pVida; d.proyectilEscala = def.pEscala;
                d.proyectilRafaga = def.pRafaga; d.proyectilCaja = def.pCaja;
                if (d.proyectil.Length == 0) Log("AVISO: sin sprites de proyectil " + def.proyectil);
            }
            d.recuperacion = CrearAtaque(j, "jump", 0.45f, 6f, 5f, 0.06f, 80f, "sfx_golpe_medio", f, "cuerpo");
            int nSalto = Tira(j, "jump").n;
            d.recuperacion.activoDesde = Mathf.Min(1, nSalto - 1);
            d.recuperacion.activoHasta = Mathf.Max(d.recuperacion.activoDesde, nSalto / 2);

            string ruta = $"{Generado}/Luchadores/{def.id}.asset";
            AssetDatabase.DeleteAsset(ruta);
            AssetDatabase.CreateAsset(d, ruta);
            lista.Add(d);
            Log($"Luchador {def.nombre}: {d.animaciones.Length} animaciones, cuerpo {d.cuerpo}, smash caja {d.smash.cajaTamano} cuadros {d.smash.activoDesde}-{d.smash.activoHasta}");
        }
        return lista.ToArray();
    }

    // ---------------- Escenarios ----------------

    private class DefEscenario
    {
        public string nombre, homenaje, tema;
        public int fondo;
        public float ancho;
        public Vector3[] plataformas;   // x, y, ancho
    }

    private static readonly DefEscenario[] Escenarios =
    {
        new DefEscenario { nombre = "Ruinas del Coloso", homenaje = "Campo de batalla clásico: piso y tres plataformas", tema = "mina", fondo = 1, ancho = 14f,
            plataformas = new[] { new Vector3(-3.5f, 2.3f, 4f), new Vector3(3.5f, 2.3f, 4f), new Vector3(0f, 4.4f, 4f) } },
        new DefEscenario { nombre = "Salón del Dragón", homenaje = "Destino final: un piso grande y plano", tema = "fabrica", fondo = 2, ancho = 18f,
            plataformas = new Vector3[0] },
        new DefEscenario { nombre = "Selva Luciérnaga", homenaje = "Bosque de noche con una plataforma en el centro", tema = "bosque", fondo = 3, ancho = 15f,
            plataformas = new[] { new Vector3(0f, 2.6f, 5f) } },
        new DefEscenario { nombre = "Cripta Olvidada", homenaje = "Cripta antigua con dos plataformas a los lados", tema = "mina", fondo = 4, ancho = 13f,
            plataformas = new[] { new Vector3(-3.2f, 2.2f, 3.5f), new Vector3(3.2f, 2.2f, 3.5f) } },
    };

    private static SpriteRenderer Tile(Transform padre, string ruta, Vector2 pos, int orden, Color color)
    {
        var go = new GameObject("Tile");
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
        sr.sortingOrder = orden;
        sr.color = color;
        return sr;
    }

    private static EscenarioInfo[] CrearEscenarios()
    {
        int capaE = LayerMask.NameToLayer("Escenario"), capaP = LayerMask.NameToLayer("Plataforma");
        var infos = new List<EscenarioInfo>();
        foreach (var def in Escenarios)
        {
            var raiz = new GameObject(def.nombre);
            var esc = raiz.AddComponent<Escenario>();
            string tiles = Arte + "/Tiles/" + def.tema + "_";

            // Fondo grande con parallax
            var fondo = new GameObject("Fondo");
            fondo.transform.SetParent(raiz.transform, false);
            fondo.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            fondo.transform.localScale = Vector3.one * 1.9f;
            var srF = fondo.AddComponent<SpriteRenderer>();
            srF.sprite = S($"{Arte}/Escenarios/fondo_{def.fondo}.png");
            srF.sortingOrder = -100;
            fondo.AddComponent<Parallax>().factor = 0.85f;

            // Piso flotante hecho de tiles de 0.5 unidades
            var piso = new GameObject("Piso");
            piso.transform.SetParent(raiz.transform, false);
            piso.layer = capaE;
            int cols = Mathf.RoundToInt(def.ancho / 0.5f), filas = 5;
            for (int f = 0; f < filas; f++)
                for (int c = 0; c < cols; c++)
                {
                    string pieza = f == 0 ? (c == 0 ? "top_left" : c == cols - 1 ? "top_right" : "top")
                                          : (c == 0 ? "left" : c == cols - 1 ? "right" : "center");
                    float oscuro = 1f - f * 0.13f;
                    Tile(piso.transform, tiles + pieza + ".png", new Vector2(-def.ancho / 2f + 0.25f + c * 0.5f, -0.25f - f * 0.5f), 0, new Color(oscuro, oscuro, oscuro, 1f));
                }
            var bc = piso.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(def.ancho, filas * 0.5f);
            bc.offset = new Vector2(0f, -filas * 0.25f);

            // Plataformas que se atraviesan desde abajo
            foreach (var p in def.plataformas)
            {
                var pl = new GameObject("Plataforma");
                pl.transform.SetParent(raiz.transform, false);
                pl.transform.localPosition = new Vector3(p.x, p.y, 0f);
                pl.layer = capaP;
                int n = Mathf.Max(2, Mathf.RoundToInt(p.z / 0.5f));
                for (int c = 0; c < n; c++)
                {
                    string pieza = c == 0 ? "horizontal_left" : c == n - 1 ? "horizontal_right" : "horizontal_middle";
                    Tile(pl.transform, tiles + pieza + ".png", new Vector2(-p.z / 2f + 0.25f + c * 0.5f, -0.219f), 1, Color.white);
                }
                var col = pl.AddComponent<BoxCollider2D>();
                col.size = new Vector2(p.z, 0.15f);
                col.offset = new Vector2(0f, -0.075f);
                col.usedByEffector = true;
                var ef = pl.AddComponent<PlatformEffector2D>();
                ef.useOneWay = true;
                ef.surfaceArc = 170f;
                ef.useSideFriction = false;
                ef.useSideBounce = false;
            }

            esc.nombre = def.nombre;
            esc.ancho = def.ancho;
            esc.zonaMuerte = new Rect(-def.ancho / 2f - 10f, -8f, def.ancho + 20f, 22f);
            esc.zonaCamara = new Rect(-def.ancho / 2f - 6f, -4.5f, def.ancho + 12f, 16.5f);
            float a = def.ancho;
            esc.inicios = new[] { new Vector2(-a * 0.3f, 0.3f), new Vector2(a * 0.3f, 0.3f), new Vector2(-a * 0.1f, 0.3f), new Vector2(a * 0.1f, 0.3f) };
            esc.reaparicion = new Vector2(0f, 5.5f);

            var vista = srF.sprite;
            string ruta = $"{Generado}/Escenarios/{def.nombre}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
            Object.DestroyImmediate(raiz);
            infos.Add(new EscenarioInfo { nombre = def.nombre, homenaje = def.homenaje, prefab = prefab, vista = vista });
            Log("Escenario " + def.nombre + " (" + def.ancho + " de ancho, " + def.plataformas.Length + " plataformas)");
        }
        return infos.ToArray();
    }

    // ---------------- Catálogo ----------------

    private static void CrearCatalogo(DatosLuchador[] luchadores, EscenarioInfo[] escenarios)
    {
        const string ruta = "Assets/Resources/Catalogo.asset";
        var cat = AssetDatabase.LoadAssetAtPath<Catalogo>(ruta);
        if (cat == null)
        {
            cat = ScriptableObject.CreateInstance<Catalogo>();
            AssetDatabase.CreateAsset(cat, ruta);
        }
        cat.luchadores = luchadores;
        cat.escenarios = escenarios;
        cat.fuente = AssetDatabase.LoadAssetAtPath<Font>(Arte + "/Fuentes/PressStart2P.ttf");
        if (cat.fuente == null) Log("AVISO: falta la fuente PressStart2P");
        cat.escudo = S(Arte + "/UI/escudo.png");
        cat.punto = S(Arte + "/UI/punto.png");
        cat.blanco = S(Arte + "/UI/blanco.png");
        cat.chispa = S(Arte + "/UI/chispa.png");
        cat.polvo = Secuencia(Arte + "/Efectos", "polvo");
        cat.brillo = S(Arte + "/UI/brillo.png");
        cat.destello = S(Arte + "/UI/destello.png");
        cat.ondaHalo = Secuencia(Arte + "/Efectos", "onda_halo");
        cat.ondaNucleo = Secuencia(Arte + "/Efectos", "onda_nucleo");
        if (cat.ondaHalo.Length == 0 || cat.brillo == null) Log("AVISO: faltan los sprites de la onda o del brillo (corre crear_efectos.py)");
        EditorUtility.SetDirty(cat);
        Log($"Catálogo: {luchadores.Length} luchadores, {escenarios.Length} escenarios");
    }

    // ---------------- Escenas ----------------

    private static void CrearEscena(string ruta, Action contenido)
    {
        AssetDatabase.DeleteAsset(ruta);
        AssetDatabase.CopyAsset(Plantilla, ruta);
        var escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
        var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.transform.position = new Vector3(0f, 2f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.05f, 0.1f);
        }
        else Log("AVISO: la escena plantilla no tiene cámara");
        contenido();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Log("Escena " + Path.GetFileNameWithoutExtension(ruta));
    }

    private static void AjustesJugador()
    {
        PlayerSettings.companyName = "WingsOfRebel";
        PlayerSettings.productName = "Torneo Multiverso";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        Log("Ajustes de jugador: Torneo Multiverso, pantalla completa 1920x1080");
    }
}

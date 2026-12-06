using NexusPOO.Models;

namespace NexusPOO.GameEngine;

public class PuntoSpawn
{
    public string Id;
    public int Fila;
    public int Col;
    public TipoHostil Tipo;
    public PuntoSpawn(string id, int fila, int col, TipoHostil tipo) { Id = id; Fila = fila; Col = col; Tipo = tipo; }
}

/// <summary>
/// Una realidad IRIS: mapa de 30x20 casillas con los mismos símbolos de la versión de consola
/// (^ montaña, ~ agua, # bosque, - camino, ⌂ base, ◆ recurso, ⚠ anomalía, ● interés, ◉ señal activa,
/// ◇ señal, ✦ zona especial, ? desconocido, ▓ ruinas, ☢ radiación, ≈ corriente) más X = roca sólida.
/// </summary>
public class Zona
{
    public const int Alto = 20;
    public const int Ancho = 30;
    /// <summary>Tamaño de una casilla en píxeles de mundo.</summary>
    public const int Casilla = 48;
    public const int AnchoPx = Ancho * Casilla;
    public const int AltoPx = Alto * Casilla;

    public string Nombre { get; private set; }
    public string Titulo { get; private set; }
    public string Estado { get; private set; }
    public string Descripcion { get; private set; }
    public int ProbEvento { get; private set; }
    public int Cartografia { get; private set; }
    public string[] Filas { get; private set; }
    public int BaseFila { get; private set; }
    public int BaseCol { get; private set; }
    public int GuardianFila { get; private set; }
    public int GuardianCol { get; private set; }
    public List<PuntoSpawn> Spawns { get; private set; }

    private Zona() { }

    /// <summary>Copia mutable del mapa para una sesión de juego.</summary>
    public char[,] CrearMapa()
    {
        char[,] m = new char[Alto, Ancho];
        for (int f = 0; f < Alto; f++)
            for (int c = 0; c < Ancho; c++)
                m[f, c] = c < Filas[f].Length ? Filas[f][c] : '.';
        return m;
    }

    public static int CostoTerreno(char t)
    {
        if (t == '^') return 3;
        if (t == '~') return 2;
        if (t == '#') return 1;
        if (t == '≈') return 1;
        return 0;
    }

    public static string NombreTerreno(char t)
    {
        switch (t)
        {
            case '^': return "Montaña";
            case '~': return "Agua";
            case '#': return "Bosque";
            case '-': return "Camino";
            case '≈': return "Corriente";
            case '⌂': return "Base";
            case '▓': return "Estructura";
            case '☢': return "Zona peligrosa";
            case 'X': return "Roca sólida";
            default: return "Territorio";
        }
    }

    public static bool EsSolido(char t) { return t == 'X'; }

    public static Zona[] CrearTodas()
    {
        Zona[] z = new Zona[3];
        z[0] = Crear("IRIS-01", "SECTOR MONTAÑOSO", "ESTABLE", "Cordilleras de roca iónica y ríos de plasma frío. El punto de extracción está al noreste.", 18, 78, 9, 24,
            new string[] {
                "^^^^^^^^^^......####........??",
                "^^^^^◆^^^^......####........??",
                "^^^^^^^^^~~~~....##●#.......??",
                "........~~~~....####..------.?",
                ".........~~...........--⌂---.?",
                ".........~~...........--......",
                ".........~............-..⚠...?",
                ".........~............-.......",
                ".........~~~~~........-...X...",
                ".........~~~~~............X...",
                "...............✦..............",
                "..............▓▓▓.............",
                ".....XX.......▓◉▓.............",
                "..............▓▓▓.....X.......",
                "....XX................XX......",
                "....X.........................",
                "..............◇...............",
                "..........XX..................",
                "..................XX..........",
                ".............................."
            },
            new PuntoSpawn[] {
                new PuntoSpawn("IRIS-01:e0", 8, 3, TipoHostil.Sombra),
                new PuntoSpawn("IRIS-01:e1", 14, 10, TipoHostil.Devorador),
                new PuntoSpawn("IRIS-01:e2", 6, 18, TipoHostil.Dron),
                new PuntoSpawn("IRIS-01:e3", 13, 26, TipoHostil.Espectro),
                new PuntoSpawn("IRIS-01:e4", 17, 18, TipoHostil.Automata),
                new PuntoSpawn("IRIS-01:e5", 10, 7, TipoHostil.Sombra),
                new PuntoSpawn("IRIS-01:e6", 17, 5, TipoHostil.Centinela)
            });
        z[1] = Crear("IRIS-02", "SECTOR ACUÁTICO", "INESTABLE", "Mares de luz sobre un suelo que respira. Las corrientes ≈ arrastran señales extrañas.", 25, 65, 9, 16,
            new string[] {
                "~~~~~~~~~~..................??",
                "~~~~~~~~............########??",
                "~~~~~~~...^^^^..............??",
                "~~~~~.....^◆^^..............??",
                "~~~~......^^..........XX....?.",
                "~~~....---------.............?",
                "~~.........-⌂--.............?.",
                "~..........----...⚠.........?.",
                ".................-----.......?",
                "...X.................●........",
                "...X..........≈≈≈.............",
                ".............≈◉≈≈.............",
                "..............≈≈≈.......X.....",
                "........................XX....",
                "............◇.................",
                "......XX......................",
                "......X...........✦...........",
                "..............X...............",
                "..............XX..............",
                ".............................."
            },
            new PuntoSpawn[] {
                new PuntoSpawn("IRIS-02:e0", 9, 6, TipoHostil.Sombra),
                new PuntoSpawn("IRIS-02:e1", 13, 8, TipoHostil.Dron),
                new PuntoSpawn("IRIS-02:e2", 15, 20, TipoHostil.Espectro),
                new PuntoSpawn("IRIS-02:e3", 11, 24, TipoHostil.Devorador),
                new PuntoSpawn("IRIS-02:e4", 18, 10, TipoHostil.Automata),
                new PuntoSpawn("IRIS-02:e5", 4, 18, TipoHostil.Centinela),
                new PuntoSpawn("IRIS-02:e6", 17, 26, TipoHostil.Sombra),
                new PuntoSpawn("IRIS-02:e7", 9, 14, TipoHostil.Espectro)
            });
        z[2] = Crear("IRIS-03", "SECTOR ANÓMALO", "CRÍTICO", "La realidad se agrieta. Zonas ☢ y estructuras antiguas esconden secretos y peligros.", 32, 71, 9, 21,
            new string[] {
                "~~~~~~~~~~~~................??",
                "~~~~~~~~~~~....^^^^^........??",
                "~~~~~~~~...^^^^◆^^^.........??",
                "~~~~~........^^^....####....??",
                "~~~~................#●##....?.",
                "~~~....--------⌂---.####....?.",
                "~~........X......-...........?",
                "~.........X......------⚠....?.",
                "..............☢...............",
                ".............▓▓▓......X.......",
                "............▓☢▓▓......X.......",
                ".............▓▓▓..............",
                "....XX..........✦.............",
                "..............◉.....X.........",
                "....................XX..X.....",
                "...........◇............XX....",
                "......XX......................",
                "......X..........⚠............",
                "..............................",
                ".............................."
            },
            new PuntoSpawn[] {
                new PuntoSpawn("IRIS-03:e0", 4, 8, TipoHostil.Sombra),
                new PuntoSpawn("IRIS-03:e1", 8, 22, TipoHostil.Espectro),
                new PuntoSpawn("IRIS-03:e2", 13, 8, TipoHostil.Devorador),
                new PuntoSpawn("IRIS-03:e3", 16, 20, TipoHostil.Automata),
                new PuntoSpawn("IRIS-03:e4", 18, 6, TipoHostil.Dron),
                new PuntoSpawn("IRIS-03:e5", 11, 24, TipoHostil.Centinela),
                new PuntoSpawn("IRIS-03:e6", 6, 12, TipoHostil.Espectro),
                new PuntoSpawn("IRIS-03:e7", 14, 16, TipoHostil.Devorador)
            });
        return z;
    }

    private static Zona Crear(string nombre, string titulo, string estado, string desc, int prob, int carto,
                              int gFila, int gCol, string[] filas, PuntoSpawn[] spawns)
    {
        Zona z = new Zona();
        z.Nombre = nombre;
        z.Titulo = titulo;
        z.Estado = estado;
        z.Descripcion = desc;
        z.ProbEvento = prob;
        z.Cartografia = carto;
        z.Filas = filas;
        z.GuardianFila = gFila;
        z.GuardianCol = gCol;
        z.Spawns = new List<PuntoSpawn>(spawns);
        for (int f = 0; f < Alto; f++)
            for (int c = 0; c < Ancho; c++)
                if (c < filas[f].Length && filas[f][c] == '⌂') { z.BaseFila = f; z.BaseCol = c; }
        return z;
    }
}

/// <summary>Textos de ambientación reutilizados por los eventos (idénticos a la versión de consola).</summary>
public static class TextosNexus
{
    public static readonly string[] Informacion =
    {
        "Registro NEXUS-07: la anomalía no es un lugar, es una herida en la realidad.",
        "Datos recuperados: el núcleo energético se detecta como un destello ◆ en el mapa.",
        "Bitácora: el punto de extracción ⌂ es el único sector estable de la zona.",
        "Alerta: los robots activan un escudo que reduce tu daño. Un ANALIZADOR lo anula.",
        "Registro: las entidades del vacío se vuelven más violentas cuando están a punto de caer.",
        "Dato: las zonas ☢ drenan energía y estabilidad. Evítalas si estás débil.",
        "Bitácora del cadete anterior: 'si escuchas pasos donde no hay nadie, usa un escudo'.",
        "Fragmento: las montañas ^ y el agua ~ agotan tu energía al cruzarlas."
    };
}

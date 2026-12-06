using System.Text.Json;
using NexusPOO.Configuration;

namespace NexusPOO.Services;

/// <summary>Carga y guarda las preferencias en %AppData%\NexusGame\config.json.</summary>
public static class ServicioConfiguracion
{
    public static readonly Size[] Resoluciones =
    {
        new Size(1280, 720), new Size(1366, 768), new Size(1600, 900), new Size(1920, 1080)
    };

    public static ConfiguracionJuego Actual { get; private set; } = new ConfiguracionJuego();
    public static event Action Cambiada;

    private static string Carpeta
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NexusGame"); }
    }

    private static string Ruta { get { return Path.Combine(Carpeta, "config.json"); } }

    public static void Cargar()
    {
        try
        {
            if (File.Exists(Ruta))
            {
                ConfiguracionJuego c = JsonSerializer.Deserialize<ConfiguracionJuego>(File.ReadAllText(Ruta));
                if (c != null) Actual = c;
            }
        }
        catch (Exception) { Actual = new ConfiguracionJuego(); }
        Validar(Actual);
    }

    public static void Guardar()
    {
        try
        {
            Directory.CreateDirectory(Carpeta);
            JsonSerializerOptions op = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(Ruta, JsonSerializer.Serialize(Actual, op));
        }
        catch (Exception) { /* si no se puede escribir, el juego sigue funcionando con la configuración en memoria */ }
    }

    public static void Reemplazar(ConfiguracionJuego nueva)
    {
        Validar(nueva);
        Actual = nueva;
        Guardar();
        if (Cambiada != null) Cambiada();
    }

    private static void Validar(ConfiguracionJuego c)
    {
        c.VolumenGeneral = Math.Max(0, Math.Min(100, c.VolumenGeneral));
        c.VolumenMusica = Math.Max(0, Math.Min(100, c.VolumenMusica));
        c.VolumenEfectos = Math.Max(0, Math.Min(100, c.VolumenEfectos));
        c.Dificultad = Math.Max(1, Math.Min(3, c.Dificultad));
        if (c.ResolucionAncho < 800 || c.ResolucionAlto < 450) { c.ResolucionAncho = 1280; c.ResolucionAlto = 720; }
        if (c.Controles == null) c.Controles = new Dictionary<string, string>();
        if (c.UltimoPerfilNombre == null) c.UltimoPerfilNombre = "";
    }
}

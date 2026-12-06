namespace NexusPOO.Services;

/// <summary>Registro sencillo de errores inesperados en %AppData%\NexusGame\error.log.</summary>
public static class Registro
{
    public static string Ruta
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NexusGame", "error.log"); }
    }

    public static void Error(Exception ex)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Ruta));
            File.AppendAllText(Ruta, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + ex + "\r\n\r\n");
        }
        catch (Exception) { }
    }
}

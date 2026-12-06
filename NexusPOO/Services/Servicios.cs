using NexusPOO.Configuration;
using NexusPOO.Data;
using NexusPOO.Models;
using NexusPOO.Presentation;

namespace NexusPOO.Services;

/// <summary>Punto de acceso a los servicios compartidos del juego (audio, pantallas, perfil, base de datos).</summary>
public static class Servicios
{
    public static ServicioAudio Audio;
    public static GestorPantallas Pantallas;
    public static readonly EntradaTeclado Entrada = new EntradaTeclado();
    public static PerfilJugador Perfil;
    public static bool BDDisponible;
    public static string EstadoBD = "Sin comprobar";
    public static string RaizAssets = "";

    /// <summary>La ventana principal registra aquí cómo aplicar resolución/pantalla completa y cómo cerrar.</summary>
    public static Action AplicarVideo;
    public static Action CerrarJuego;

    public static ConfiguracionJuego Config { get { return ServicioConfiguracion.Actual; } }

    public static void Sfx(string nombre) { if (Audio != null) Audio.Sfx(nombre); }
    public static void Musica(string nombre, bool bucle = true) { if (Audio != null) Audio.Musica(nombre, bucle); }

    /// <summary>Comprueba la conexión con SQL Server y guarda el resultado para mostrarlo en pantalla.</summary>
    public static bool ComprobarBD()
    {
        try
        {
            string msg;
            BDDisponible = ConexionBD.Probar(out msg);
            EstadoBD = msg;
        }
        catch (Exception ex)
        {
            BDDisponible = false;
            EstadoBD = "No se pudo comprobar la conexión: " + ex.Message;
            Registro.Error(ex);
        }
        return BDDisponible;
    }

    /// <summary>Activa un perfil: sincroniza su configuración con SQL Server y registra el acceso.</summary>
    public static void ActivarPerfil(PerfilJugador p)
    {
        Perfil = p;
        ConfiguracionJuego c = Config.Clonar();
        c.UltimoPerfilId = p.Id;
        c.UltimoPerfilNombre = p.Nombre;
        try
        {
            RepositorioJugadores.RegistrarAcceso(p.Id);
            ConfiguracionJuego guardada = RepositorioConfiguracion.Cargar(p.Id);
            if (guardada != null)
            {
                // La configuración del perfil manda; conservamos los datos locales
                guardada.UltimoPerfilId = p.Id;
                guardada.UltimoPerfilNombre = p.Nombre;
                guardada.TutorialVisto = c.TutorialVisto;
                c = guardada;
            }
            else RepositorioConfiguracion.Guardar(p.Id, c);
        }
        catch (ErrorBaseDatos) { }
        ServicioConfiguracion.Reemplazar(c);
        if (AplicarVideo != null) AplicarVideo();
    }

    public static void GuardarConfiguracion(ConfiguracionJuego c)
    {
        ServicioConfiguracion.Reemplazar(c);
        if (Perfil != null && BDDisponible)
        {
            try { RepositorioConfiguracion.Guardar(Perfil.Id, c); }
            catch (ErrorBaseDatos) { }
        }
    }
}

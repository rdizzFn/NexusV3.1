using NexusPOO.Data;
using NexusPOO.GameEngine;
using NexusPOO.Models;

namespace NexusPOO.Services;

/// <summary>Capa que une el motor del juego con SQL Server: crear, guardar y cargar partidas.</summary>
public static class ServicioGuardado
{
    public static bool PuedeGuardar
    {
        get { return Servicios.Perfil != null && Servicios.BDDisponible; }
    }

    /// <summary>Crea la partida en la base de datos justo después de elegir el explorador.</summary>
    public static bool Crear(Nexus n, double posX, double posY, out string mensaje)
    {
        if (!PuedeGuardar)
        {
            mensaje = "Sin conexión con SQL Server: la partida no se podrá guardar. " + Servicios.EstadoBD;
            return false;
        }
        try
        {
            n.JugadorId = Servicios.Perfil.Id;
            DatosPartida d = n.Exportar(posX, posY);
            n.PartidaId = RepositorioPartidas.Crear(d);
            n.CambiosSinGuardar = false;
            mensaje = "Partida creada.";
            return true;
        }
        catch (ErrorBaseDatos ex)
        {
            mensaje = ex.Message;
            return false;
        }
    }

    /// <summary>Guarda el estado actual (actualiza la fila existente en SQL Server).</summary>
    public static bool Guardar(Nexus n, MundoJuego mundo, out string mensaje)
    {
        if (!PuedeGuardar)
        {
            mensaje = "No hay conexión con SQL Server. " + Servicios.EstadoBD;
            return false;
        }
        try
        {
            n.JugadorId = Servicios.Perfil.Id;
            DatosPartida d = n.Exportar(mundo.Jugador.X, mundo.Jugador.Y);
            RepositorioPartidas.Guardar(d);
            n.PartidaId = d.PartidaId;
            foreach (string codigo in n.LogrosPerfil) RepositorioLogros.Desbloquear(Servicios.Perfil.Id, codigo);
            n.CambiosSinGuardar = false;
            mensaje = "Partida guardada correctamente.";
            return true;
        }
        catch (ErrorBaseDatos ex)
        {
            mensaje = ex.Message;
            return false;
        }
    }

    /// <summary>Carga una partida y reconstruye la sesión de juego.</summary>
    public static Nexus Cargar(int partidaId, out DatosPartida datos, out string mensaje)
    {
        datos = null;
        try
        {
            datos = RepositorioPartidas.Cargar(partidaId);
            Nexus n = Nexus.Desde(datos);
            if (Servicios.Perfil != null)
            {
                foreach (string c in RepositorioLogros.CodigosDesbloqueados(Servicios.Perfil.Id)) n.LogrosPerfil.Add(c);
            }
            mensaje = "Partida cargada.";
            return n;
        }
        catch (ErrorBaseDatos ex)
        {
            mensaje = ex.Message;
            return null;
        }
    }

    /// <summary>Registra un logro nuevo de inmediato (si hay conexión).</summary>
    public static void RegistrarLogro(string codigo)
    {
        if (!PuedeGuardar) return;
        try { RepositorioLogros.Desbloquear(Servicios.Perfil.Id, codigo); }
        catch (ErrorBaseDatos) { }
    }
}

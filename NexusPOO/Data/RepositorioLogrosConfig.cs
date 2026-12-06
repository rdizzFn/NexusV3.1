using System.Text.Json;
using Microsoft.Data.SqlClient;
using NexusPOO.Configuration;
using NexusPOO.Models;

namespace NexusPOO.Data;

/// <summary>Logros desbloqueados por perfil (tablas Logros y LogrosJugador).</summary>
public static class RepositorioLogros
{
    public static List<DatosLogro> Listar(int jugadorId)
    {
        List<DatosLogro> lista = new List<DatosLogro>();
        try
        {
            using (SqlConnection cn = ConexionBD.Abrir())
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT l.LogroId, l.Codigo, l.Nombre, l.Descripcion, l.Puntos, lj.FechaDesbloqueo
                  FROM dbo.Logros l
                  LEFT JOIN dbo.LogrosJugador lj ON lj.LogroId = l.LogroId AND lj.JugadorId = @j
                  ORDER BY l.LogroId", cn))
            {
                cmd.Parameters.AddWithValue("@j", jugadorId);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        DatosLogro d = new DatosLogro();
                        d.LogroId = r.GetInt32(0);
                        d.Codigo = r.GetString(1);
                        d.Nombre = r.GetString(2);
                        d.Descripcion = r.GetString(3);
                        d.Puntos = r.GetInt32(4);
                        d.Desbloqueado = !r.IsDBNull(5);
                        d.Fecha = r.IsDBNull(5) ? (DateTime?)null : r.GetDateTime(5);
                        lista.Add(d);
                    }
                }
            }
        }
        catch (SqlException ex) { throw new ErrorBaseDatos(ConexionBD.Traducir(ex), ex); }
        return lista;
    }

    public static HashSet<string> CodigosDesbloqueados(int jugadorId)
    {
        HashSet<string> s = new HashSet<string>();
        foreach (DatosLogro d in Listar(jugadorId)) if (d.Desbloqueado) s.Add(d.Codigo);
        return s;
    }

    /// <summary>Registra el logro si todavía no estaba registrado (idempotente).</summary>
    public static void Desbloquear(int jugadorId, string codigo)
    {
        try
        {
            using (SqlConnection cn = ConexionBD.Abrir())
            using (SqlCommand cmd = new SqlCommand(
                @"INSERT INTO dbo.LogrosJugador (JugadorId, LogroId)
                  SELECT @j, l.LogroId FROM dbo.Logros l
                  WHERE l.Codigo = @c AND NOT EXISTS (SELECT 1 FROM dbo.LogrosJugador x WHERE x.JugadorId = @j AND x.LogroId = l.LogroId)", cn))
            {
                cmd.Parameters.AddWithValue("@j", jugadorId);
                cmd.Parameters.AddWithValue("@c", codigo);
                cmd.ExecuteNonQuery();
            }
        }
        catch (SqlException ex) { throw new ErrorBaseDatos(ConexionBD.Traducir(ex), ex); }
    }
}

/// <summary>Configuración del jugador guardada en SQL Server (tabla ConfiguracionJugador).</summary>
public static class RepositorioConfiguracion
{
    public static ConfiguracionJuego Cargar(int jugadorId)
    {
        try
        {
            using (SqlConnection cn = ConexionBD.Abrir())
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT VolumenGeneral, VolumenMusica, VolumenEfectos, ResolucionAncho, ResolucionAlto,
                         PantallaCompleta, DificultadId, ControlesJson
                  FROM dbo.ConfiguracionJugador WHERE JugadorId = @j", cn))
            {
                cmd.Parameters.AddWithValue("@j", jugadorId);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return null;
                    ConfiguracionJuego c = new ConfiguracionJuego();
                    c.VolumenGeneral = r.GetInt32(0);
                    c.VolumenMusica = r.GetInt32(1);
                    c.VolumenEfectos = r.GetInt32(2);
                    c.ResolucionAncho = r.GetInt32(3);
                    c.ResolucionAlto = r.GetInt32(4);
                    c.PantallaCompleta = r.GetBoolean(5);
                    c.Dificultad = Convert.ToInt32(r[6]);
                    if (!r.IsDBNull(7))
                    {
                        try
                        {
                            Dictionary<string, string> d = JsonSerializer.Deserialize<Dictionary<string, string>>(r.GetString(7));
                            if (d != null) c.Controles = d;
                        }
                        catch (JsonException) { }
                    }
                    return c;
                }
            }
        }
        catch (SqlException ex) { throw new ErrorBaseDatos(ConexionBD.Traducir(ex), ex); }
    }

    public static void Guardar(int jugadorId, ConfiguracionJuego c)
    {
        try
        {
            using (SqlConnection cn = ConexionBD.Abrir())
            using (SqlCommand cmd = new SqlCommand(
                @"IF EXISTS (SELECT 1 FROM dbo.ConfiguracionJugador WHERE JugadorId = @j)
                    UPDATE dbo.ConfiguracionJugador SET VolumenGeneral=@vg, VolumenMusica=@vm, VolumenEfectos=@ve, ResolucionAncho=@ra,
                           ResolucionAlto=@rh, PantallaCompleta=@pc, DificultadId=@d, ControlesJson=@cj, FechaModificacion=SYSDATETIME()
                    WHERE JugadorId=@j
                  ELSE
                    INSERT INTO dbo.ConfiguracionJugador (JugadorId, VolumenGeneral, VolumenMusica, VolumenEfectos, ResolucionAncho,
                           ResolucionAlto, PantallaCompleta, DificultadId, ControlesJson)
                    VALUES (@j, @vg, @vm, @ve, @ra, @rh, @pc, @d, @cj)", cn))
            {
                cmd.Parameters.AddWithValue("@j", jugadorId);
                cmd.Parameters.AddWithValue("@vg", c.VolumenGeneral);
                cmd.Parameters.AddWithValue("@vm", c.VolumenMusica);
                cmd.Parameters.AddWithValue("@ve", c.VolumenEfectos);
                cmd.Parameters.AddWithValue("@ra", c.ResolucionAncho);
                cmd.Parameters.AddWithValue("@rh", c.ResolucionAlto);
                cmd.Parameters.AddWithValue("@pc", c.PantallaCompleta);
                cmd.Parameters.AddWithValue("@d", (byte)Math.Max(1, Math.Min(3, c.Dificultad)));
                cmd.Parameters.AddWithValue("@cj", JsonSerializer.Serialize(c.Controles ?? new Dictionary<string, string>()));
                cmd.ExecuteNonQuery();
            }
        }
        catch (SqlException ex) { throw new ErrorBaseDatos(ConexionBD.Traducir(ex), ex); }
    }
}

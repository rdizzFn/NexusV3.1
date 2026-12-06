using Microsoft.Data.SqlClient;
using NexusPOO.Models;

namespace NexusPOO.Data;

/// <summary>Perfiles de jugador (tabla Jugadores).</summary>
public static class RepositorioJugadores
{
    public static List<PerfilJugador> Listar()
    {
        List<PerfilJugador> lista = new List<PerfilJugador>();
        try
        {
            using (SqlConnection cn = ConexionBD.Abrir())
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT j.JugadorId, j.Nombre, j.FechaCreacion, j.UltimoAcceso,
                         (SELECT COUNT(*) FROM dbo.Partidas p WHERE p.JugadorId = j.JugadorId) AS Partidas
                  FROM dbo.Jugadores j ORDER BY ISNULL(j.UltimoAcceso, j.FechaCreacion) DESC", cn))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                while (r.Read()) lista.Add(Leer(r));
            }
        }
        catch (SqlException ex) { throw new ErrorBaseDatos(ConexionBD.Traducir(ex), ex); }
        return lista;
    }

    public static PerfilJugador Obtener(int id)
    {
        try
        {
            using (SqlConnection cn = ConexionBD.Abrir())
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT j.JugadorId, j.Nombre, j.FechaCreacion, j.UltimoAcceso,
                         (SELECT COUNT(*) FROM dbo.Partidas p WHERE p.JugadorId = j.JugadorId) AS Partidas
                  FROM dbo.Jugadores j WHERE j.JugadorId = @id", cn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using (SqlDataReader r = cmd.ExecuteReader())
                    return r.Read() ? Leer(r) : null;
            }
        }
        catch (SqlException ex) { throw new ErrorBaseDatos(ConexionBD.Traducir(ex), ex); }
    }

    /// <summary>Crea un perfil nuevo. Falla con un mensaje claro si el nombre ya existe.</summary>
    public static PerfilJugador Crear(string nombre)
    {
        try
        {
            using (SqlConnection cn = ConexionBD.Abrir())
            {
                using (SqlCommand existe = new SqlCommand("SELECT COUNT(*) FROM dbo.Jugadores WHERE Nombre = @n", cn))
                {
                    existe.Parameters.AddWithValue("@n", nombre);
                    if (Convert.ToInt32(existe.ExecuteScalar()) > 0)
                        throw new ErrorBaseDatos("Ya existe un jugador llamado \"" + nombre + "\".");
                }
                using (SqlCommand cmd = new SqlCommand(
                    "INSERT INTO dbo.Jugadores (Nombre, UltimoAcceso) OUTPUT INSERTED.JugadorId VALUES (@n, SYSDATETIME())", cn))
                {
                    cmd.Parameters.AddWithValue("@n", nombre);
                    int id = Convert.ToInt32(cmd.ExecuteScalar());
                    return new PerfilJugador { Id = id, Nombre = nombre, FechaCreacion = DateTime.Now, UltimoAcceso = DateTime.Now };
                }
            }
        }
        catch (SqlException ex) { throw new ErrorBaseDatos(ConexionBD.Traducir(ex), ex); }
    }

    public static void RegistrarAcceso(int id)
    {
        try
        {
            using (SqlConnection cn = ConexionBD.Abrir())
            using (SqlCommand cmd = new SqlCommand("UPDATE dbo.Jugadores SET UltimoAcceso = SYSDATETIME() WHERE JugadorId = @id", cn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
        }
        catch (SqlException ex) { throw new ErrorBaseDatos(ConexionBD.Traducir(ex), ex); }
    }

    public static void Eliminar(int id)
    {
        try
        {
            using (SqlConnection cn = ConexionBD.Abrir())
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Jugadores WHERE JugadorId = @id", cn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
        }
        catch (SqlException ex) { throw new ErrorBaseDatos(ConexionBD.Traducir(ex), ex); }
    }

    private static PerfilJugador Leer(SqlDataReader r)
    {
        PerfilJugador p = new PerfilJugador();
        p.Id = r.GetInt32(0);
        p.Nombre = r.GetString(1);
        p.FechaCreacion = r.GetDateTime(2);
        p.UltimoAcceso = r.IsDBNull(3) ? (DateTime?)null : r.GetDateTime(3);
        p.CantidadPartidas = r.GetInt32(4);
        return p;
    }
}

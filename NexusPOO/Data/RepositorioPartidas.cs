using Microsoft.Data.SqlClient;
using NexusPOO.Models;

namespace NexusPOO.Data;

/// <summary>
/// Guardado y carga de partidas en SQL Server (consultas parametrizadas + transacción).
/// Una partida ocupa: Partidas, InventarioPartida, MisionesPartida, ObjetivosPartida, EstadoZonas y EstadisticasPartida.
/// </summary>
public static class RepositorioPartidas
{
    private const string ColumnasCabecera =
        "JugadorId, NombrePartida, ExploradorId, DificultadId, NombreCadete, Edad, RealidadOrigen, Nivel, Experiencia, " +
        "Energia, EnergiaMaxima, Estabilidad, Escudo, CargasModulo, Anomalias, ResonanciaActivada, GuardianActivado, " +
        "GuardianDerrotado, ZonaGuardian, ZonaActual, PosX, PosY, CheckpointZona, CheckpointX, CheckpointY, TiempoJugadoSeg, Estado";

    private const string ValoresCabecera =
        "@JugadorId, @NombrePartida, @ExploradorId, @DificultadId, @NombreCadete, @Edad, @RealidadOrigen, @Nivel, @Experiencia, " +
        "@Energia, @EnergiaMaxima, @Estabilidad, @Escudo, @CargasModulo, @Anomalias, @ResonanciaActivada, @GuardianActivado, " +
        "@GuardianDerrotado, @ZonaGuardian, @ZonaActual, @PosX, @PosY, @CheckpointZona, @CheckpointX, @CheckpointY, @TiempoJugadoSeg, @Estado";

    private static void ParametrosCabecera(SqlCommand cmd, DatosPartida d)
    {
        SqlParameterCollection p = cmd.Parameters;
        p.AddWithValue("@JugadorId", d.JugadorId);
        p.AddWithValue("@NombrePartida", d.NombrePartida);
        p.AddWithValue("@ExploradorId", (byte)d.ExploradorId);
        p.AddWithValue("@DificultadId", (byte)d.DificultadId);
        p.AddWithValue("@NombreCadete", d.NombreCadete);
        p.AddWithValue("@Edad", d.Edad);
        p.AddWithValue("@RealidadOrigen", d.Realidad);
        p.AddWithValue("@Nivel", d.Nivel);
        p.AddWithValue("@Experiencia", d.Experiencia);
        p.AddWithValue("@Energia", d.Energia);
        p.AddWithValue("@EnergiaMaxima", d.EnergiaMaxima);
        p.AddWithValue("@Estabilidad", d.Estabilidad);
        p.AddWithValue("@Escudo", d.Escudo);
        p.AddWithValue("@CargasModulo", d.CargasModulo);
        p.AddWithValue("@Anomalias", d.Anomalias);
        p.AddWithValue("@ResonanciaActivada", d.ResonanciaActivada);
        p.AddWithValue("@GuardianActivado", d.GuardianActivado);
        p.AddWithValue("@GuardianDerrotado", d.GuardianDerrotado);
        p.AddWithValue("@ZonaGuardian", string.IsNullOrEmpty(d.ZonaGuardian) ? (object)DBNull.Value : d.ZonaGuardian);
        p.AddWithValue("@ZonaActual", d.ZonaActual);
        p.AddWithValue("@PosX", d.PosX);
        p.AddWithValue("@PosY", d.PosY);
        p.AddWithValue("@CheckpointZona", d.CheckpointZona);
        p.AddWithValue("@CheckpointX", d.CheckpointX);
        p.AddWithValue("@CheckpointY", d.CheckpointY);
        p.AddWithValue("@TiempoJugadoSeg", d.TiempoJugadoSeg);
        p.AddWithValue("@Estado", d.Estado);
    }

    /// <summary>Inserta una partida nueva y devuelve su identificador.</summary>
    public static int Crear(DatosPartida d)
    {
        try
        {
            using (SqlConnection cn = ConexionBD.Abrir())
            using (SqlTransaction tx = cn.BeginTransaction())
            {
                try
                {
                    int id;
                    using (SqlCommand cmd = new SqlCommand(
                        "INSERT INTO dbo.Partidas (" + ColumnasCabecera + ") OUTPUT INSERTED.PartidaId VALUES (" + ValoresCabecera + ")", cn, tx))
                    {
                        ParametrosCabecera(cmd, d);
                        id = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    d.PartidaId = id;
                    EscribirHijos(cn, tx, d);
                    tx.Commit();
                    return id;
                }
                catch { tx.Rollback(); throw; }
            }
        }
        catch (SqlException ex) { throw new ErrorBaseDatos(ConexionBD.Traducir(ex), ex); }
    }

    /// <summary>Actualiza una partida existente (o la crea si todavía no tiene identificador).</summary>
    public static void Guardar(DatosPartida d)
    {
        if (d.PartidaId <= 0) { Crear(d); return; }
        try
        {
            using (SqlConnection cn = ConexionBD.Abrir())
            using (SqlTransaction tx = cn.BeginTransaction())
            {
                try
                {
                    string set = "JugadorId=@JugadorId, NombrePartida=@NombrePartida, ExploradorId=@ExploradorId, DificultadId=@DificultadId, " +
                        "NombreCadete=@NombreCadete, Edad=@Edad, RealidadOrigen=@RealidadOrigen, Nivel=@Nivel, Experiencia=@Experiencia, " +
                        "Energia=@Energia, EnergiaMaxima=@EnergiaMaxima, Estabilidad=@Estabilidad, Escudo=@Escudo, CargasModulo=@CargasModulo, " +
                        "Anomalias=@Anomalias, ResonanciaActivada=@ResonanciaActivada, GuardianActivado=@GuardianActivado, " +
                        "GuardianDerrotado=@GuardianDerrotado, ZonaGuardian=@ZonaGuardian, ZonaActual=@ZonaActual, PosX=@PosX, PosY=@PosY, " +
                        "CheckpointZona=@CheckpointZona, CheckpointX=@CheckpointX, CheckpointY=@CheckpointY, TiempoJugadoSeg=@TiempoJugadoSeg, " +
                        "Estado=@Estado, FechaModificacion=SYSDATETIME()";
                    using (SqlCommand cmd = new SqlCommand("UPDATE dbo.Partidas SET " + set + " WHERE PartidaId=@PartidaId", cn, tx))
                    {
                        ParametrosCabecera(cmd, d);
                        cmd.Parameters.AddWithValue("@PartidaId", d.PartidaId);
                        if (cmd.ExecuteNonQuery() == 0)
                            throw new ErrorBaseDatos("La partida ya no existe en la base de datos (¿fue eliminada?).");
                    }
                    BorrarHijos(cn, tx, d.PartidaId);
                    EscribirHijos(cn, tx, d);
                    tx.Commit();
                }
                catch { tx.Rollback(); throw; }
            }
        }
        catch (SqlException ex) { throw new ErrorBaseDatos(ConexionBD.Traducir(ex), ex); }
    }

    private static void BorrarHijos(SqlConnection cn, SqlTransaction tx, int id)
    {
        string[] tablas = { "InventarioPartida", "MisionesPartida", "EstadoZonas", "EstadisticasPartida" };
        foreach (string t in tablas)
        {
            // MisionesPartida elimina en cascada ObjetivosPartida
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo." + t + " WHERE PartidaId = @id", cn, tx))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
        }
    }

    private static void EscribirHijos(SqlConnection cn, SqlTransaction tx, DatosPartida d)
    {
        // Inventario
        using (SqlCommand cmd = new SqlCommand("INSERT INTO dbo.InventarioPartida (PartidaId, Slot, TipoObjeto) VALUES (@p, @s, @t)", cn, tx))
        {
            cmd.Parameters.Add("@p", System.Data.SqlDbType.Int);
            cmd.Parameters.Add("@s", System.Data.SqlDbType.Int);
            cmd.Parameters.Add("@t", System.Data.SqlDbType.NVarChar, 30);
            for (int i = 0; i < d.Inventario.Count; i++)
            {
                cmd.Parameters["@p"].Value = d.PartidaId;
                cmd.Parameters["@s"].Value = i;
                cmd.Parameters["@t"].Value = d.Inventario[i];
                cmd.ExecuteNonQuery();
            }
        }
        // Misiones
        using (SqlCommand cmd = new SqlCommand("INSERT INTO dbo.MisionesPartida (PartidaId, CodigoMision, RecompensaEntregada) VALUES (@p, @m, @r)", cn, tx))
        {
            cmd.Parameters.Add("@p", System.Data.SqlDbType.Int);
            cmd.Parameters.Add("@m", System.Data.SqlDbType.NVarChar, 30);
            cmd.Parameters.Add("@r", System.Data.SqlDbType.Bit);
            foreach (DatosMision m in d.Misiones)
            {
                cmd.Parameters["@p"].Value = d.PartidaId;
                cmd.Parameters["@m"].Value = m.CodigoMision;
                cmd.Parameters["@r"].Value = m.RecompensaEntregada;
                cmd.ExecuteNonQuery();
            }
        }
        // Objetivos
        using (SqlCommand cmd = new SqlCommand(
            "INSERT INTO dbo.ObjetivosPartida (PartidaId, CodigoMision, CodigoObjetivo, Progreso, Completado) VALUES (@p, @m, @o, @g, @c)", cn, tx))
        {
            cmd.Parameters.Add("@p", System.Data.SqlDbType.Int);
            cmd.Parameters.Add("@m", System.Data.SqlDbType.NVarChar, 30);
            cmd.Parameters.Add("@o", System.Data.SqlDbType.NVarChar, 30);
            cmd.Parameters.Add("@g", System.Data.SqlDbType.Int);
            cmd.Parameters.Add("@c", System.Data.SqlDbType.Bit);
            foreach (DatosObjetivo o in d.Objetivos)
            {
                cmd.Parameters["@p"].Value = d.PartidaId;
                cmd.Parameters["@m"].Value = o.CodigoMision;
                cmd.Parameters["@o"].Value = o.CodigoObjetivo;
                cmd.Parameters["@g"].Value = o.Progreso;
                cmd.Parameters["@c"].Value = o.Completado;
                cmd.ExecuteNonQuery();
            }
        }
        // Estado del mundo
        using (SqlCommand cmd = new SqlCommand("INSERT INTO dbo.EstadoZonas (PartidaId, Zona, Clave) VALUES (@p, @z, @k)", cn, tx))
        {
            cmd.Parameters.Add("@p", System.Data.SqlDbType.Int);
            cmd.Parameters.Add("@z", System.Data.SqlDbType.NVarChar, 10);
            cmd.Parameters.Add("@k", System.Data.SqlDbType.NVarChar, 40);
            foreach (DatosEstadoZona z in d.EstadoZonas)
            {
                cmd.Parameters["@p"].Value = d.PartidaId;
                cmd.Parameters["@z"].Value = z.Zona;
                cmd.Parameters["@k"].Value = z.Clave;
                cmd.ExecuteNonQuery();
            }
        }
        // Estadísticas
        using (SqlCommand cmd = new SqlCommand(
            @"INSERT INTO dbo.EstadisticasPartida (PartidaId, EntidadesDerrotadas, JefesDerrotados, DanoCausado, DanoRecibido,
                  ObjetosRecogidos, ObjetosUsados, AnomaliasAnalizadas, Muertes, ZonasVisitadas)
              VALUES (@p, @ed, @jd, @dc, @dr, @or, @ou, @aa, @mu, @zv)", cn, tx))
        {
            DatosEstadisticas e = d.Estadisticas ?? new DatosEstadisticas();
            cmd.Parameters.AddWithValue("@p", d.PartidaId);
            cmd.Parameters.AddWithValue("@ed", e.EntidadesDerrotadas);
            cmd.Parameters.AddWithValue("@jd", e.JefesDerrotados);
            cmd.Parameters.AddWithValue("@dc", e.DanoCausado);
            cmd.Parameters.AddWithValue("@dr", e.DanoRecibido);
            cmd.Parameters.AddWithValue("@or", e.ObjetosRecogidos);
            cmd.Parameters.AddWithValue("@ou", e.ObjetosUsados);
            cmd.Parameters.AddWithValue("@aa", e.AnomaliasAnalizadas);
            cmd.Parameters.AddWithValue("@mu", e.Muertes);
            cmd.Parameters.AddWithValue("@zv", e.ZonasVisitadas);
            cmd.ExecuteNonQuery();
        }
    }

    /// <summary>Recupera todo el estado de una partida.</summary>
    public static DatosPartida Cargar(int partidaId)
    {
        try
        {
            using (SqlConnection cn = ConexionBD.Abrir())
            {
                DatosPartida d = new DatosPartida();
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT PartidaId, " + ColumnasCabecera + ", FechaCreacion, FechaModificacion FROM dbo.Partidas WHERE PartidaId = @id", cn))
                {
                    cmd.Parameters.AddWithValue("@id", partidaId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) throw new ErrorBaseDatos("La partida seleccionada ya no existe.");
                        d.PartidaId = Convert.ToInt32(r["PartidaId"]);
                        d.JugadorId = Convert.ToInt32(r["JugadorId"]);
                        d.NombrePartida = Convert.ToString(r["NombrePartida"]);
                        d.ExploradorId = Convert.ToInt32(r["ExploradorId"]);
                        d.DificultadId = Convert.ToInt32(r["DificultadId"]);
                        d.NombreCadete = Convert.ToString(r["NombreCadete"]);
                        d.Edad = Convert.ToInt32(r["Edad"]);
                        d.Realidad = Convert.ToString(r["RealidadOrigen"]);
                        d.Nivel = Convert.ToInt32(r["Nivel"]);
                        d.Experiencia = Convert.ToInt32(r["Experiencia"]);
                        d.Energia = Convert.ToDouble(r["Energia"]);
                        d.EnergiaMaxima = Convert.ToDouble(r["EnergiaMaxima"]);
                        d.Estabilidad = Convert.ToDouble(r["Estabilidad"]);
                        d.Escudo = Convert.ToDouble(r["Escudo"]);
                        d.CargasModulo = Convert.ToInt32(r["CargasModulo"]);
                        d.Anomalias = Convert.ToInt32(r["Anomalias"]);
                        d.ResonanciaActivada = Convert.ToBoolean(r["ResonanciaActivada"]);
                        d.GuardianActivado = Convert.ToBoolean(r["GuardianActivado"]);
                        d.GuardianDerrotado = Convert.ToBoolean(r["GuardianDerrotado"]);
                        d.ZonaGuardian = r["ZonaGuardian"] == DBNull.Value ? "" : Convert.ToString(r["ZonaGuardian"]);
                        d.ZonaActual = Convert.ToString(r["ZonaActual"]);
                        d.PosX = Convert.ToDouble(r["PosX"]);
                        d.PosY = Convert.ToDouble(r["PosY"]);
                        d.CheckpointZona = Convert.ToString(r["CheckpointZona"]);
                        d.CheckpointX = Convert.ToDouble(r["CheckpointX"]);
                        d.CheckpointY = Convert.ToDouble(r["CheckpointY"]);
                        d.TiempoJugadoSeg = Convert.ToInt32(r["TiempoJugadoSeg"]);
                        d.Estado = Convert.ToString(r["Estado"]);
                        d.FechaCreacion = Convert.ToDateTime(r["FechaCreacion"]);
                        d.FechaModificacion = Convert.ToDateTime(r["FechaModificacion"]);
                    }
                }
                using (SqlCommand cmd = new SqlCommand("SELECT TipoObjeto FROM dbo.InventarioPartida WHERE PartidaId = @id ORDER BY Slot", cn))
                {
                    cmd.Parameters.AddWithValue("@id", partidaId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                        while (r.Read()) d.Inventario.Add(r.GetString(0));
                }
                using (SqlCommand cmd = new SqlCommand("SELECT CodigoMision, RecompensaEntregada FROM dbo.MisionesPartida WHERE PartidaId = @id", cn))
                {
                    cmd.Parameters.AddWithValue("@id", partidaId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                        while (r.Read()) d.Misiones.Add(new DatosMision { CodigoMision = r.GetString(0), RecompensaEntregada = r.GetBoolean(1) });
                }
                using (SqlCommand cmd = new SqlCommand("SELECT CodigoMision, CodigoObjetivo, Progreso, Completado FROM dbo.ObjetivosPartida WHERE PartidaId = @id", cn))
                {
                    cmd.Parameters.AddWithValue("@id", partidaId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                        while (r.Read())
                            d.Objetivos.Add(new DatosObjetivo { CodigoMision = r.GetString(0), CodigoObjetivo = r.GetString(1), Progreso = r.GetInt32(2), Completado = r.GetBoolean(3) });
                }
                using (SqlCommand cmd = new SqlCommand("SELECT Zona, Clave FROM dbo.EstadoZonas WHERE PartidaId = @id", cn))
                {
                    cmd.Parameters.AddWithValue("@id", partidaId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                        while (r.Read()) d.EstadoZonas.Add(new DatosEstadoZona { Zona = r.GetString(0), Clave = r.GetString(1) });
                }
                using (SqlCommand cmd = new SqlCommand(
                    @"SELECT EntidadesDerrotadas, JefesDerrotados, DanoCausado, DanoRecibido, ObjetosRecogidos, ObjetosUsados,
                             AnomaliasAnalizadas, Muertes, ZonasVisitadas FROM dbo.EstadisticasPartida WHERE PartidaId = @id", cn))
                {
                    cmd.Parameters.AddWithValue("@id", partidaId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            d.Estadisticas.EntidadesDerrotadas = r.GetInt32(0);
                            d.Estadisticas.JefesDerrotados = r.GetInt32(1);
                            d.Estadisticas.DanoCausado = r.GetDouble(2);
                            d.Estadisticas.DanoRecibido = r.GetDouble(3);
                            d.Estadisticas.ObjetosRecogidos = r.GetInt32(4);
                            d.Estadisticas.ObjetosUsados = r.GetInt32(5);
                            d.Estadisticas.AnomaliasAnalizadas = r.GetInt32(6);
                            d.Estadisticas.Muertes = r.GetInt32(7);
                            d.Estadisticas.ZonasVisitadas = r.GetInt32(8);
                        }
                    }
                }
                return d;
            }
        }
        catch (SqlException ex) { throw new ErrorBaseDatos(ConexionBD.Traducir(ex), ex); }
    }

    public static List<ResumenPartida> Listar(int jugadorId)
    {
        List<ResumenPartida> lista = new List<ResumenPartida>();
        try
        {
            using (SqlConnection cn = ConexionBD.Abrir())
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT p.PartidaId, p.NombrePartida, p.NombreCadete, e.Nombre AS Explorador, d.Nombre AS Dificultad,
                         p.Nivel, p.Experiencia, p.ZonaActual, p.TiempoJugadoSeg, p.Estado, p.FechaModificacion
                  FROM dbo.Partidas p
                  INNER JOIN dbo.Exploradores e ON e.ExploradorId = p.ExploradorId
                  INNER JOIN dbo.Dificultades d ON d.DificultadId = p.DificultadId
                  WHERE p.JugadorId = @j
                  ORDER BY p.FechaModificacion DESC", cn))
            {
                cmd.Parameters.AddWithValue("@j", jugadorId);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        ResumenPartida s = new ResumenPartida();
                        s.PartidaId = r.GetInt32(0);
                        s.NombrePartida = r.GetString(1);
                        s.NombreCadete = r.GetString(2);
                        s.Explorador = r.GetString(3);
                        s.Dificultad = r.GetString(4);
                        s.Nivel = r.GetInt32(5);
                        s.Experiencia = r.GetInt32(6);
                        s.Zona = r.GetString(7);
                        s.TiempoJugadoSeg = r.GetInt32(8);
                        s.Estado = r.GetString(9);
                        s.FechaModificacion = r.GetDateTime(10);
                        lista.Add(s);
                    }
                }
            }
        }
        catch (SqlException ex) { throw new ErrorBaseDatos(ConexionBD.Traducir(ex), ex); }
        return lista;
    }

    /// <summary>Identificador de la partida modificada más recientemente (para "Continuar"). 0 si no hay ninguna.</summary>
    public static int UltimaPartida(int jugadorId)
    {
        try
        {
            using (SqlConnection cn = ConexionBD.Abrir())
            using (SqlCommand cmd = new SqlCommand(
                "SELECT TOP 1 PartidaId FROM dbo.Partidas WHERE JugadorId = @j ORDER BY FechaModificacion DESC, PartidaId DESC", cn))
            {
                cmd.Parameters.AddWithValue("@j", jugadorId);
                object o = cmd.ExecuteScalar();
                return o == null || o == DBNull.Value ? 0 : Convert.ToInt32(o);
            }
        }
        catch (SqlException ex) { throw new ErrorBaseDatos(ConexionBD.Traducir(ex), ex); }
    }

    public static void Eliminar(int partidaId)
    {
        try
        {
            using (SqlConnection cn = ConexionBD.Abrir())
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Partidas WHERE PartidaId = @id", cn))
            {
                cmd.Parameters.AddWithValue("@id", partidaId);
                cmd.ExecuteNonQuery();
            }
        }
        catch (SqlException ex) { throw new ErrorBaseDatos(ConexionBD.Traducir(ex), ex); }
    }

    public static EstadisticasTotales Totales(int jugadorId)
    {
        EstadisticasTotales t = new EstadisticasTotales();
        try
        {
            using (SqlConnection cn = ConexionBD.Abrir())
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT COUNT(*),
                         ISNULL(SUM(CASE WHEN p.Estado = N'Completada' THEN 1 ELSE 0 END), 0),
                         ISNULL(SUM(p.TiempoJugadoSeg), 0),
                         ISNULL(SUM(s.EntidadesDerrotadas), 0), ISNULL(SUM(s.JefesDerrotados), 0),
                         ISNULL(SUM(s.DanoCausado), 0), ISNULL(SUM(s.DanoRecibido), 0),
                         ISNULL(SUM(s.ObjetosRecogidos), 0), ISNULL(SUM(s.ObjetosUsados), 0),
                         ISNULL(SUM(s.AnomaliasAnalizadas), 0), ISNULL(SUM(s.Muertes), 0),
                         ISNULL(MAX(p.Nivel), 0), ISNULL(MAX(p.Experiencia), 0)
                  FROM dbo.Partidas p LEFT JOIN dbo.EstadisticasPartida s ON s.PartidaId = p.PartidaId
                  WHERE p.JugadorId = @j", cn))
            {
                cmd.Parameters.AddWithValue("@j", jugadorId);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        t.Partidas = Convert.ToInt32(r[0]);
                        t.PartidasCompletadas = Convert.ToInt32(r[1]);
                        t.TiempoTotalSeg = Convert.ToInt32(r[2]);
                        t.EntidadesDerrotadas = Convert.ToInt32(r[3]);
                        t.JefesDerrotados = Convert.ToInt32(r[4]);
                        t.DanoCausado = Convert.ToDouble(r[5]);
                        t.DanoRecibido = Convert.ToDouble(r[6]);
                        t.ObjetosRecogidos = Convert.ToInt32(r[7]);
                        t.ObjetosUsados = Convert.ToInt32(r[8]);
                        t.AnomaliasAnalizadas = Convert.ToInt32(r[9]);
                        t.Muertes = Convert.ToInt32(r[10]);
                        t.NivelMaximo = Convert.ToInt32(r[11]);
                        t.ExperienciaMaxima = Convert.ToInt32(r[12]);
                    }
                }
            }
        }
        catch (SqlException ex) { throw new ErrorBaseDatos(ConexionBD.Traducir(ex), ex); }
        return t;
    }
}

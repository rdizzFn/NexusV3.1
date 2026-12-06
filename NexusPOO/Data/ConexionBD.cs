using Microsoft.Data.SqlClient;

namespace NexusPOO.Data;

/// <summary>Error de acceso a datos con un mensaje claro para mostrar al jugador.</summary>
public class ErrorBaseDatos : Exception
{
    public ErrorBaseDatos(string mensaje, Exception interna = null) : base(mensaje, interna) { }
}

/// <summary>
/// ╔══════════════════════════════════════════════════════════════════════════════╗
/// ║  ÚNICO LUGAR DONDE SE CONFIGURA LA CONEXIÓN A SQL SERVER                     ║
/// ║  Cambia solo la cadena "cadenaConexion" de más abajo. Nada más.              ║
/// ╚══════════════════════════════════════════════════════════════════════════════╝
/// Ejemplos de cadenas:
///   LocalDB (viene con Visual Studio):  Server=(localdb)\MSSQLLocalDB;Database=NexusDB;Trusted_Connection=True;TrustServerCertificate=True;
///   SQL Server Express:                 Server=.\SQLEXPRESS;Database=NexusDB;Trusted_Connection=True;TrustServerCertificate=True;
///   SQL Server con usuario/clave:       Server=MI_SERVIDOR;Database=NexusDB;User Id=sa;Password=MI_CLAVE;TrustServerCertificate=True;
/// </summary>
public static class ConexionBD
{
    // >>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>
    private static readonly string cadenaConexion =
        @"Server=DESKTOP-RV5SEFO\SQLEXPRESS;Database=NexusDB;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=15;";
    // <<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<

    /// <summary>Texto con el servidor y la base a la que se intenta conectar (sin contraseña).</summary>
    public static string Descripcion
    {
        get
        {
            try
            {
                SqlConnectionStringBuilder b = new SqlConnectionStringBuilder(cadenaConexion);
                return b.DataSource + " / " + b.InitialCatalog;
            }
            catch { return "(cadena de conexión no válida)"; }
        }
    }

    public static bool EstaConfigurada
    {
        get { return !string.IsNullOrWhiteSpace(cadenaConexion) && !cadenaConexion.Contains("AQUI_VA"); }
    }

    /// <summary>Abre una conexión nueva. Lanza ErrorBaseDatos con un mensaje claro si falla.</summary>
    public static SqlConnection Abrir()
    {
        if (!EstaConfigurada)
            throw new ErrorBaseDatos("La cadena de conexión no está configurada. Edita Data/ConexionBD.cs.");
        SqlConnection cn = null;
        try
        {
            cn = new SqlConnection(cadenaConexion);
            cn.Open();
            return cn;
        }
        catch (SqlException ex)
        {
            if (cn != null) cn.Dispose();
            throw new ErrorBaseDatos(Traducir(ex), ex);
        }
        catch (ArgumentException ex)
        {
            if (cn != null) cn.Dispose();
            throw new ErrorBaseDatos("La cadena de conexión tiene un formato no válido: " + ex.Message, ex);
        }
        catch (InvalidOperationException ex)
        {
            if (cn != null) cn.Dispose();
            throw new ErrorBaseDatos("No se pudo abrir la conexión: " + ex.Message, ex);
        }
    }

    /// <summary>Comprueba la conexión y que existan las tablas de NEXUS.</summary>
    public static bool Probar(out string mensaje)
    {
        try
        {
            using (SqlConnection cn = Abrir())
            using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM sys.tables WHERE name IN (N'Jugadores', N'Partidas', N'Logros', N'ConfiguracionJugador')", cn))
            {
                int n = Convert.ToInt32(cmd.ExecuteScalar());
                if (n < 4)
                {
                    mensaje = "Conectado a " + Descripcion + ", pero faltan las tablas de NEXUS. Ejecuta los scripts de la carpeta Database (01, 02 y 03).";
                    return false;
                }
            }
            mensaje = "Conexión correcta con " + Descripcion + ".";
            return true;
        }
        catch (ErrorBaseDatos ex) { mensaje = ex.Message; return false; }
        catch (SqlException ex) { mensaje = Traducir(ex); return false; }
    }

    /// <summary>Traduce los errores habituales de SQL Server a mensajes comprensibles.</summary>
    public static string Traducir(SqlException ex)
    {
        switch (ex.Number)
        {
            case 4060: return "La base de datos NexusDB no existe en el servidor. Ejecuta el script 01_CrearBaseDatos.sql.";
            case 18456: return "SQL Server rechazó el inicio de sesión (usuario o contraseña incorrectos).";
            case 208: return "Falta una tabla de NEXUS. Ejecuta los scripts de la carpeta Database en orden (01, 02 y 03).";
            case 207: return "La estructura de la base de datos está desactualizada. Vuelve a ejecutar los scripts de la carpeta Database.";
            case 2627:
            case 2601: return "Ya existe un registro con esos datos (por ejemplo, un nombre de jugador repetido).";
            case 547: return "La operación viola una relación de la base de datos (clave foránea o restricción).";
            case -2: return "Se agotó el tiempo de espera de SQL Server.";
            case 53:
            case 1231:
            case 40:
            case 2:
            case -1: return "No se pudo encontrar o conectar con el servidor SQL (" + Descripcion + "). Comprueba que SQL Server está iniciado y que la cadena de conexión es correcta.";
            default: return "Error de SQL Server (" + ex.Number + "): " + ex.Message;
        }
    }
}

namespace NexusPOO.Models;

/// <summary>Perfil de jugador (tabla Jugadores).</summary>
public class PerfilJugador
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public DateTime FechaCreacion { get; set; }
    public DateTime? UltimoAcceso { get; set; }
    public int CantidadPartidas { get; set; }
}

public class DatosObjetivo
{
    public string CodigoMision { get; set; } = "";
    public string CodigoObjetivo { get; set; } = "";
    public int Progreso { get; set; }
    public bool Completado { get; set; }
}

public class DatosMision
{
    public string CodigoMision { get; set; } = "";
    public bool RecompensaEntregada { get; set; }
}

public class DatosEstadoZona
{
    public string Zona { get; set; } = "";
    public string Clave { get; set; } = "";
}

public class DatosEstadisticas
{
    public int EntidadesDerrotadas { get; set; }
    public int JefesDerrotados { get; set; }
    public double DanoCausado { get; set; }
    public double DanoRecibido { get; set; }
    public int ObjetosRecogidos { get; set; }
    public int ObjetosUsados { get; set; }
    public int AnomaliasAnalizadas { get; set; }
    public int Muertes { get; set; }
    public int ZonasVisitadas { get; set; }
}

/// <summary>Estado completo de una partida: lo que se guarda y se recupera de SQL Server.</summary>
public class DatosPartida
{
    public int PartidaId { get; set; }
    public int JugadorId { get; set; }
    public string NombrePartida { get; set; } = "";
    public int ExploradorId { get; set; }
    public int DificultadId { get; set; }
    public string NombreCadete { get; set; } = "";
    public int Edad { get; set; }
    public string Realidad { get; set; } = "";

    public int Nivel { get; set; } = 1;
    public int Experiencia { get; set; }
    public double Energia { get; set; }
    public double EnergiaMaxima { get; set; } = 100;
    public double Estabilidad { get; set; }
    public double Escudo { get; set; }
    public int CargasModulo { get; set; }
    public int Anomalias { get; set; }
    public bool ResonanciaActivada { get; set; }
    public bool GuardianActivado { get; set; }
    public bool GuardianDerrotado { get; set; }
    public string ZonaGuardian { get; set; } = "";

    public string ZonaActual { get; set; } = "IRIS-01";
    public double PosX { get; set; }
    public double PosY { get; set; }
    public string CheckpointZona { get; set; } = "IRIS-01";
    public double CheckpointX { get; set; }
    public double CheckpointY { get; set; }

    public int TiempoJugadoSeg { get; set; }
    public string Estado { get; set; } = "EnCurso";
    public DateTime FechaCreacion { get; set; }
    public DateTime FechaModificacion { get; set; }

    /// <summary>Tipos de objeto del inventario, en orden de ranura.</summary>
    public List<string> Inventario { get; set; } = new List<string>();
    public List<DatosMision> Misiones { get; set; } = new List<DatosMision>();
    public List<DatosObjetivo> Objetivos { get; set; } = new List<DatosObjetivo>();
    public List<DatosEstadoZona> EstadoZonas { get; set; } = new List<DatosEstadoZona>();
    public DatosEstadisticas Estadisticas { get; set; } = new DatosEstadisticas();
}

/// <summary>Fila resumida para las listas de "Cargar partida".</summary>
public class ResumenPartida
{
    public int PartidaId { get; set; }
    public string NombrePartida { get; set; } = "";
    public string NombreCadete { get; set; } = "";
    public string Explorador { get; set; } = "";
    public string Dificultad { get; set; } = "";
    public int Nivel { get; set; }
    public int Experiencia { get; set; }
    public string Zona { get; set; } = "";
    public int TiempoJugadoSeg { get; set; }
    public string Estado { get; set; } = "";
    public DateTime FechaModificacion { get; set; }
    public int Rango => Experiencia / 100;
}

public class DatosLogro
{
    public int LogroId { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public int Puntos { get; set; }
    public bool Desbloqueado { get; set; }
    public DateTime? Fecha { get; set; }
}

public class DatosExplorador
{
    public int Id { get; set; }
    public ClaseExplorador Clase { get; set; }
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public int EnergiaBase { get; set; }
    public int EstabilidadBase { get; set; }
    public int BonoAtaque { get; set; }
    public int EscudoInicial { get; set; }
}

public class EstadisticasTotales
{
    public int Partidas { get; set; }
    public int PartidasCompletadas { get; set; }
    public int TiempoTotalSeg { get; set; }
    public int EntidadesDerrotadas { get; set; }
    public int JefesDerrotados { get; set; }
    public double DanoCausado { get; set; }
    public double DanoRecibido { get; set; }
    public int ObjetosRecogidos { get; set; }
    public int ObjetosUsados { get; set; }
    public int AnomaliasAnalizadas { get; set; }
    public int Muertes { get; set; }
    public int NivelMaximo { get; set; }
    public int ExperienciaMaxima { get; set; }
}

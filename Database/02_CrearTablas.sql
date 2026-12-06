/* ============================================================================
   NEXUS - Script 02: crear tablas, claves, restricciones e índices
   Ejecutar SEGUNDO, con la base NexusDB seleccionada.
   Es idempotente: cada tabla se crea solo si no existe.
   ============================================================================ */
USE NexusDB;
GO

/* ---------- Catálogos ---------- */
IF OBJECT_ID(N'dbo.Exploradores', N'U') IS NULL
CREATE TABLE dbo.Exploradores (
    ExploradorId     TINYINT       NOT NULL CONSTRAINT PK_Exploradores PRIMARY KEY,
    Codigo           NVARCHAR(20)  NOT NULL CONSTRAINT UQ_Exploradores_Codigo UNIQUE,
    Nombre           NVARCHAR(40)  NOT NULL,
    Descripcion      NVARCHAR(200) NOT NULL,
    EnergiaBase      INT           NOT NULL CONSTRAINT CK_Expl_Energia CHECK (EnergiaBase BETWEEN 15 AND 100),
    EstabilidadBase  INT           NOT NULL CONSTRAINT CK_Expl_Estab CHECK (EstabilidadBase BETWEEN 15 AND 100),
    BonoAtaque       INT           NOT NULL CONSTRAINT DF_Expl_Bono DEFAULT 0,
    EscudoInicial    INT           NOT NULL CONSTRAINT DF_Expl_Escudo DEFAULT 0
);
GO
IF OBJECT_ID(N'dbo.Dificultades', N'U') IS NULL
CREATE TABLE dbo.Dificultades (
    DificultadId     TINYINT       NOT NULL CONSTRAINT PK_Dificultades PRIMARY KEY,
    Nombre           NVARCHAR(30)  NOT NULL CONSTRAINT UQ_Dificultades_Nombre UNIQUE,
    MultDanoEnemigo  DECIMAL(4,2)  NOT NULL,
    MultVidaEnemigo  DECIMAL(4,2)  NOT NULL,
    MultXp           DECIMAL(4,2)  NOT NULL
);
GO
IF OBJECT_ID(N'dbo.Logros', N'U') IS NULL
CREATE TABLE dbo.Logros (
    LogroId      INT           NOT NULL CONSTRAINT PK_Logros PRIMARY KEY,
    Codigo       NVARCHAR(30)  NOT NULL CONSTRAINT UQ_Logros_Codigo UNIQUE,
    Nombre       NVARCHAR(50)  NOT NULL,
    Descripcion  NVARCHAR(200) NOT NULL,
    Puntos       INT           NOT NULL CONSTRAINT DF_Logros_Puntos DEFAULT 10
);
GO

/* ---------- Jugadores ---------- */
IF OBJECT_ID(N'dbo.Jugadores', N'U') IS NULL
CREATE TABLE dbo.Jugadores (
    JugadorId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Jugadores PRIMARY KEY,
    Nombre         NVARCHAR(40)      NOT NULL CONSTRAINT UQ_Jugadores_Nombre UNIQUE,
    FechaCreacion  DATETIME2(0)      NOT NULL CONSTRAINT DF_Jugadores_Fecha DEFAULT SYSDATETIME(),
    UltimoAcceso   DATETIME2(0)      NULL
);
GO

/* ---------- Partidas ---------- */
IF OBJECT_ID(N'dbo.Partidas', N'U') IS NULL
CREATE TABLE dbo.Partidas (
    PartidaId          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Partidas PRIMARY KEY,
    JugadorId          INT           NOT NULL CONSTRAINT FK_Partidas_Jugadores REFERENCES dbo.Jugadores(JugadorId) ON DELETE CASCADE,
    NombrePartida      NVARCHAR(60)  NOT NULL,
    ExploradorId       TINYINT       NOT NULL CONSTRAINT FK_Partidas_Exploradores REFERENCES dbo.Exploradores(ExploradorId),
    DificultadId       TINYINT       NOT NULL CONSTRAINT FK_Partidas_Dificultades REFERENCES dbo.Dificultades(DificultadId),
    NombreCadete       NVARCHAR(40)  NOT NULL,
    Edad               INT           NOT NULL CONSTRAINT CK_Partidas_Edad CHECK (Edad BETWEEN 10 AND 100),
    RealidadOrigen     NVARCHAR(40)  NOT NULL,
    Nivel              INT           NOT NULL CONSTRAINT CK_Partidas_Nivel CHECK (Nivel >= 1),
    Experiencia        INT           NOT NULL CONSTRAINT CK_Partidas_Xp CHECK (Experiencia >= 0),
    Energia            FLOAT         NOT NULL,
    EnergiaMaxima      FLOAT         NOT NULL,
    Estabilidad        FLOAT         NOT NULL CONSTRAINT CK_Partidas_Estab CHECK (Estabilidad BETWEEN 0 AND 100),
    Escudo             FLOAT         NOT NULL CONSTRAINT DF_Partidas_Escudo DEFAULT 0,
    CargasModulo       INT           NOT NULL CONSTRAINT DF_Partidas_Cargas DEFAULT 0,
    Anomalias          INT           NOT NULL CONSTRAINT DF_Partidas_Anom DEFAULT 0,
    ResonanciaActivada BIT           NOT NULL CONSTRAINT DF_Partidas_Reson DEFAULT 0,
    GuardianActivado   BIT           NOT NULL CONSTRAINT DF_Partidas_GuardA DEFAULT 0,
    GuardianDerrotado  BIT           NOT NULL CONSTRAINT DF_Partidas_GuardD DEFAULT 0,
    ZonaGuardian       NVARCHAR(10)  NULL,
    ZonaActual         NVARCHAR(10)  NOT NULL,
    PosX               FLOAT         NOT NULL,
    PosY               FLOAT         NOT NULL,
    CheckpointZona     NVARCHAR(10)  NOT NULL,
    CheckpointX        FLOAT         NOT NULL,
    CheckpointY        FLOAT         NOT NULL,
    TiempoJugadoSeg    INT           NOT NULL CONSTRAINT DF_Partidas_Tiempo DEFAULT 0,
    Estado             NVARCHAR(12)  NOT NULL CONSTRAINT DF_Partidas_Estado DEFAULT N'EnCurso'
                       CONSTRAINT CK_Partidas_Estado CHECK (Estado IN (N'EnCurso', N'Completada', N'Abandonada')),
    FechaCreacion      DATETIME2(0)  NOT NULL CONSTRAINT DF_Partidas_FCrea DEFAULT SYSDATETIME(),
    FechaModificacion  DATETIME2(0)  NOT NULL CONSTRAINT DF_Partidas_FMod DEFAULT SYSDATETIME()
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Partidas_Jugador_Fecha' AND object_id = OBJECT_ID(N'dbo.Partidas'))
    CREATE INDEX IX_Partidas_Jugador_Fecha ON dbo.Partidas (JugadorId, FechaModificacion DESC);
GO

/* ---------- Inventario de la partida (una fila por ranura ocupada) ---------- */
IF OBJECT_ID(N'dbo.InventarioPartida', N'U') IS NULL
CREATE TABLE dbo.InventarioPartida (
    ItemId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_InventarioPartida PRIMARY KEY,
    PartidaId    INT          NOT NULL CONSTRAINT FK_Inventario_Partidas REFERENCES dbo.Partidas(PartidaId) ON DELETE CASCADE,
    Slot         INT          NOT NULL CONSTRAINT CK_Inventario_Slot CHECK (Slot BETWEEN 0 AND 7),
    TipoObjeto   NVARCHAR(30) NOT NULL CONSTRAINT CK_Inventario_Tipo CHECK (TipoObjeto IN
                 (N'CelulaEnergia', N'Escudo', N'ModuloAtaque', N'Analizador', N'NucleoResonancia', N'ModuloDesconocido')),
    CONSTRAINT UQ_Inventario_Slot UNIQUE (PartidaId, Slot)
);
GO

/* ---------- Misiones ---------- */
IF OBJECT_ID(N'dbo.MisionesPartida', N'U') IS NULL
CREATE TABLE dbo.MisionesPartida (
    PartidaId           INT          NOT NULL CONSTRAINT FK_Misiones_Partidas REFERENCES dbo.Partidas(PartidaId) ON DELETE CASCADE,
    CodigoMision        NVARCHAR(30) NOT NULL,
    RecompensaEntregada BIT          NOT NULL CONSTRAINT DF_Misiones_Recomp DEFAULT 0,
    CONSTRAINT PK_MisionesPartida PRIMARY KEY (PartidaId, CodigoMision)
);
GO
IF OBJECT_ID(N'dbo.ObjetivosPartida', N'U') IS NULL
CREATE TABLE dbo.ObjetivosPartida (
    PartidaId       INT          NOT NULL,
    CodigoMision    NVARCHAR(30) NOT NULL,
    CodigoObjetivo  NVARCHAR(30) NOT NULL,
    Progreso        INT          NOT NULL CONSTRAINT DF_Obj_Progreso DEFAULT 0,
    Completado      BIT          NOT NULL CONSTRAINT DF_Obj_Compl DEFAULT 0,
    CONSTRAINT PK_ObjetivosPartida PRIMARY KEY (PartidaId, CodigoMision, CodigoObjetivo),
    CONSTRAINT FK_Objetivos_Misiones FOREIGN KEY (PartidaId, CodigoMision)
        REFERENCES dbo.MisionesPartida(PartidaId, CodigoMision) ON DELETE CASCADE
);
GO

/* ---------- Estado del mundo (casillas consumidas, enemigos derrotados, zonas visitadas) ---------- */
IF OBJECT_ID(N'dbo.EstadoZonas', N'U') IS NULL
CREATE TABLE dbo.EstadoZonas (
    PartidaId  INT          NOT NULL CONSTRAINT FK_EstadoZonas_Partidas REFERENCES dbo.Partidas(PartidaId) ON DELETE CASCADE,
    Zona       NVARCHAR(10) NOT NULL,
    Clave      NVARCHAR(40) NOT NULL,
    CONSTRAINT PK_EstadoZonas PRIMARY KEY (PartidaId, Zona, Clave)
);
GO

/* ---------- Estadísticas de la partida (1 a 1) ---------- */
IF OBJECT_ID(N'dbo.EstadisticasPartida', N'U') IS NULL
CREATE TABLE dbo.EstadisticasPartida (
    PartidaId            INT   NOT NULL CONSTRAINT PK_EstadisticasPartida PRIMARY KEY
                         CONSTRAINT FK_Estadisticas_Partidas REFERENCES dbo.Partidas(PartidaId) ON DELETE CASCADE,
    EntidadesDerrotadas  INT   NOT NULL CONSTRAINT DF_Est_Ent DEFAULT 0,
    JefesDerrotados      INT   NOT NULL CONSTRAINT DF_Est_Jefes DEFAULT 0,
    DanoCausado          FLOAT NOT NULL CONSTRAINT DF_Est_DC DEFAULT 0,
    DanoRecibido         FLOAT NOT NULL CONSTRAINT DF_Est_DR DEFAULT 0,
    ObjetosRecogidos     INT   NOT NULL CONSTRAINT DF_Est_OR DEFAULT 0,
    ObjetosUsados        INT   NOT NULL CONSTRAINT DF_Est_OU DEFAULT 0,
    AnomaliasAnalizadas  INT   NOT NULL CONSTRAINT DF_Est_AA DEFAULT 0,
    Muertes              INT   NOT NULL CONSTRAINT DF_Est_M DEFAULT 0,
    ZonasVisitadas       INT   NOT NULL CONSTRAINT DF_Est_ZV DEFAULT 0
);
GO

/* ---------- Logros desbloqueados por jugador ---------- */
IF OBJECT_ID(N'dbo.LogrosJugador', N'U') IS NULL
CREATE TABLE dbo.LogrosJugador (
    JugadorId         INT          NOT NULL CONSTRAINT FK_LogrosJ_Jugadores REFERENCES dbo.Jugadores(JugadorId) ON DELETE CASCADE,
    LogroId           INT          NOT NULL CONSTRAINT FK_LogrosJ_Logros REFERENCES dbo.Logros(LogroId),
    FechaDesbloqueo   DATETIME2(0) NOT NULL CONSTRAINT DF_LogrosJ_Fecha DEFAULT SYSDATETIME(),
    CONSTRAINT PK_LogrosJugador PRIMARY KEY (JugadorId, LogroId)
);
GO

/* ---------- Configuración por jugador ---------- */
IF OBJECT_ID(N'dbo.ConfiguracionJugador', N'U') IS NULL
CREATE TABLE dbo.ConfiguracionJugador (
    JugadorId           INT           NOT NULL CONSTRAINT PK_ConfiguracionJugador PRIMARY KEY
                        CONSTRAINT FK_Config_Jugadores REFERENCES dbo.Jugadores(JugadorId) ON DELETE CASCADE,
    VolumenGeneral      INT           NOT NULL CONSTRAINT CK_Cfg_VG CHECK (VolumenGeneral BETWEEN 0 AND 100),
    VolumenMusica       INT           NOT NULL CONSTRAINT CK_Cfg_VM CHECK (VolumenMusica BETWEEN 0 AND 100),
    VolumenEfectos      INT           NOT NULL CONSTRAINT CK_Cfg_VE CHECK (VolumenEfectos BETWEEN 0 AND 100),
    ResolucionAncho     INT           NOT NULL,
    ResolucionAlto      INT           NOT NULL,
    PantallaCompleta    BIT           NOT NULL,
    DificultadId        TINYINT       NOT NULL CONSTRAINT FK_Config_Dificultades REFERENCES dbo.Dificultades(DificultadId),
    ControlesJson       NVARCHAR(MAX) NULL,
    FechaModificacion   DATETIME2(0)  NOT NULL CONSTRAINT DF_Cfg_Fecha DEFAULT SYSDATETIME()
);
GO
PRINT 'Tablas de NEXUS creadas correctamente.';
GO

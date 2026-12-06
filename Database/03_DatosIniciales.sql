/* ============================================================================
   NEXUS - Script 03: datos iniciales de los catálogos
   Ejecutar TERCERO. Es idempotente (usa MERGE): se puede repetir sin duplicar.
   ============================================================================ */
USE NexusDB;
GO

MERGE dbo.Exploradores AS d
USING (VALUES
  (1, N'VANGUARDIA', N'Vanguardia',  N'Combatiente de primera línea: mucha energía y golpes más fuertes (+3 de daño).',            100, 70, 3, 0),
  (2, N'ANALISTA',   N'Analista',    N'Especialista en datos: enlace muy estable, escaneos gratuitos y un analizador extra.',        85, 90, 0, 0),
  (3, N'INGENIERO',  N'Ingeniero',   N'Experto en equipo: comienza con escudo activo y módulo de ataque cargado.',                   90, 80, 0, 25)
) AS o (ExploradorId, Codigo, Nombre, Descripcion, EnergiaBase, EstabilidadBase, BonoAtaque, EscudoInicial)
ON d.ExploradorId = o.ExploradorId
WHEN MATCHED THEN UPDATE SET Codigo=o.Codigo, Nombre=o.Nombre, Descripcion=o.Descripcion, EnergiaBase=o.EnergiaBase,
                             EstabilidadBase=o.EstabilidadBase, BonoAtaque=o.BonoAtaque, EscudoInicial=o.EscudoInicial
WHEN NOT MATCHED THEN INSERT (ExploradorId, Codigo, Nombre, Descripcion, EnergiaBase, EstabilidadBase, BonoAtaque, EscudoInicial)
     VALUES (o.ExploradorId, o.Codigo, o.Nombre, o.Descripcion, o.EnergiaBase, o.EstabilidadBase, o.BonoAtaque, o.EscudoInicial);
GO

MERGE dbo.Dificultades AS d
USING (VALUES
  (1, N'Fácil',   0.75, 0.80, 1.00),
  (2, N'Normal',  1.00, 1.00, 1.00),
  (3, N'Difícil', 1.30, 1.30, 1.25)
) AS o (DificultadId, Nombre, MultDanoEnemigo, MultVidaEnemigo, MultXp)
ON d.DificultadId = o.DificultadId
WHEN MATCHED THEN UPDATE SET Nombre=o.Nombre, MultDanoEnemigo=o.MultDanoEnemigo, MultVidaEnemigo=o.MultVidaEnemigo, MultXp=o.MultXp
WHEN NOT MATCHED THEN INSERT (DificultadId, Nombre, MultDanoEnemigo, MultVidaEnemigo, MultXp)
     VALUES (o.DificultadId, o.Nombre, o.MultDanoEnemigo, o.MultVidaEnemigo, o.MultXp);
GO

MERGE dbo.Logros AS d
USING (VALUES
  (1,  N'PRIMER_CONTACTO',  N'Primer contacto',      N'Derrota a tu primera entidad.',                          10),
  (2,  N'CAZADOR',          N'Cazador de entidades', N'Derrota a 10 entidades.',                                25),
  (3,  N'GUARDIAN',         N'Rompe-guardianes',     N'Derrota al Guardián de la Anomalía.',                    50),
  (4,  N'MISION_PRINCIPAL', N'La anomalía perdida',  N'Completa la misión principal.',                          75),
  (5,  N'CARTOGRAFO',       N'Cartógrafo NEXUS',     N'Visita las tres realidades IRIS.',                       30),
  (6,  N'RESONANCIA',       N'Sincronización total', N'Alcanza la resonancia NEXUS.',                           30),
  (7,  N'RANGO_5',          N'Cadete veterano',      N'Alcanza el rango 5.',                                    40),
  (8,  N'COLECCIONISTA',    N'Coleccionista',        N'Recoge 15 objetos.',                                     20),
  (9,  N'ANALISTA',         N'Analista de anomalías',N'Analiza 3 anomalías desde la terminal.',                 20),
  (10, N'SUPERVIVIENTE',    N'Superviviente',        N'Regresa a la vida tras caer en combate.',                10)
) AS o (LogroId, Codigo, Nombre, Descripcion, Puntos)
ON d.LogroId = o.LogroId
WHEN MATCHED THEN UPDATE SET Codigo=o.Codigo, Nombre=o.Nombre, Descripcion=o.Descripcion, Puntos=o.Puntos
WHEN NOT MATCHED THEN INSERT (LogroId, Codigo, Nombre, Descripcion, Puntos)
     VALUES (o.LogroId, o.Codigo, o.Nombre, o.Descripcion, o.Puntos);
GO
PRINT 'Datos iniciales cargados.';
GO

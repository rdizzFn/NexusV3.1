# SEGUNDA ENTREGA — IMPLEMENTACIÓN DE LA MEMORIA PERSISTENTE

---

# SEGUNDA ENTREGA — IMPLEMENTACIÓN DE LA MEMORIA PERSISTENTE

Esta sección corresponde al proyecto individual NEXUS. Se documenta lo que está implementado en el repositorio y se separa de las pruebas que todavía deben ejecutarse para demostrar el funcionamiento real.

## A. Diseño de la base de datos

La base de datos del videojuego se llama `NexusDB` y el modelo contiene **12 tablas relacionadas**. Las entidades representan mecánicas y datos reales del juego: perfiles, partidas, exploradores, dificultad, inventario, misiones, objetivos, estado de zonas, estadísticas, logros y configuración.

### Scripts y orden de ejecución

| Orden | Archivo | Propósito |
|---|---|---|
| 1 | `Database/01_CrearBaseDatos.sql` | Crea la base de datos `NexusDB`. |
| 2 | `Database/02_CrearTablas.sql` | Crea las tablas, claves, restricciones e índices. |
| 3 | `Database/03_DatosIniciales.sql` | Inserta los catálogos iniciales de exploradores, dificultades y logros. |
| Opcional | `Database/99_EliminarBaseDatos.sql` | Elimina la base de datos; es un script destructivo y no se utiliza durante la instalación normal. |

### Tablas y atributos persistentes

| Tabla | Datos que almacena |
|---|---|
| `Jugadores` | ID del perfil, nombre, fecha de creación y último acceso. |
| `Partidas` | Perfil, nombre de partida, explorador, dificultad, nombre y edad del cadete, realidad de origen, nivel, experiencia, energía, energía máxima, estabilidad, escudo, cargas del módulo, anomalías, estados de resonancia y guardián, zona actual, posición X/Y, punto de control, tiempo jugado y estado de la partida. |
| `Exploradores` | Código, nombre, descripción, energía y estabilidad base, bono de ataque y escudo inicial. |
| `Dificultades` | Nombre y multiplicadores de daño enemigo, vida enemiga y experiencia. |
| `InventarioPartida` | Partida, ranura y tipo de objeto guardado. |
| `MisionesPartida` | Código de misión y estado de entrega de recompensa por partida. |
| `ObjetivosPartida` | Misión, objetivo, progreso y estado de completado. |
| `EstadoZonas` | Zona y clave de elementos del mundo cuyo estado debe conservarse. |
| `EstadisticasPartida` | Enemigos y jefes derrotados, daño causado y recibido, objetos recogidos/usados, anomalías analizadas, muertes y zonas visitadas. |
| `Logros` | Código, nombre, descripción y puntos de cada logro. |
| `LogrosJugador` | Logros desbloqueados por cada jugador y fecha de desbloqueo. |
| `ConfiguracionJugador` | Volumen general, música y efectos, resolución, pantalla completa, dificultad, controles y fecha de modificación. |

El diseño supera los mínimos solicitados de cinco tablas y quince campos significativos. Incluye más de diez atributos propios del videojuego que deben persistir, como energía, estabilidad, escudo, cargas del módulo, anomalías, resonancia, estado del guardián, zona y coordenadas actuales, punto de control, inventario, progreso de misiones y objetivos, estado de zonas y estadísticas de combate.

### Claves y relaciones

- `Jugadores` tiene relación uno a muchos con `Partidas`; cada partida pertenece a un perfil.
- `Exploradores` y `Dificultades` se relacionan con `Partidas` mediante sus claves foráneas.
- `Partidas` se relaciona con `InventarioPartida`, `MisionesPartida`, `EstadoZonas` y `EstadisticasPartida`.
- `MisionesPartida` se relaciona con `ObjetivosPartida) mediante una clave foránea compuesta.
- `Jugadores` y `Logros` se relacionan mediante la tabla intermedia `LogrosJugador`.
- `Jugadores` tiene una configuración asociada en `ConfiguracionJugador`; esta también referencia a `Dificultades`.

Las tablas utilizan claves primarias simples o compuestas, claves foráneas, restricciones `CHECK`, valores predeterminados, campos únicos e índices. Algunas relaciones aplican `ON DELETE CASCADE) para eliminar los datos dependientes cuando se elimina su perfil o partida.

### Diagrama entidad-relación

El siguiente diagrama resume las relaciones principales definidas en `Database/02_CrearTablas.sql`:

```mermaid
erDiagram
    JUGADORES ||--o{ PARTIDAS : posee
    EXPLORADORES ||--o{ PARTIDAS : elegido_en
    DIFICULTADES ||--o{ PARTIDAS : define
    PARTIDAS ||--o{ INVENTARIO_PARTIDA : contiene
    PARTIDAS ||--o{ MISIONES_PARTIDA : registra
    MISIONES_PARTIDA ||--o{ OBJETIVOS_PARTIDA : contiene
    PARTIDAS ||--o{ ESTADO_ZONAS : conserva
    PARTIDAS ||--|| ESTADISTICAS_PARTIDA : acumula
    JUGADORES ||--o{ LOGROS_JUGADOR : desbloquea
    LOGROS ||--o{ LOGROS_JUGADOR : corresponde
    JUGADORES ||--o| CONFIGURACION_JUGADOR : tiene
    DIFICULTADES ||--o{ CONFIGURACION_JUGADOR : seleccionada

    JUGADORES {
        int JugadorId PK
        nvarchar Nombre UK
        datetime FechaCreacion
        datetime UltimoAcceso
    }
    PARTIDAS {
        int PartidaId PK
        int JugadorId FK
        tinyint ExploradorId FK
        tinyint DificultadId FK
        int Nivel
        int Experiencia
        float Energia
        float Estabilidad
        float Escudo
        nvarchar ZonaActual
        float PosX
        float PosY
        int TiempoJugadoSeg
    }
    EXPLORADORES {
        tinyint ExploradorId PK
        nvarchar Codigo UK
        int EnergiaBase
        int EstabilidadBase
        int BonoAtaque
        int EscudoInicial
    }
    DIFICULTADES {
        tinyint DificultadId PK
        nvarchar Nombre UK
        decimal MultDanoEnemigo
        decimal MultVidaEnemigo
        decimal MultXp
    }
    INVENTARIO_PARTIDA {
        int ItemId PK
        int PartidaId FK
        int Slot
        nvarchar TipoObjeto
    }
    MISIONES_PARTIDA {
        int PartidaId PK, FK
        nvarchar CodigoMision PK
        bit RecompensaEntregada
    }
    OBJETIVOS_PARTIDA {
        int PartidaId PK, FK
        nvarchar CodigoMision PK, FK
        nvarchar CodigoObjetivo PK
        int Progreso
        bit Completado
    }
    ESTADO_ZONAS {
        int PartidaId PK, FK
        nvarchar Zona PK
        nvarchar Clave PK
    }
    ESTADISTICAS_PARTIDA {
        int PartidaId PK, FK
        int EntidadesDerrotadas
        int JefesDerrotados
        float DanoCausado
        float DanoRecibido
        int ObjetosRecogidos
        int ObjetosUsados
        int AnomaliasAnalizadas
        int Muertes
        int ZonasVisitadas
    }
    LOGROS {
        int LogroId PK
        nvarchar Codigo UK
        nvarchar Nombre
        int Puntos
    }
    LOGROS_JUGADOR {
        int JugadorId PK, FK
        int LogroId PK, FK
        datetime FechaDesbloqueo
    }
    CONFIGURACION_JUGADOR {
        int JugadorId PK, FK
        int VolumenGeneral
        int VolumenMusica
        int VolumenEfectos
        int ResolucionAncho
        int ResolucionAlto
        bit PantallaCompleta
        tinyint DificultadId FK
        nvarchar ControlesJson
    }
```

## B. Experiencia del jugador

El flujo previsto e implementado en el modo individual es:

1. **Menú principal:** permite acceder a las opciones principales del videojuego.
2. **Registro y selección de perfil:** `RepositorioJugadores` dispone de operaciones para crear, listar, obtener, registrar el último acceso y eliminar perfiles.
3. **Nueva partida:** `RepositorioPartidas.Crear()` registra la partida y sus datos relacionados.
4. **Guardar progreso:** `RepositorioPartidas.Guardar()` actualiza los datos principales y reemplaza los registros relacionados del inventario, misiones, objetivos, zonas y estadísticas.
5. **Consultar y continuar:** `Listar()` consulta las partidas del perfil, `Cargar()` recupera una partida y `UltimaPartida()` obtiene la última modificada para la opción Continuar.
6. **Eliminar partida:** `RepositorioPartidas.Eliminar()` elimina la partida y sus datos dependientes según las relaciones definidas.

Al recuperar una partida se deben restaurar los atributos del cadete, recursos, posición, punto de control, inventario, misiones, objetivos, estado del mundo y estadísticas. Así el progreso no depende solamente de variables que existían en memoria antes de cerrar el programa.

**Estado:** las operaciones correspondientes están implementadas en el código. La prueba completa de persistencia después de cerrar y volver a abrir NEXUS todavía debe ejecutarse y documentarse; no se considera aprobada únicamente por la existencia de los métodos.

## C. Integración técnica

### Tecnologías y separación de responsabilidades

- **Base de datos:** Microsoft SQL Server, base `NexusDB`.
- **Integración:** C# y ADO.NET mediante el paquete `Microsoft.Data.SqlClient`.
- **Interfaz:** Windows Forms, con `MainForm` y las pantallas del videojuego.
- **Acceso a datos:** clases de la carpeta `NexusPOO/Data/`, como `ConexionBD.cs`, `RepositorioJugadores.cs` y `RepositorioPartidas.cs`.
- **Lógica del juego:** clases y sistemas organizados en carpetas como `Entities/`, `Systems/` y `GameEngine/`.

Esta organización separa la interfaz, las reglas del videojuego y las consultas a la base de datos.

### Consultas parametrizadas y manejo de errores

Los repositorios utilizan parámetros SQL para enviar los valores del jugador y evitar construir consultas concatenando directamente esos datos. El método de guardado de partidas utiliza una transacción: confirma los cambios con `Commit` cuando todas las operaciones terminan correctamente y revierte los cambios con `Rollback` si ocurre un error. La conexión y los errores de acceso a datos se gestionan desde la capa correspondiente.

La cadena de conexión actual apunta a una instancia SQL Server local de desarrollo. Para ejecutar el proyecto en otra computadora se debe configurar una cadena válida para ese entorno, sin publicar credenciales en GitHub.

### Archivos principales

| Archivo | Responsabilidad |
|---|---|
| `NexusPOO/Data/ConexionBD.cs` | Configuración y prueba de conexión. |
| `NexusPOO/Data/RepositorioJugadores.cs` | Operaciones de perfiles. |
| `NexusPOO/Data/RepositorioPartidas.cs` | Crear, guardar, listar, cargar, continuar y eliminar partidas. |
| `Database/01_CrearBaseDatos.sql` | Creación de `NexusDB`. |
| `Database/02_CrearTablas.sql` | Tablas, relaciones, claves y restricciones. |
| `Database/03_DatosIniciales.sql` | Catálogos iniciales. |
| `README.md` | Instrucciones de configuración y ejecución. |

## D. Prueba de supervivencia

La prueba debe comprobar que el último estado guardado se recupera después de cerrar completamente la aplicación.

**Procedimiento:**

1. Iniciar SQL Server y comprobar que `NexusDB` está disponible.
2. Ejecutar NEXUS y crear o seleccionar un perfil de prueba.
3. Iniciar una nueva partida.
4. Modificar el estado del personaje, por ejemplo, recibir daño o perder energía; recoger un objeto y avanzar en un objetivo de misión.
5. Guardar la partida.
6. Registrar los valores guardados: energía, estabilidad, inventario, misión, objetivo, zona y posición.
7. Cerrar completamente NEXUS.
8. Volver a ejecutar la aplicación, seleccionar el mismo perfil y cargar o continuar la partida.
9. Comparar los valores recuperados con los registrados antes del cierre.

<badge color="warning">Pendiente de ejecución</badge>

El procedimiento queda definido, pero todavía no se dispone de evidencia que confirme que los valores recuperados coinciden con el último guardado. Para aprobar esta prueba se deben adjuntar capturas del estado antes del cierre y después de la recuperación, y de ser posible una consulta de verificación en SQL Server.

## 4. GITHUB — Registro oficial del desarrollo

El repositorio `rdizzFn/NexusV3.1` contiene los elementos necesarios para revisar el desarrollo:

- **Diseño:** esta sección documenta las entidades, atributos y relaciones; el diagrama entidad-relación representa el esquema.
- **Base de datos:** los scripts SQL están versionados y numerados en `Database/`.
- **Arquitectura:** las clases de acceso a datos están separadas de la interfaz y de la lógica del juego.
- **Implementación:** los repositorios C# contienen las operaciones de perfiles y partidas.
- **Pruebas:** se describe la prueba de supervivencia, pero falta incorporar evidencia de una ejecución real.
- **Reproducibilidad:** el README contiene instrucciones para reconstruir la base de datos, configurar la conexión y ejecutar el proyecto.

### Pendientes para cerrar la entrega

1. Ejecutar y registrar la prueba de supervivencia completa.
2. Adjuntar capturas de conexión, guardado, cierre, recuperación y comparación de datos.
3. Comprobar la reconstrucción de la base de datos siguiendo el README desde un entorno limpio.
4. Mantener la cadena de conexión configurable y no incorporar contraseñas ni archivos locales innecesarios.
5. Registrar los avances con commits descriptivos que representen cambios concretos.

**Conclusión:** NEXUS cuenta con un modelo de 12 tablas relacionado con sus mecánicas, scripts SQL, separación de responsabilidades y operaciones de persistencia de perfiles y partidas. La validación práctica del guardado y recuperación tras reiniciar la aplicación continúa pendiente de evidencia.


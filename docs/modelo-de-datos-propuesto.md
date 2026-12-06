# Modelo de datos propuesto para NEXUS

## 1. Criterios del modelo

El modelo se basa en las mecánicas y objetos existentes en NEXUS. Su propósito es conservar perfiles y el estado de las partidas entre ejecuciones. La base de datos real del repositorio se denomina `NexusDB` y el esquema actual contiene doce tablas. Este documento describe ese modelo como referencia de persistencia; no propone un esquema ajeno al código.

## 2. Entidades y atributos relevantes

| Entidad | Clave / relaciones | Información persistida |
|---|---|---|
| `Jugadores` | PK `JugadorId`; relación 1:N con partidas | Nombre, creación y último acceso. |
| `Partidas` | PK `PartidaId`; FK jugador, explorador y dificultad | Nombre, identidad del cadete, nivel/XP, energía, energía máxima, estabilidad, escudo, cargas, anomalías, resonancia, guardián, zona, posición, checkpoint, tiempo y estado. |
| `Exploradores` | PK `ExploradorId` | Código, nombre, descripción y atributos base. |
| `Dificultades` | PK `DificultadId` | Nombre y multiplicadores de daño, vida y experiencia. |
| `InventarioPartida` | PK de fila; FK partida | Ranura y tipo de objeto (hasta ocho espacios). |
| `MisionesPartida` | PK compuesta partida/código misión; FK partida | Misión y estado de entrega de recompensa. |
| `ObjetivosPartida` | PK compuesta; FK a misión de partida | Código de objetivo, progreso y completado. |
| `EstadoZonas` | PK compuesta partida/zona/clave; FK partida | Claves de elementos del mundo consumidos o modificados. |
| `EstadisticasPartida` | PK/FK partida | Enemigos y jefes derrotados, daño causado/recibido, objetos, anomalías, muertes y zonas. |
| `Logros` | PK `LogroId` | Código, nombre, descripción y puntos. |
| `LogrosJugador` | PK compuesta jugador/logro; FK a ambos | Logros desbloqueados y fecha. |
| `ConfiguracionJugador` | PK/FK jugador; FK dificultad | Volúmenes, resolución, pantalla completa, dificultad y controles. |

## 3. Diagrama entidad-relación

```mermaid
erDiagram
 JUGADORES ||--o{ PARTIDAS : posee
 EXPLORADORES ||--o{ PARTIDAS : seleccionado
 DIFICULTADES ||--o{ PARTIDAS : define
 PARTIDAS ||--o{ INVENTARIO_PARTIDA : contiene
 PARTIDAS ||--o{ MISIONES_PARTIDA : registra
 MISIONES_PARTIDA ||--o{ OBJETIVOS_PARTIDA : incluye
 PARTIDAS ||--o{ ESTADO_ZONAS : conserva
 PARTIDAS ||--|| ESTADISTICAS_PARTIDA : acumula
 JUGADORES ||--o{ LOGROS_JUGADOR : obtiene
 LOGROS ||--o{ LOGROS_JUGADOR : desbloqueado
 JUGADORES ||--o| CONFIGURACION_JUGADOR : configura
 DIFICULTADES ||--o{ CONFIGURACION_JUGADOR : elegida
```

## 4. Estrategia de guardado

La sesión de juego se representa en memoria mediante `Nexus`, `Cadete`, `Inventario`, `Misiones`, `Estadisticas` y `MundoJuego`. Antes de persistir, `Nexus.Exportar(posX, posY)` produce un `DatosPartida`. El DTO reúne los atributos de la partida y listas de inventario, misiones, objetivos, estado de zonas y estadísticas.

`ServicioGuardado.Crear` crea el registro inicial. `ServicioGuardado.Guardar` exporta el estado actual y delega en `RepositorioPartidas.Guardar`; los logros se registran mediante el repositorio correspondiente. Las operaciones relacionadas se agrupan con transacción para evitar una partida parcialmente actualizada.

## 5. Estrategia de recuperación

`RepositorioPartidas.Listar` obtiene las partidas del perfil. `RepositorioPartidas.Cargar` lee la cabecera y los datos dependientes, los organiza en `DatosPartida` y `ServicioGuardado.Cargar` reconstruye el estado mediante `Nexus.Desde(datos)`. Después, la pantalla crea `MundoJuego` usando la zona y coordenadas almacenadas.

Los datos que deben coincidir después de recuperar incluyen: perfil y nombre de partida, explorador/dificultad, atributos del cadete, zona y posición, checkpoint, inventario, progreso de misiones y objetivos, estado del mundo, estadísticas y tiempo jugado.

## 6. Scripts y reproducibilidad

Los scripts se encuentran en `Database/` y deben ejecutarse en orden:

1. `01_CrearBaseDatos.sql`
2. `02_CrearTablas.sql`
3. `03_DatosIniciales.sql`

`99_EliminarBaseDatos.sql` es opcional y destructivo; no se utiliza en una instalación normal. La conexión se configura en `NexusPOO/Data/ConexionBD.cs`. El nombre de la instancia debe adaptarse a cada computadora y no deben guardarse credenciales en el repositorio.

## 7. Consideraciones

- Las claves foráneas mantienen la integridad entre perfiles, partidas y datos dependientes.
- Las claves compuestas identifican de forma única elementos como objetivos por misión y estados por zona.
- Las restricciones del esquema limitan valores no válidos.
- El inventario se conserva por ranura y tipo de objeto.
- La recuperación integral después de reiniciar requiere una prueba real con SQL Server; la documentación del modelo no sustituye esa verificación.

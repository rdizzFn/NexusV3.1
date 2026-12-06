# Documentación técnica de persistencia de datos

Este documento registra cómo el repositorio NEXUS organiza el diseño, los scripts, la arquitectura, la implementación, las pruebas y la reproducción del sistema de persistencia con SQL Server. Corresponde al proyecto individual.

## 1. Diseño del modelo de datos

La base de datos utilizada por el proyecto es `NexusDB`. El modelo está compuesto por 12 tablas relacionadas: `Jugadores`, `Partidas`, `Exploradores`, `Dificultades`, `InventarioPartida`, `MisionesPartida`, `ObjetivosPartida`, `EstadoZonas`, `EstadisticasPartida`, `Logros`, `LogrosJugador` y `ConfiguracionJugador`.

El modelo conserva información propia del videojuego, como energía, estabilidad, escudo, nivel, experiencia, explorador, dificultad, inventario, misiones, objetivos, posición y zona actual, punto de control, estado del mundo y estadísticas. Las relaciones se implementan mediante claves primarias y foráneas; el esquema también define restricciones e índices.

### Diagrama entidad-relación

El siguiente diagrama resume las relaciones principales del esquema SQL:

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
```

## 2. Base de datos y scripts SQL

Los scripts están versionados en la carpeta `Database/` y deben ejecutarse en este orden:

| Orden | Script | Función |
|---|---|---|
| 1 | `01_CrearBaseDatos.sql` | Crea la base de datos `NexusDB`. |
| 2 | `02_CrearTablas.sql` | Crea las tablas, claves, relaciones, restricciones e índices. |
| 3 | `03_DatosIniciales.sql` | Inserta los datos iniciales de exploradores, dificultades y logros. |
| Opcional | `99_EliminarBaseDatos.sql` | Elimina la base de datos. Es un script destructivo y no forma parte de la instalación normal. |

Los scripts pueden ejecutarse desde SQL Server Management Studio. Deben respetarse la secuencia indicada y las advertencias del script opcional de eliminación.

## 3. Arquitectura e integración con SQL Server

La integración utiliza C# y ADO.NET mediante el paquete `Microsoft.Data.SqlClient`. La aplicación está desarrollada con Windows Forms.

| Componente | Responsabilidad |
|---|---|
| `NexusPOO/Data/ConexionBD.cs` | Configura y comprueba la conexión con SQL Server. |
| `NexusPOO/Data/RepositorioJugadores.cs` | Gestiona las operaciones de perfiles de jugador. |
| `NexusPOO/Data/RepositorioPartidas.cs` | Crea, guarda, lista, carga, continúa y elimina partidas. |
| Componentes de interfaz Windows Forms | Presentan las pantallas y reciben las acciones del jugador. |
| Clases y sistemas del juego | Mantienen las entidades, reglas y estado de la partida. |

La capa de datos mantiene las consultas fuera de los formularios y de la lógica principal del juego. Las operaciones que envían datos utilizan consultas parametrizadas. El guardado de una partida agrupa las operaciones relacionadas en una transacción para confirmar los cambios conjuntamente o revertirlos si ocurre un error.

La cadena de conexión se encuentra en `NexusPOO/Data/ConexionBD.cs` y debe adaptarse a la instancia SQL Server del equipo. No se deben publicar contraseñas ni credenciales en el repositorio.

## 4. Implementación y registro de cambios

La implementación de persistencia se encuentra principalmente en los repositorios de datos:

- `RepositorioJugadores`: operaciones relacionadas con los perfiles.
- `RepositorioPartidas`: creación, guardado, consulta, recuperación y eliminación de partidas.
- `ConexionBD`: configuración y comprobación de la conexión.

El historial de GitHub permite identificar los cambios incorporados. Los commits deben describir una modificación concreta, por ejemplo:

- `Crear esquema relacional para NexusDB`
- `Implementar repositorio de perfiles de jugador`
- `Agregar guardado y recuperación de partidas`
- `Documentar configuración de SQL Server`

Estos ejemplos indican el nivel de detalle esperado; no representan afirmaciones de que se hayan creado commits con esos mensajes.

## 5. Pruebas y evidencias

Para demostrar el funcionamiento de la persistencia se deben registrar evidencias verificables de:

1. Conexión correcta entre la aplicación y SQL Server.
2. Creación o selección de un perfil.
3. Creación y guardado de una partida.
4. Datos persistidos en las tablas correspondientes.
5. Cierre completo de NEXUS y posterior reapertura.
6. Recuperación de la partida y comparación de sus valores con los guardados.

**Estado de validación:** la prueba de recuperación después de cerrar y volver a abrir la aplicación está pendiente de ejecución y evidencia. No se declara aprobada hasta realizarla. Las capturas deben acompañarse de una breve explicación que indique qué operación muestran y cuál fue el resultado.

## 6. Reproducibilidad desde un clon limpio

Para reconstruir el entorno de persistencia en otro equipo:

1. Clonar el repositorio de GitHub.
2. Instalar Visual Studio con la carga de trabajo de desarrollo de escritorio con .NET y el SDK de .NET 10.
3. Instalar o disponer de una instancia de SQL Server.
4. Abrir `NexusPOO.slnx` y restaurar los paquetes NuGet.
5. Ejecutar los scripts de `Database/` en el orden indicado en la sección 2.
6. Configurar la cadena de conexión en `NexusPOO/Data/ConexionBD.cs` para la instancia local.
7. Ejecutar el proyecto desde Visual Studio.

El archivo `README.md` del repositorio contiene los requisitos, los pasos para configurar SQL Server, el orden de ejecución de los scripts y las instrucciones para ejecutar el proyecto. La configuración local de conexión debe realizarse sin añadir contraseñas, credenciales ni archivos propios del equipo al control de versiones.

---

## Criterios de mantenimiento de la documentación

- Cada avance debe explicar qué se realizó, por qué se realizó y cuál fue el resultado.
- Los commits deben tener mensajes claros y representar cambios concretos; se deben evitar mensajes genéricos como «actualización», «avance» o «final».
- Las imágenes deben acompañarse de una explicación y demostrar un resultado verificable.
- Los scripts SQL deben permanecer organizados y numerados según su secuencia de ejecución.
- El README debe permitir que otro desarrollador comprenda el proyecto, configure la conexión y reproduzca la implementación.
- No se deben incorporar contraseñas, credenciales ni archivos locales innecesarios al repositorio.

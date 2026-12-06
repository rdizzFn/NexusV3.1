# Base de datos de NEXUS (SQL Server)

## Orden de ejecución
1. `01_CrearBaseDatos.sql`  → crea la base `NexusDB`.
2. `02_CrearTablas.sql`     → crea tablas, claves, restricciones e índices.
3. `03_DatosIniciales.sql`  → carga exploradores, dificultades y logros.
4. `99_EliminarBaseDatos.sql` (opcional, destructivo) → borra todo para empezar de cero.

Ejecútalos en SSMS, en Visual Studio (Explorador de objetos de SQL Server → clic derecho → *Nueva consulta*)
o con `sqlcmd`:

```
sqlcmd -S "(localdb)\MSSQLLocalDB" -i 01_CrearBaseDatos.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -i 02_CrearTablas.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -i 03_DatosIniciales.sql
```

## Cadena de conexión
Solo se configura en **`NexusPOO/Data/ConexionBD.cs`** (campo `cadenaConexion`).

## Modelo
```
Jugadores 1──* Partidas 1──* InventarioPartida
                 │      1──* MisionesPartida 1──* ObjetivosPartida
                 │      1──* EstadoZonas
                 └──── 1──1 EstadisticasPartida
Jugadores 1──* LogrosJugador *──1 Logros
Jugadores 1──1 ConfiguracionJugador
Partidas *──1 Exploradores     Partidas *──1 Dificultades
```

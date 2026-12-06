# Arquitectura propuesta para NEXUS

## 1. Objetivo

Consolidar la aplicación 2D existente sin reemplazar innecesariamente sus sistemas. La propuesta formaliza tres capas principales —presentación, lógica del juego y acceso a datos— y conserva los componentes que ya cumplen esas responsabilidades.

## 2. Capas y responsabilidades

### Presentación gráfica
Incluye `MainForm`, `LienzoJuego`, `GestorPantallas`, pantallas, controles, HUD y renderizado. Recibe teclado/ratón, presenta estados y comunica intenciones al motor o a servicios. No debe contener consultas SQL ni reglas de combate o progresión.

### Lógica del juego
Incluye `GameEngine/Nexus.cs`, `MundoJuego.cs`, entidades y sistemas. Controla reglas, simulación, movimiento, combate, energía, inventario, misiones, eventos y progresión. Debe mantenerse independiente de controles concretos de Windows Forms.

### Acceso a datos
Incluye `ConexionBD`, repositorios y modelos de transferencia. Gestiona conexiones, consultas parametrizadas, transacciones, mapeo de datos y errores de persistencia. No debe dibujar ni decidir reglas de juego.

### Servicios de aplicación
`ServicioGuardado` y `Servicios` coordinan casos de uso entre la interfaz, el motor y los repositorios. Esta capa evita que las pantallas tengan que conocer el esquema SQL.

## 3. Diagrama de arquitectura

```mermaid
flowchart TB
 subgraph UI[Presentación · Windows Forms / GDI+]
  MF[MainForm]
  LJ[LienzoJuego]
  GP[GestorPantallas]
  PS[Pantallas: menú, juego, perfiles, inventario]
  HUD[HUD y renderizado]
  MF --> LJ
  LJ --> GP
  GP --> PS
  PS --> HUD
 end
 subgraph APP[Servicios de aplicación]
  SG[ServicioGuardado]
  SV[Servicios / Flujo]
 end
 subgraph GAME[Lógica del juego]
  NX[Nexus]
  MJ[MundoJuego]
  EN[Cadete y entidades]
  SYS[Inventario · Misiones · Estadísticas]
  NX --> MJ
  NX --> EN
  NX --> SYS
 end
 subgraph DATA[Persistencia]
  RP[RepositorioJugadores]
  RPART[RepositorioPartidas]
  RLC[Repositorios de logros y configuración]
  CON[ConexionBD]
  SQL[(SQL Server · NexusDB)]
  RP --> CON
  RPART --> CON
  RLC --> CON
  CON --> SQL
 end
 PS --> SV
 SV --> SG
 SG --> NX
 SG --> RP
 SG --> RPART
 RPART -->|DatosPartida / DTO| SG
```

## 4. Flujo de guardado y recuperación

1. El jugador crea/selecciona un perfil mediante la pantalla de perfiles.
2. La interfaz solicita a `ServicioGuardado` crear una partida con la sesión configurada.
3. `Nexus` exporta el estado a un objeto `DatosPartida`, que contiene atributos del cadete, explorador, dificultad, progreso, posición, inventario, misiones, objetivos, zonas y estadísticas.
4. `RepositorioPartidas` ejecuta consultas parametrizadas y operaciones relacionadas dentro de una transacción.
5. Al cargar, el repositorio reconstruye `DatosPartida`; `ServicioGuardado` lo convierte en una sesión mediante `Nexus.Desde(datos)`.
6. La pantalla de juego crea el mundo y continúa desde la posición guardada.

## 5. Reglas de dependencia

- Presentación depende de servicios de aplicación y contratos/modelos, no directamente del detalle del esquema.
- Motor y entidades no dependen de Windows Forms ni de `SqlConnection`.
- Repositorios dependen de modelos de persistencia y del proveedor SQL, no de pantallas.
- La configuración de conexión permanece centralizada en `ConexionBD.cs`; no se distribuyen credenciales.
- Los errores de datos se traducen a mensajes comprensibles y no deben bloquear el hilo de interfaz durante operaciones largas.

## 6. Evolución recomendada

La arquitectura actual ya separa buena parte de estas responsabilidades. La evolución recomendada es incremental: mantener las clases existentes, extraer gradualmente interfaces de repositorio si aumenta la complejidad, encapsular la configuración por entorno y añadir pruebas automatizadas para serialización/mapeo y operaciones de persistencia. No se recomienda reescribir el motor ni introducir un framework gráfico distinto para esta etapa.

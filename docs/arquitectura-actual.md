# Arquitectura actual de NEXUS (base H3 y evolución en el repositorio)

## 1. Propósito y contexto

Este documento describe el estado verificable del código actual de `rdizzFn/NexusV3.1`. NEXUS conserva el dominio del proyecto H3 —cadete, exploradores, energía, estabilidad, anomalías, misiones, objetos y enemigos— y evolucionó a una aplicación gráfica 2D de escritorio en C# con Windows Forms. Esta descripción distingue las clases existentes de las mejoras que todavía son propuestas.

## 2. Tecnologías comprobadas

- C# sobre .NET 10 para Windows (`net10.0-windows`).
- Windows Forms como contenedor de escritorio y sistema de eventos.
- Dibujo 2D mediante GDI+/System.Drawing en el lienzo propio.
- SQL Server mediante ADO.NET y `Microsoft.Data.SqlClient` 5.2.2.
- NAudio 2.2.1 para audio.
- Recursos gráficos y de audio bajo `NexusPOO/Assets`, copiados a la salida de compilación.

## 3. Clases y responsabilidades reales

| Archivo / clase | Responsabilidad comprobada |
|---|---|
| `NexusPOO/Program.cs` | Configura Windows Forms, excepciones globales y arranca `MainForm`. |
| `Presentation/MainForm.cs` | Ventana principal, crea `LienzoJuego`, aplica resolución y pantalla completa, instala servicios y pantalla inicial. |
| `Presentation/LienzoJuego.cs` | Superficie de dibujo y ciclo de actualización/entrada de la experiencia 2D. |
| `Presentation/Flujo.cs` | Navegación de alto nivel y confirmación al salir con cambios sin guardar. |
| `Presentation/Screens/PantallaMenuPrincipal.cs` | Menú con nueva partida, continuar, cargar, configuración, estadísticas, logros, créditos y salida. |
| `Presentation/Screens/PantallaPerfiles.cs` | Selección/creación de perfiles conectados a SQL Server. |
| `Presentation/Screens/PantallaNuevaPartida.cs` | Asistente de tres pasos: identificación del cadete, explorador y dificultad. |
| `Presentation/Screens/PantallaCargarPartida.cs` | Lista, carga y eliminación de partidas guardadas. |
| `Presentation/Screens/PantallaJuego.cs` | Integra sesión y mundo, HUD, entradas y eventos de juego. |
| `Presentation/Screens/PantallaInventario.cs` | Presentación e interacción con inventario. |
| `GameEngine/Nexus.cs` | Núcleo de sesión: cadete, nivel, anomalías, inventario, misiones, estadísticas, dificultad, explorador, zonas, checkpoint y eventos. |
| `GameEngine/MundoJuego.cs` | Simulación en tiempo real: mapa, zonas, movimiento, cámara, hostiles, proyectiles, colisiones y eventos. |
| `Entities/Cadete.cs` | Estado y reglas del personaje: energía, estabilidad, experiencia, escudo, módulos y acciones. |
| `Systems/Inventario.cs` | Objetos y colección de ocho ranuras. |
| `Systems/Misiones.cs` | Misiones, objetivos, progreso, reglas secuenciales y recompensas. |
| `Services/ServicioGuardado.cs` | Orquesta creación, guardado, carga y registro de logros entre motor y repositorios. |
| `Data/ConexionBD.cs` | Único punto de configuración y apertura de conexión SQL Server. |
| `Data/RepositorioJugadores.cs` | Operaciones SQL de perfiles. |
| `Data/RepositorioPartidas.cs` | Persistencia de datos de partida y sus colecciones relacionadas. |
| `Models/DatosGuardado.cs` | DTO de perfil, misión, objetivo, estado de zona, estadísticas y datos completos de partida. |

## 4. Flujo de ejecución

```mermaid
flowchart TD
 A[Program.Main] --> B[MainForm]
 B --> C[LienzoJuego]
 B --> D[Servicios y configuración]
 C --> E[GestorPantallas]
 E --> F[Pantallas WinForms / dibujo 2D]
 F --> G[Nexus: sesión de juego]
 G --> H[MundoJuego: simulación]
 G --> I[Cadete, Inventario, Misiones, Estadísticas]
 F --> J[ServicioGuardado]
 J --> K[Repositorios de datos]
 K --> L[ConexionBD]
 L --> M[(SQL Server NexusDB)]
```

## 5. Funcionalidades existentes

- Menú principal, perfiles, creación de partida, continuar/cargar y eliminar partida.
- Exploración 2D, movimiento, colisiones, zonas, cámara y entidades hostiles.
- Combate, esquiva, escaneo, terminales, objetos y eventos del mundo.
- Energía, estabilidad, escudo, experiencia/rango, inventario y misiones.
- Pausa, configuración de vídeo/audio, estadísticas y logros.
- Persistencia de perfiles, partidas, inventario, misiones, objetivos, estado de zonas, estadísticas y logros mediante repositorios SQL.

## 6. Limitaciones y dependencias actuales

- La conexión SQL depende de una cadena local definida en `NexusPOO/Data/ConexionBD.cs`; cada entorno debe configurar su servidor.
- Crear, listar, guardar y cargar partidas requiere que SQL Server y `NexusDB` estén disponibles. El menú deshabilita acciones de continuar/cargar cuando no hay perfil o conexión.
- El juego puede informar que no se podrá guardar si no existe conexión; el progreso de esa sesión puede perderse al cerrar.
- La prueba integral de cerrar y volver a abrir para verificar la recuperación exacta debe ejecutarse y acompañarse de evidencia; no se da por aprobada solo por inspeccionar el código.
- La arquitectura de presentación, motor y datos está separada por carpetas y servicios, pero algunas responsabilidades de navegación y coordinación se resuelven mediante clases estáticas de servicios.
- La aplicación es de escritorio Windows y apunta a .NET 10; no es una aplicación multiplataforma.

## 7. Archivos de referencia

- `NexusPOO/Program.cs`
- `NexusPOO/NexusPOO.csproj`
- `NexusPOO/Presentation/`
- `NexusPOO/GameEngine/`
- `NexusPOO/Entities/`
- `NexusPOO/Systems/`
- `NexusPOO/Services/`
- `NexusPOO/Data/`
- `NexusPOO/Models/DatosGuardado.cs`
- `Database/`

# NEXUS — Training System (versión 2.0 · videojuego 2D de escritorio)

NEXUS pasó de ser una simulación de consola a un **videojuego 2D de acción y exploración** para Windows
(C# · Windows Forms · GDI+ · SQL Server). Conserva el universo, las reglas y los sistemas originales
(cadete, energía/estabilidad, robots y enemigos, objetos, misión *La anomalía perdida*, realidades IRIS-01/02/03,
terminal de NEXUS) y los convierte en una experiencia en tiempo real con partidas guardadas en base de datos.

> **Estado de la verificación (léelo):** este código se escribió y revisó sin poder compilarlo ni ejecutarlo
> (el entorno de trabajo no tenía .NET ni SQL Server). Sí se verificó por script: balance de llaves, aridad de
> llamadas, referencias a miembros, coherencia entre las columnas de C# y los scripts SQL, accesibilidad de los
> mapas y validez de los archivos de audio. **Lo que no se ha podido comprobar** es la compilación en Visual Studio,
> la ejecución de los scripts en SQL Server y el comportamiento visual en pantalla. Al final hay una
> *lista de pruebas manuales*; si algo falla al compilar o ejecutar, pega el mensaje y se corrige.

---

## 1. Requisitos
* Windows 10/11.
* Visual Studio con la carga de trabajo **Desarrollo de escritorio con .NET** y el SDK de **.NET 10** (el proyecto apunta a `net10.0-windows`).
* **SQL Server** (cualquiera): LocalDB (se instala con Visual Studio), SQL Server Express/Developer, etc.
* Los paquetes NuGet (`Microsoft.Data.SqlClient`, `NAudio`) se restauran solos al abrir la solución.

## 2. Ejecutar el juego
1. Abre `NexusPOO.slnx` en Visual Studio.
2. Configura la base de datos (sección 3).
3. Pulsa **F5**. Los recursos de `NexusPOO/Assets` se copian solos junto al ejecutable.

## 3. Configurar SQL Server
**Scripts** (carpeta `Database/`, en este orden):
| Orden | Archivo | Qué hace |
|---|---|---|
| 1 | `01_CrearBaseDatos.sql` | Crea la base `NexusDB` |
| 2 | `02_CrearTablas.sql` | Tablas, claves primarias/foráneas, restricciones e índices |
| 3 | `03_DatosIniciales.sql` | Exploradores, dificultades y catálogo de logros |
| — | `99_EliminarBaseDatos.sql` | (Opcional, destructivo) borra todo para empezar de cero |

Puedes ejecutarlos en SSMS, en Visual Studio (*Ver → Explorador de objetos de SQL Server* → clic derecho en el servidor → *Nueva consulta*)
o con `sqlcmd -S "(localdb)\MSSQLLocalDB" -i 01_CrearBaseDatos.sql` (y así con 02 y 03). Son idempotentes.

**Cadena de conexión:** solo se cambia en **`NexusPOO/Data/ConexionBD.cs`**, en el campo visible:

```csharp
private static readonly string cadenaConexion =
    @"Server=(localdb)\MSSQLLocalDB;Database=NexusDB;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=15;";
```
Si usas otro servidor (por ejemplo `.\SQLEXPRESS` o usuario/contraseña) cambia únicamente esa línea; el archivo trae ejemplos.
Si la conexión falla, el juego muestra un mensaje claro (servidor no encontrado, base inexistente, login rechazado, tablas que faltan…)
y permite jugar sin guardado; desde **Configuración → Probar conexión** puedes reintentar sin cerrar el juego.

## 4. Guardar y recuperar una partida (paso a paso)
1. Inicia NEXUS → pantalla de **identificación**: crea un perfil de jugador (se guarda en `Jugadores`).
2. **Nueva partida** → datos del cadete → explorador → dificultad → nombre de la partida. La partida se crea en SQL Server.
3. Juega: avanza, gana experiencia, recoge objetos, completa objetivos.
4. **Esc** (pausa) → **Guardar partida** (o `F5`, o la terminal de la base). Se actualizan `Partidas`, `InventarioPartida`, `MisionesPartida`, `ObjetivosPartida`, `EstadoZonas` y `EstadisticasPartida` en una transacción.
5. Cierra NEXUS por completo (si hay cambios sin guardar te pregunta).
6. Vuelve a abrirlo → **Continuar** (última partida) o **Cargar partida** (lista con detalle y opción de eliminar con confirmación).
   Se recuperan nivel, XP, energía, estabilidad, escudo, cargas del módulo, inventario, misiones, estadísticas, casillas ya usadas, enemigos derrotados, zona y **posición exacta**.

## 5. Controles (reasignables en Configuración)
| Acción | Tecla |
|---|---|
| Mover | `W A S D` / flechas |
| Ataque | `J` · `Espacio` · clic izquierdo |
| Descarga NEXUS (a distancia, 6 energía) | `K` · clic derecho |
| Escanear entidad (2 energía) | `Z` |
| Impulso (esquiva, invulnerable un instante) | `Shift` |
| Interactuar / terminal en la base | `E` |
| Inventario · Misiones · Terminal | `I` · `M` · `T` |
| Usar objeto de la barra rápida | `1`–`8` |
| Pausa | `Esc` |
| Guardado rápido · Pantalla completa | `F5` · `F11` / `Alt+Enter` |

## 6. Cómo se relaciona con el juego original
| Original (consola) | Ahora |
|---|---|
| Mapas 30×20 con símbolos `^ ~ # - ⌂ ◆ ⚠ ● ◉ ◇ ✦ ? ▓ ☢ ≈` | Los mismos mapas, ahora recorribles; se añadió `X` (rocas sólidas) para las colisiones. Cruzar `^ ~ # ≈` ralentiza y cuesta energía (3/2/1/1), igual que antes |
| Combate por turnos | Combate en tiempo real con las mismas fórmulas: daño `10 + rango·2 + azar(0-5)`, módulo de ataque `+10`, punto débil `×1.5`, robots `×0.4` con defensa (se reactiva 55%), drenaje, interferencia (−3 estab.), furia (<30% vida) y **Pulso de Anomalía** del jefe cada 3 ataques |
| Rango = XP / 100 | Igual. XP: enemigo 20, robot 15, jefe 60 (× multiplicador de dificultad) |
| Objetos (célula, escudo, módulo, analizador, núcleo, módulo desconocido) | Iguales, con barra rápida 1–8 e inventario de 8 ranuras |
| Menú de acciones (analizar anomalía, diagnóstico, recuperar energía, estabilizar) | **Terminal NEXUS** (base ⌂ o tecla `T`) con los mismos costes y efectos, más viaje entre realidades |
| Eventos aleatorios (objeto, entidad, fuga, sistema dañado, anomalía, información) | Idénticos, disparados al caminar |
| Resonancia NEXUS, nivel 2 por 3 anomalías, estado crítico | Igual, revisado cada segundo |
| Misión *La anomalía perdida* (⚠ → ◆ → entidad → ⌂) | Igual y encadenada; el 3.er objetivo ahora es **derrotar** al Guardián (antes bastaba con sobrevivir al encuentro) |
| — | Nuevo: 3 misiones secundarias, 3 exploradores, 3 dificultades, 10 logros, estadísticas, tutorial, punto de control y reaparición |

El código de consola original se conserva en `Legacy/Program.consola.cs.txt` (fuera de la compilación).

## 7. Estructura del proyecto
```
NexusPOO/
  Program.cs                    Punto de entrada
  Configuration/                Preferencias del jugador y controles
  Models/                       Enumeraciones y DTOs (lo que viaja a SQL Server)
  Entities/                     Cadete, Enemigo, Robot, fábrica de entidades (lógica pura)
  Systems/                      Inventario/objetos, misiones, estadísticas, logros
  GameEngine/                   Nexus (sesión), MundoJuego (simulación, IA, combate, casillas), Zona, Cámara, partículas
  Data/                         ConexionBD.cs + repositorios ADO.NET parametrizados
  Services/                     Audio (NAudio), configuración local, guardado, entrada, registro de errores
  Presentation/                 MainForm, LienzoJuego (bucle y escalado), pantallas, controles propios
    Rendering/                  Sprites, terrenos, mundo, HUD (todo generado con GDI+)
    Screens/                    Splash, carga, perfiles, menú, nueva partida, juego, pausa, inventario, misiones…
  Assets/                       Images/, Audio/Musica/, Audio/Sfx/
Database/                       Scripts SQL + LEEME_BaseDatos.md
Tools/generar_audio.py          Regenera todos los efectos y las músicas procedurales
Legacy/                         Versión de consola original
```
El motor (`GameEngine`, `Entities`, `Systems`) **no depende de ningún control de Windows Forms**: se comunica con la interfaz mediante eventos
(`Nexus.Mensaje`, `MundoJuego.Dialogo`, …). Solo `Presentation` conoce WinForms.

## 8. Recursos y licencias
* **Gráficos:** sprites, terrenos, efectos, HUD y logotipo se dibujan por código (GDI+): no hay archivos de terceros. El fondo de los menús (`fondo_nexus.png`) y el panel (`panel_neon.png`) son los del proyecto original.
* **Audio:** `MusicaMenu.wav`, `Inicio.wav`, `Inicio2.wav` y `DespegueCohete.wav` son los del proyecto original. La música de exploración, la de combate y los 25 efectos están **sintetizados** con `Tools/generar_audio.py` (sin licencias externas).
* **Librerías:** NAudio (MIT) y Microsoft.Data.SqlClient (MIT). **Tipografía:** Bahnschrift / Segoe UI del sistema.

## 9. Lista de pruebas manuales recomendadas
- [ ] La solución compila sin errores (avisos de campos sin usar son normales).
- [ ] Splash → carga → identificación; se crea un perfil y aparece en el menú.
- [ ] *Configuración → Probar conexión* muestra “Conexión correcta”. Con el servidor apagado muestra un mensaje claro y el juego sigue funcionando sin guardado.
- [ ] Nueva partida (3 pasos con validaciones) → tutorial → se puede mover, atacar, esquivar, escanear y usar objetos.
- [ ] Las rocas `X` y el borde del mapa bloquean; montañas/agua ralentizan y cuestan energía.
- [ ] Los robots reducen el daño hasta usar un analizador; el jefe lanza su onda de pulso cada 3 ataques.
- [ ] Completar objetivos de misión → victoria; morir → derrota y reaparición.
- [ ] Guardar → cerrar → continuar: mismo inventario, XP, misiones, posición y casillas consumidas.
- [ ] Salir al menú o cerrar la ventana con cambios sin guardar pregunta antes.
- [ ] Volumen, resolución, pantalla completa y controles se conservan al reiniciar.

## 10. Solución de problemas
* **“No se pudo encontrar o conectar con el servidor SQL”** → revisa `ConexionBD.cs` y que SQL Server esté iniciado (LocalDB: `sqllocaldb start MSSQLLocalDB`).
* **“La base de datos NexusDB no existe / falta una tabla”** → ejecuta los scripts 01, 02 y 03.
* **Sin sonido** → el juego sigue en silencio si no hay dispositivo de audio.
* **Va lento** → baja la resolución de la ventana en Configuración (el juego dibuja a 1280×720 y escala).
* Los errores inesperados se registran en `%AppData%\NexusGame\error.log`.

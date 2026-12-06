# NEXUS — Training System (versión 2.0 · videojuego 2D de escritorio)

NEXUS pasó de ser una simulación de consola a un **videojuego 2D de acción y exploración** para Windows (C# · Windows Forms · GDI+ · SQL Server). Conserva el universo, las reglas y los sistemas originales (cadete, energía/estabilidad, robots y enemigos, objetos, misión *La anomalía perdida*, realidades IRIS-01/02/03 y terminal de NEXUS), convirtiéndolos en una experiencia en tiempo real con partidas guardadas en una base de datos.

<escape>></escape>
> **Estado del proyecto:** NEXUS cuenta con una versión candidata para pruebas externas: **v1.0.0-rc.1**. El proyecto se compiló correctamente en Visual Studio y se publicó un paquete ejecutable en GitHub Releases. La conexión con SQL Server está configurada para el entorno local de desarrollo. Las pruebas externas permitirán identificar errores, problemas de ejecución y aspectos que todavía necesiten mejoras.


## Documentación del proyecto

La documentación de diseño y evolución técnica se encuentra en la carpeta `docs/`:

- [Diseño del juego](docs/diseno-del-juego.md): visión, ciclo principal, mecánicas, wireframes, navegación, experiencia de usuario y alcance.
- [Arquitectura actual](docs/arquitectura-actual.md): clases, funcionalidades y limitaciones verificadas en el código.
- [Arquitectura propuesta](docs/arquitectura-propuesta.md): separación entre presentación, lógica del juego, servicios y acceso a datos.
- [Modelo de datos propuesto](docs/modelo-de-datos-propuesto.md): entidades, relaciones y estrategia de guardado/recuperación con SQL Server.
- [Análisis técnico](docs/analisis-tecnico.md): alternativas, ventajas, desventajas, decisiones, fuentes técnicas y verificación de información.
- [Evidencias](docs/evidencias/README.md): organización de bocetos y capturas de pruebas reales.

Los wireframes incluidos en el documento de diseño son propuestas de distribución; no deben confundirse con capturas de pantallas funcionales. Las pruebas de conexión y recuperación deben respaldarse con evidencias obtenidas al ejecutar el proyecto.


---

## 1. Requisitos

### Para ejecutar la versión publicada
- Windows 10 o Windows 11 de 64 bits.
- **Microsoft .NET 10 Desktop Runtime (x64)** instalado. La publicación RC1 utiliza el modelo *framework-dependent*, por lo que necesita este runtime; no es necesario instalar Visual Studio.
- Descargar y extraer el paquete ejecutable de la versión RC1.
- Para las funciones de guardado y carga, disponer de SQL Server con la base de datos `NexusDB` correctamente configurada y una cadena de conexión válida.

### Para desarrollar o compilar el proyecto
- Visual Studio con la carga de trabajo **Desarrollo de escritorio con .NET**.
- SDK de **.NET 10**.
- SQL Server: LocalDB, SQL Server Express o Developer.
- Los paquetes NuGet (`Microsoft.Data.SqlClient` y `NAudio`) se restauran automáticamente al abrir la solución.

---

## 2. Descargar y ejecutar NEXUS

La versión candidata se encuentra publicada en GitHub:

**[Descargar NEXUS v1.0.0-rc.1](https://github.com/rdizzFn/NexusV3.1/releases/tag/v1.0.0-rc.1)**

Pasos para ejecutar:

1. Entrar al enlace de Releases.
2. Buscar la versión `v1.0.0-rc.1`.
3. Descargar el archivo comprimido del ejecutable.
4. Extraer el contenido en una carpeta.
5. Abrir la carpeta extraída.
6. Ejecutar `NEXUS.exe`.

No es necesario abrir Visual Studio para ejecutar el paquete publicado.

**Importante:** el ejecutable puede iniciarse sin tener Visual Studio instalado. Sin embargo, las funciones que utilizan SQL Server necesitan que la base de datos y la conexión estén configuradas correctamente.

---

## 3. Ejecutar el proyecto desde Visual Studio

Para trabajar con el código fuente:

1. Abrir `NexusPOO.slnx` en Visual Studio.
2. Restaurar los paquetes NuGet si Visual Studio lo solicita.
3. Configurar la conexión con SQL Server (sección 4).
4. Seleccionar la configuración `Debug`.
5. Pulsar **F5** para iniciar el juego.

Los recursos de `NexusPOO/Assets` se copian automáticamente junto al ejecutable.

---

## 4. Configurar SQL Server

La base de datos utilizada por el proyecto se llama `NexusDB`.

### Scripts de base de datos

Los scripts se encuentran en la carpeta `Database/` y deben ejecutarse en este orden:

| Orden | Archivo | Descripción |
|---|---|---|
| 1 | `01_CrearBaseDatos.sql` | Crea la base de datos `NexusDB`. |
| 2 | `02_CrearTablas.sql` | Crea las tablas, claves primarias, claves foráneas, restricciones e índices. |
| 3 | `03_DatosIniciales.sql` | Inserta exploradores, dificultades y catálogo de logros. |
| — | `99_EliminarBaseDatos.sql` | Script opcional y destructivo para eliminar la base de datos. |

Los scripts pueden ejecutarse desde SQL Server Management Studio (SSMS) o desde el Explorador de objetos de SQL Server de Visual Studio.

### Cadena de conexión

La conexión se configura en:

`NexusPOO/Data/ConexionBD.cs`

La cadena de conexión debe corresponder al servidor SQL Server instalado en el equipo donde se ejecutará el programa.

Ejemplo para LocalDB:

```csharp
private static readonly string cadenaConexion =
    @"Server=(localdb)\MSSQLLocalDB;Database=NexusDB;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=15;";
```

Si se utiliza SQL Server Express u otra instancia, se debe modificar el nombre del servidor según la instalación.

**Nota:** la configuración actual de conexión está preparada para el entorno local de desarrollo. Para utilizar todas las funciones de persistencia en otro equipo, será necesario configurar una conexión válida hacia su instancia de SQL Server.

---

## Documentación técnica

- [Persistencia con SQL Server](PERSISTENCIA_SQL_SERVER.md): modelo de datos, scripts, arquitectura, implementación, pruebas y pasos de reproducción.

## 5. Guardar y recuperar una partida

El sistema permite guardar el progreso del jugador y recuperarlo posteriormente.

Flujo de prueba:

1. Iniciar NEXUS y entrar a la pantalla de identificación.
2. Crear un perfil de jugador.
3. Seleccionar **Nueva partida**.
4. Completar los datos del cadete, seleccionar explorador y dificultad, y asignar un nombre a la partida.
5. Jugar, avanzar en la misión, recoger objetos y completar objetivos.
6. Pulsar `Esc` para abrir el menú de pausa y seleccionar **Guardar partida**. También se puede utilizar `F5`.
7. Cerrar el juego.
8. Volver a abrirlo y seleccionar **Continuar** o **Cargar partida**.

Cuando la conexión con SQL Server está disponible, el sistema guarda la información de la partida en las tablas correspondientes, incluyendo progreso, inventario, misiones, objetivos, zonas y estadísticas.

Al recuperar una partida se busca restaurar el progreso anterior del jugador, incluyendo nivel, experiencia, energía, estabilidad, inventario, misiones, enemigos derrotados, zona y posición.

---

## 6. Controles

Los controles pueden reasignarse desde la sección de configuración.

| Acción | Tecla |
|---|---|
| Movimiento | `W A S D` / flechas |
| Ataque | `J` · `Espacio` · clic izquierdo |
| Descarga NEXUS a distancia | `K` · clic derecho |
| Escanear entidad | `Z` |
| Impulso o esquiva | `Shift` |
| Interactuar / terminal en la base | `E` |
| Inventario | `I` |
| Misiones | `M` |
| Terminal | `T` |
| Usar objeto de la barra rápida | `1`–`8` |
| Pausa | `Esc` |
| Guardado rápido | `F5` |
| Pantalla completa | `F11` / `Alt+Enter` |

---

## 7. Características del juego

NEXUS conserva las mecánicas principales de la versión original y las adapta a un entorno gráfico 2D.

| Sistema original | Implementación actual |
|---|---|
| Mapas de 30×20 con símbolos | Mapas recorribles con colisiones y diferentes terrenos. |
| Combate por turnos | Combate en tiempo real. |
| Sistema de rango y experiencia | El rango aumenta según la experiencia obtenida. |
| Objetos y recursos | Inventario y barra rápida de objetos. |
| Menú de acciones | Terminal NEXUS con diferentes opciones y funciones. |
| Eventos aleatorios | Eventos que pueden activarse durante la exploración. |
| Resonancia NEXUS | Sistema de resonancia y estados críticos. |
| Misión *La anomalía perdida* | Misión principal con objetivos encadenados. |

### Contenido adicional
- 3 misiones secundarias.
- 3 exploradores.
- 3 niveles de dificultad.
- 10 logros.
- Sistema de estadísticas.
- Tutorial.
- Puntos de control y reaparición.
- Sistema de guardado y carga de partidas.

El código original de consola se conserva en `Legacy/Program.consola.cs.txt` y no forma parte de la compilación actual.

---

## 8. Estructura del proyecto

```text
NexusPOO/
  Program.cs                    Punto de entrada
  Configuration/                Preferencias del jugador y controles
  Models/                       Enumeraciones y DTOs
  Entities/                     Cadete, enemigos y entidades
  Systems/                       Inventario, objetos, misiones y logros
  GameEngine/                   Motor, mundo, combate, IA y zonas
  Data/                         Conexión y repositorios ADO.NET
  Services/                     Audio, configuración, guardado y registro
  Presentation/                 Formularios y pantallas del juego
    Rendering/                  Sprites, terrenos, mundo y HUD
    Screens/                    Menús, perfiles, pausa, inventario y misiones
  Assets/                       Imágenes y recursos de audio

Database/                       Scripts SQL y documentación
Tools/generar_audio.py          Generación de audio procedural
Legacy/                         Versión original de consola
```

El motor (`GameEngine`, `Entities` y `Systems`) no depende directamente de los controles de Windows Forms. La comunicación con la interfaz se realiza mediante eventos y mecanismos de comunicación internos.

---

## 9. Recursos y licencias

- **Gráficos:** sprites, terrenos, efectos, HUD y logotipo dibujados mediante GDI+. El fondo de los menús (`fondo_nexus.png`) y el panel (`panel_neon.png`) proceden del proyecto original.
- **Audio:** `MusicaMenu.wav`, `Inicio.wav`, `Inicio2.wav` y `DespegueCohete.wav` son recursos del proyecto original. La música de exploración, combate y los efectos adicionales se generan mediante `Tools/generar_audio.py`.
- **Librerías:** NAudio (MIT) y Microsoft.Data.SqlClient (MIT).
- **Tipografía:** Bahnschrift y Segoe UI del sistema.

---

## 10. Guía para pruebas externas (QA)

Esta versión candidata se publica para que otros estudiantes puedan probar el funcionamiento del videojuego e identificar posibles errores antes de una versión final.

### 10.1. Preparación

1. Acceder al enlace de [NEXUS v1.0.0-rc.1](https://github.com/rdizzFn/NexusV3.1/releases/tag/v1.0.0-rc.1).
2. Descargar el archivo `publish.zip`.
3. Extraer todo su contenido en una carpeta.
4. Comprobar que el equipo cumple los requisitos indicados en la sección 1.
5. Ejecutar `NEXUS.exe`.
6. Crear un perfil de prueba y comenzar a probar las funciones disponibles.

El documento [CASOS_DE_PRUEBA_QA.md](CASOS_DE_PRUEBA_QA.md) contiene los casos de prueba detallados, los datos ficticios sugeridos y el formato para registrar los resultados.

Para comprobar las funciones de guardado y carga, también se necesita una instancia de SQL Server con la base de datos `NexusDB` y una cadena de conexión correctamente configurada. Si no se dispone de SQL Server, esas dos pruebas deben marcarse como **No probado**.

### 10.2. Funciones que deben probarse

- Registro e identificación de perfiles.
- Creación de nuevas partidas.
- Selección de explorador y dificultad.
- Movimiento y exploración del mapa.
- Colisiones con obstáculos y terrenos.
- Ataques y combate contra enemigos.
- Uso de objetos e inventario.
- Escaneo de entidades.
- Interacción con terminales.
- Misiones y objetivos.
- Pausa y configuración.
- Guardado y recuperación de partidas, con SQL Server configurado.
- Audio y pantalla completa.

### 10.3. Registro de resultados e incidencias

En el documento de casos de prueba, cada evaluador debe marcar cada prueba con uno de estos estados:

- **Aprobado:** la función se comportó como se esperaba.
- **Fallido:** se presentó un error.
- **No probado:** no fue posible realizar la prueba.

Si una prueba falla, registrar:

- La función que se estaba utilizando.
- Los pasos realizados antes de que apareciera el error.
- El resultado esperado.
- El resultado obtenido.
- Una captura de pantalla, si es posible.

Los errores detectados podrán registrarse mediante la sección **Issues** del repositorio de GitHub.

---

## 11. Lista de pruebas manuales

- [ ] La solución compila sin errores en Visual Studio.
- [ ] Se muestra correctamente la pantalla inicial y la pantalla de identificación.
- [ ] Se puede crear un perfil y acceder al menú principal.
- [ ] Se puede iniciar una nueva partida.
- [ ] Se puede seleccionar explorador y dificultad.
- [ ] El tutorial se muestra correctamente.
- [ ] El jugador puede moverse, atacar, esquivar y escanear.
- [ ] Las rocas `X` y los límites del mapa bloquean el movimiento.
- [ ] Los terrenos especiales producen sus efectos correspondientes.
- [ ] Los enemigos pueden atacar y recibir daño.
- [ ] Se pueden recoger y utilizar objetos.
- [ ] Se pueden consultar las misiones y sus objetivos.
- [ ] Se puede interactuar con las terminales.
- [ ] Se puede pausar y reanudar el juego.
- [ ] Se puede guardar una partida con SQL Server configurado.
- [ ] Se puede cerrar y recuperar una partida guardada.
- [ ] El volumen y las opciones de configuración se conservan al reiniciar.
- [ ] La pantalla completa funciona correctamente.
- [ ] El juego puede ejecutarse desde el paquete publicado.

---

## 12. Solución de problemas

| Problema | Posible solución |
|---|---|
| No se puede iniciar el juego | Comprobar que se extrajeron todos los archivos del paquete publicado y que se utiliza Windows de 64 bits. |
| No se puede conectar con SQL Server | Revisar el nombre de la instancia, la cadena de conexión y que el servicio SQL Server esté iniciado. |
| La base de datos `NexusDB` no existe | Ejecutar los scripts SQL en el orden indicado en la sección 4. |
| Faltan tablas o datos iniciales | Comprobar que se ejecutaron los scripts de creación de tablas y datos iniciales. |
| No hay sonido | Comprobar el dispositivo de audio y el volumen del sistema. |
| El juego funciona lentamente | Reducir la resolución desde la configuración del juego. |
| Aparece un error inesperado | Registrar los pasos realizados y revisar el archivo de errores, si está disponible. |

Los errores inesperados se registran en:

`%AppData%\NexusGame\error.log`

---

## 13. Limitaciones conocidas de la versión RC1

- La conexión con SQL Server depende de la configuración de la instancia y de la cadena de conexión utilizada.
- La base de datos no se instala automáticamente junto con el ejecutable.
- Para utilizar el guardado y la carga en otro equipo, se necesita configurar una conexión válida a SQL Server.
- Esta versión es una candidata para pruebas y todavía puede presentar errores o comportamientos que necesiten ajustes.
- Las pruebas externas permitirán detectar problemas que no se hayan identificado durante el desarrollo.

---

## 14. Compilación y publicación

Para generar una nueva versión del ejecutable desde Visual Studio:

1. Abrir `NexusPOO.slnx`.
2. Seleccionar la configuración `Release`.
3. Compilar el proyecto.
4. Publicar para Windows de 64 bits (`win-x64`).
5. Revisar la carpeta de publicación:

```text
NexusPOO/bin/Release/net10.0-windows/publish/
```

6. Comprimir el contenido de la carpeta `publish` para distribuirlo.
7. Publicar el paquete en la sección **Releases** del repositorio de GitHub.

La versión candidata actual se identifica como:

`v1.0.0-rc.1`

**Repositorio:** https://github.com/rdizzFn/NexusV3.1

**Release RC1:** https://github.com/rdizzFn/NexusV3.1/releases/tag/v1.0.0-rc.1

# Jornada 01 — Engineering Review
## Proyecto individual: NEXUS Training System

**Fecha de la jornada:** 30/11/2026  
**Modalidad:** Presencial  
**Proyecto evaluado:** NEXUS (proyecto individual)  
**Repositorio:** https://github.com/rdizzFn/NexusV3.1

> Este documento desarrolla únicamente las actividades correspondientes al **proyecto individual NEXUS**. No incluye el proyecto semestral grupal.

---

# MISIÓN 01 — Technical Assessment

Se seleccionaron cinco fragmentos que existen en el código actual del repositorio.

## 1. Lógica de programación

**Ubicación:** `NexusPOO/Entities/Cadete.cs`  
**Método:** `PerderEnergiaNoLetal(double cantidad)`

```csharp
public double PerderEnergiaNoLetal(double cantidad)
{
    double perdida = cantidad;
    if (perdida > Energia - 1) perdida = Energia - 1;
    if (perdida < 0) perdida = 0;
    Energia -= perdida;
    return perdida;
}
```

**Explicación:** el método calcula cuánta energía puede perder el cadete sin llegar a morir. Utiliza una variable, dos condiciones y una operación matemática para limitar la pérdida.

**Importancia:** permite aplicar daños ambientales o efectos que reducen energía sin dejar al personaje con cero energía. También devuelve la cantidad realmente descontada.

## 2. Arreglos o colecciones

**Ubicación:** `NexusPOO/Systems/Inventario.cs`  
**Clase:** `Inventario`

```csharp
private readonly List<Objeto> objetos = new List<Objeto>();

public int Cantidad { get { return objetos.Count; } }

public bool Agregar(Objeto objeto)
{
    if (objeto == null || EstaLleno) return false;
    objetos.Add(objeto);
    return true;
}

public bool Eliminar(Objeto objeto)
{
    return objetos.Remove(objeto);
}
```

**Explicación:** se utiliza una colección genérica `List<Objeto>` para almacenar los objetos que recoge el jugador. La lista permite agregar, consultar y eliminar elementos.

**Importancia:** el inventario necesita administrar varios objetos durante la partida. La colección facilita controlar su cantidad y aplicar el límite de capacidad.

## 3. Programación orientada a objetos

**Ubicación:** `NexusPOO/Entities/Cadete.cs`

```csharp
public class Cadete : Personaje
{
    public int Edad { get; set; }
    public string Realidad { get; set; }

    public Cadete(string nombre, int edad, string realidad,
                  double energia, double estabilidad)
        : base(nombre, energia, 100)
    {
        Edad = edad;
        Realidad = realidad;
        Estabilidad = estabilidad;
    }

    public override double RecibirDano(double cantidad)
    {
        if (cantidad < 0) cantidad = 0;
        UltimoAbsorbido = 0;
        if (Escudo > 0)
        {
            double absorbido = Math.Min(Escudo, cantidad);
            Escudo -= absorbido;
            cantidad -= absorbido;
            UltimoAbsorbido = absorbido;
        }
        return base.RecibirDano(cantidad);
    }
}
```

**Explicación:** `Cadete` hereda de la clase base `Personaje`, reutiliza sus características y agrega propiedades propias. También sobrescribe el método `RecibirDano` para aplicar el comportamiento específico del cadete.

**Importancia:** la herencia permite compartir características entre los personajes del juego y mantener reglas particulares para cada tipo de entidad. *(El fragmento de `RecibirDano` se muestra de forma resumida; el método completo está en el archivo indicado.)*

## 4. Formularios y eventos en Windows Forms

**Ubicación:** `NexusPOO/Presentation/MainForm.cs` y `NexusPOO/Presentation/LienzoJuego.cs`

```csharp
public class MainForm : Form
{
    private readonly LienzoJuego lienzo;

    public MainForm()
    {
        Text = "NEXUS — Training System";
        lienzo = new LienzoJuego();
        Controls.Add(lienzo);
    }
}
```

En el control personalizado `LienzoJuego` se reciben eventos de teclado:

```csharp
protected override void OnKeyDown(KeyEventArgs e)
{
    e.Handled = true;
    Keys k = e.KeyCode;
    Servicios.Entrada.Pulsar(k);
    Servicios.Pantallas.TeclaAbajo(k);
}
```

**Explicación:** `MainForm` es la ventana principal de Windows Forms y contiene el control `LienzoJuego`, que dibuja el juego. El método `OnKeyDown` recibe las teclas presionadas y las comunica al sistema de entrada y a la pantalla activa.

**Importancia:** conecta la interfaz con las acciones del jugador y permite controlar el videojuego mediante teclado. NEXUS utiliza un control de dibujo personalizado en lugar de construir toda la interfaz con botones estándar.

## 5. Integración de C# con SQL Server

**Ubicación:** `NexusPOO/Data/RepositorioPartidas.cs`  
**Método:** `Guardar(DatosPartida d)`

```csharp
public static void Guardar(DatosPartida d)
{
    if (d.PartidaId <= 0) { Crear(d); return; }

    using (SqlConnection cn = ConexionBD.Abrir())
    using (SqlTransaction tx = cn.BeginTransaction())
    {
        try
        {
            string set = "JugadorId=@JugadorId, NombrePartida=@NombrePartida, ExploradorId=@ExploradorId, DificultadId=@DificultadId, " +
                "NombreCadete=@NombreCadete, Edad=@Edad, RealidadOrigen=@RealidadOrigen, Nivel=@Nivel, Experiencia=@Experiencia, " +
                "Energia=@Energia, EnergiaMaxima=@EnergiaMaxima, Estabilidad=@Estabilidad, Escudo=@Escudo, CargasModulo=@CargasModulo, " +
                "Anomalias=@Anomalias, ResonanciaActivada=@ResonanciaActivada, GuardianActivado=@GuardianActivado, " +
                "GuardianDerrotado=@GuardianDerrotado, ZonaGuardian=@ZonaGuardian, ZonaActual=@ZonaActual, PosX=@PosX, PosY=@PosY, " +
                "CheckpointZona=@CheckpointZona, CheckpointX=@CheckpointX, CheckpointY=@CheckpointY, TiempoJugadoSeg=@TiempoJugadoSeg, " +
                "Estado=@Estado, FechaModificacion=SYSDATETIME()";
            using (SqlCommand cmd = new SqlCommand(
                "UPDATE dbo.Partidas SET " + set +
                " WHERE PartidaId=@PartidaId", cn, tx))
            {
                ParametrosCabecera(cmd, d);
                cmd.Parameters.AddWithValue("@PartidaId", d.PartidaId);
                if (cmd.ExecuteNonQuery() == 0)
                    throw new ErrorBaseDatos("La partida ya no existe.");
            }

            BorrarHijos(cn, tx, d.PartidaId);
            EscribirHijos(cn, tx, d);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }
}
```

**Explicación:** el repositorio utiliza ADO.NET y `Microsoft.Data.SqlClient` para conectarse a SQL Server. Al guardar una partida existente, actualiza sus datos y vuelve a escribir la información relacionada dentro de una transacción. Si ocurre un error, realiza `Rollback` para evitar dejar el guardado a medias.

**Importancia:** permite conservar el progreso del jugador y recuperarlo después. El método completo, con sus consultas parametrizadas, está en el archivo indicado.

**Estado técnico:** la integración y los métodos de guardado/carga están implementados en el código. La cadena de conexión del repositorio está configurada para una instancia local concreta; por eso, la ejecución en otro equipo necesita adaptar la conexión. La presencia del código no sustituye una prueba real de conexión y recuperación.

---

# MISIÓN 02 — Database Assessment

## 1. Tablas identificadas

Según `Database/02_CrearTablas.sql`, NEXUS define 12 tablas:

- `Jugadores`
- `Partidas`
- `Exploradores`
- `Dificultades`
- `InventarioPartida`
- `MisionesPartida`
- `ObjetivosPartida`
- `EstadoZonas`
- `EstadisticasPartida`
- `Logros`
- `LogrosJugador`
- `ConfiguracionJugador`

## 2. Matriz de operaciones CRUD

La matriz indica las operaciones que aparecen implementadas en los scripts y repositorios del proyecto. **No significa que todas hayan sido verificadas en una ejecución real de la base de datos.**

| Tabla | Create | Read | Update | Delete |
|---|---|---|---|---|
| Jugadores | Sí | Sí | Sí (último acceso) | Sí |
| Partidas | Sí | Sí | Sí (guardado) | Sí |
| Exploradores | Sí (datos iniciales) | Sí | Sí (script MERGE) | N/A |
| Dificultades | Sí (datos iniciales) | Sí | Sí (script MERGE) | N/A |
| InventarioPartida | Sí | Sí | Sí (se reemplaza al guardar) | Sí (al guardar/eliminar partida) |
| MisionesPartida | Sí | Sí | Sí (se reemplaza al guardar) | Sí (al guardar/eliminar partida) |
| ObjetivosPartida | Sí | Sí | Sí (se reemplaza al guardar) | Sí (por cascada o al reemplazar misiones) |
| EstadoZonas | Sí | Sí | Sí (se reemplaza al guardar) | Sí |
| EstadisticasPartida | Sí | Sí | Sí (se reemplaza al guardar) | Sí |
| Logros | Sí (datos iniciales) | Sí | Sí (script MERGE) | N/A |
| LogrosJugador | Sí (desbloqueo) | Sí | N/A | Sí (por eliminación del jugador) |
| ConfiguracionJugador | Sí | Sí | Sí (guardar configuración) | Sí (por eliminación del jugador) |

**Aclaraciones:**
- `N/A` significa que la operación no es necesaria para el funcionamiento normal del catálogo.
- Las tablas de detalle de una partida se actualizan mediante una estrategia de reemplazo: se eliminan sus registros anteriores y se insertan los datos actuales dentro de una transacción.
- La eliminación de un jugador o una partida puede eliminar registros relacionados mediante las claves foráneas con eliminación en cascada.
- Los catálogos de exploradores, dificultades y logros se cargan o actualizan mediante el script `03_DatosIniciales.sql`.

## 3. Guardar y continuar una partida

En el código se identifican estas operaciones:

- `RepositorioPartidas.Crear()`: inserta una partida nueva y sus datos relacionados.
- `RepositorioPartidas.Guardar()`: actualiza una partida existente y reemplaza los datos asociados usando una transacción.
- `RepositorioPartidas.Cargar()`: recupera los datos de la partida, el inventario, las misiones, los objetivos, las zonas y las estadísticas.
- `RepositorioPartidas.UltimaPartida()`: obtiene la partida modificada más recientemente para la opción **Continuar**.
- `RepositorioPartidas.Listar()`: obtiene las partidas de un jugador.

La opción **Continuar** está conectada con `Flujo.Continuar()`, que consulta la última partida del perfil activo y solicita cargarla.

**Verificación pendiente:** para confirmar el funcionamiento de extremo a extremo hay que ejecutar NEXUS con SQL Server iniciado, crear un perfil, comenzar una partida, guardar, cerrar el juego y utilizar **Continuar** para comprobar que se restaura el progreso. No se marca esta prueba como aprobada solo por revisar el código.

## 4. Mejoras pendientes de base de datos

1. Probar guardado y recuperación completa en el equipo donde está instalada la instancia SQL Server.
2. Evitar depender de un nombre de servidor local fijo; configurar la cadena para cada entorno.
3. Preparar una configuración segura de conexión para otros equipos, sin incluir contraseñas en el repositorio.
4. Definir y probar una política de copias de seguridad de `NexusDB`.
5. Probar fallos durante el guardado para confirmar que las transacciones mantienen la integridad.
6. Validar el comportamiento cuando SQL Server no está disponible y comunicar claramente qué funciones de persistencia quedan deshabilitadas.

---

# MISIÓN 03 — Infrastructure Request

## 1. Componentes que necesitan instalarse

NEXUS es actualmente un videojuego de escritorio, no una aplicación web ni un sistema cliente-servidor con un servidor de lógica propio.

**En las computadoras de los usuarios:**
- Sistema operativo Windows 10/11 de 64 bits.
- Ejecutable publicado de NEXUS.
- Microsoft .NET 10 Desktop Runtime (x64), requerido por la publicación framework-dependent.

**En el servidor virtual:**
- Motor de base de datos Microsoft SQL Server.
- Base de datos `NexusDB`, creada mediante los scripts del repositorio.
- Herramientas de administración y mantenimiento, como SQL Server Management Studio (SSMS), instaladas en el servidor o en un equipo administrador.
- Servicio de copias de seguridad de la base de datos.

No es necesario instalar el videojuego ni Visual Studio en el servidor de base de datos.

## 2. Sistema operativo y software solicitado

**Propuesta inicial:**
- Sistema operativo: Windows Server 2022 Standard.
- Motor de base de datos: Microsoft SQL Server 2022 Express para un entorno pequeño de pruebas.
- Administración: SQL Server Management Studio (SSMS).
- Conectividad: TCP/IP habilitado para la instancia SQL Server.

**Versión realmente identificada en el proyecto:** el código utiliza `Microsoft.Data.SqlClient 5.2.2` para conectarse a SQL Server, pero los archivos del repositorio no fijan una versión concreta del motor SQL Server. Por tanto, SQL Server 2022 Express es una propuesta de infraestructura, no una versión cuya instalación ya esté demostrada.

## 3. Recursos estimados

| Recurso | Solicitud inicial |
|---|---:|
| vCPU | 2 |
| RAM | 4 GB |
| Almacenamiento | 60 GB SSD |
| Red | 1 interfaz de red virtual en LAN |

## 4. Conexión de usuarios y aplicaciones

1. NEXUS se ejecuta localmente en cada computadora Windows.
2. La aplicación se conecta al servidor de base de datos mediante ADO.NET (`Microsoft.Data.SqlClient`).
3. La comunicación se realiza por la red local mediante TCP/IP hacia el puerto configurado de SQL Server (habitualmente 1433 para una instancia predeterminada).
4. El firewall debe permitir el acceso únicamente desde las computadoras autorizadas.
5. Se debe configurar una cadena de conexión que apunte al servidor virtual y utilizar una cuenta con permisos limitados a la base `NexusDB`.

La cadena actual del proyecto utiliza autenticación integrada de Windows y apunta a una instancia local de desarrollo. Para conectarse desde otros equipos habrá que ajustar el servidor y definir un método de autenticación válido para la red. No se deben publicar usuarios ni contraseñas en GitHub.

## 5. Justificación de los recursos

La propuesta de 2 vCPU, 4 GB de RAM y 60 GB SSD es una estimación inicial para alojar únicamente la base de datos de un videojuego de escritorio y atender a un grupo pequeño de evaluadores.

La carga esperada es reducida: se almacenan perfiles, partidas, inventarios, misiones, estadísticas, logros y configuraciones. El ejecutable y el procesamiento del videojuego permanecen en las computadoras de los usuarios, por lo que el servidor se dedica principalmente a las operaciones de persistencia.

Si aumenta la cantidad de usuarios o el volumen de datos, los recursos deberán revisarse mediante pruebas de carga y monitoreo.

---

## Estado general de la revisión

| Área | Estado |
|---|---|
| Lógica, colecciones y POO | Implementadas en el código |
| Interfaz y eventos Windows Forms | Implementados |
| Integración con SQL Server | Implementada en el código; conexión dependiente del entorno |
| Modelo y tablas de base de datos | Definidos mediante scripts |
| Guardar y continuar | Implementado en el código; falta completar la prueba real de extremo a extremo |
| Infraestructura | Solicitud preliminar propuesta; no desplegada |

**Conclusión:** NEXUS cuenta con una estructura de videojuego 2D de escritorio, sistemas de juego y persistencia mediante SQL Server. Para avanzar a una implementación externa se debe validar el guardado y la recuperación en un entorno real, adaptar la conexión al servidor que se asigne y probar el ejecutable desde otra computadora.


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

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

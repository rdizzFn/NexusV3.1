# Análisis técnico de la evolución de NEXUS

## 1. Contexto y criterios

La decisión técnica debe conservar el proyecto H3 y su evolución real: NEXUS ya cuenta con una aplicación 2D de escritorio, lógica de juego separada, pantallas, servicios de guardado y repositorios SQL. Se comparan alternativas considerando mantenibilidad, viabilidad, experiencia del jugador, compatibilidad con el código y esfuerzo de implementación.

## 2. Alternativas evaluadas

### Interfaz gráfica

| Alternativa | Ventajas | Desventajas | Evaluación |
|---|---|---|---|
| Windows Forms + dibujo GDI+/System.Drawing | Ya está integrada; conserva `MainForm`, `LienzoJuego`, pantallas y renderizadores; bajo costo de transición. | No es un motor de videojuegos especializado; animación y renderizado complejo requieren trabajo manual. | **Recomendada:** coincide con la restricción de la materia y el código actual. |
| WPF | Buen sistema de composición, estilos, binding y escalado. | Migración de controles y renderizado; no aporta beneficio suficiente para esta etapa. | No recomendada para la evolución inmediata. |
| Motor externo (Unity/MonoGame) | Herramientas especializadas para escenas, sprites y animación. | Cambia el stack y exige migrar entrada, ciclo de juego, UI y recursos; aumenta alcance y riesgo. | Alternativa futura solo si el alcance gráfico supera las capacidades actuales y se autoriza el cambio. |

### Persistencia

| Alternativa | Ventajas | Desventajas | Evaluación |
|---|---|---|---|
| SQL Server + ADO.NET (`Microsoft.Data.SqlClient`) | Ya está implementado; consultas parametrizadas, transacciones y relaciones relacionales. | Requiere servidor e instalación/configuración por equipo. | **Recomendada:** es la tecnología prevista y está conectada a los repositorios actuales. |
| Archivos JSON locales | Sencillos para prototipos y uso sin servidor. | No ofrecen por sí solos integridad relacional ni consulta multiusuario; duplicaría el mecanismo de guardado. | No sustituir la persistencia SQL en esta etapa. |
| Entity Framework Core | Reduce código repetitivo y ofrece migraciones/ORM. | Requiere incorporar y validar un nuevo enfoque; repositorios ADO.NET existentes ya cumplen la función. | Posible evaluación posterior, no necesaria para cumplir el objetivo actual. |

### Organización del código

| Alternativa | Ventajas | Desventajas | Evaluación |
|---|---|---|---|
| Mantener carpetas y servicios existentes con límites claros | Aprovecha código probado y evita reescritura. | Algunas clases estáticas concentran coordinación. | **Recomendada** para la fase actual. |
| Reescritura completa por capas/proyectos | Límites más estrictos y pruebas más aisladas. | Costo elevado y riesgo de regresiones; no es necesario para la entrega. | Evolución gradual si crece el proyecto. |

## 3. Decisiones recomendadas

1. Mantener C# .NET 10, Windows Forms y renderizado 2D existente.
2. Conservar `Nexus` y `MundoJuego` como núcleo de reglas y simulación, evitando que dependan de formularios.
3. Mantener las pantallas como responsables de presentación y entrada, delegando persistencia a `ServicioGuardado`.
4. Mantener ADO.NET y SQL Server para perfiles y partidas; centralizar la conexión en `ConexionBD.cs`.
5. Seguir usando `DatosPartida` como transferencia entre el estado del juego y los repositorios.
6. Validar el guardado con transacciones y consultas parametrizadas; añadir pruebas de integración para creación, actualización, carga y eliminación.
7. No afirmar que la prueba de supervivencia está aprobada hasta comparar datos antes del cierre y después de reabrir.

## 4. Relación entre propuesta y código real

| Necesidad de diseño | Código existente |
|---|---|
| Ventana y experiencia de escritorio | `Program.cs`, `Presentation/MainForm.cs` |
| Menú y navegación | `PantallaMenuPrincipal.cs`, `Flujo.cs`, gestor de pantallas |
| Perfil y selección de jugador | `PantallaPerfiles.cs`, `RepositorioJugadores.cs` |
| Nueva partida | `PantallaNuevaPartida.cs`, `Nexus.cs` |
| Exploración 2D | `PantallaJuego.cs`, `MundoJuego.cs`, `Zona.cs`, renderizadores |
| Personaje y supervivencia | `Cadete.cs`, `Personaje.cs` |
| Inventario y misiones | `Systems/Inventario.cs`, `Systems/Misiones.cs` |
| Guardar y recuperar | `ServicioGuardado.cs`, `DatosGuardado.cs`, `RepositorioPartidas.cs` |
| Base de datos | `ConexionBD.cs` y scripts de `Database/` |

## 5. Fuentes técnicas consultadas

Las siguientes fuentes oficiales respaldan las decisiones sobre el stack y las APIs. Son referencias técnicas generales; la descripción de las clases NEXUS se verificó directamente contra los archivos del repositorio.

- Microsoft Learn — Windows Forms: https://learn.microsoft.com/dotnet/desktop/winforms/
- Microsoft Learn — .NET 10: https://learn.microsoft.com/dotnet/core/whats-new/dotnet-10/overview
- Microsoft Learn — ADO.NET: https://learn.microsoft.com/dotnet/framework/data/adonet/
- Microsoft Learn — Parámetros de comandos y procedimientos: https://learn.microsoft.com/dotnet/framework/data/adonet/configuring-parameters-and-parameter-data-types
- Microsoft Learn — Transacciones locales ADO.NET: https://learn.microsoft.com/dotnet/framework/data/adonet/local-transactions
- Microsoft Learn — Microsoft.Data.SqlClient: https://learn.microsoft.com/sql/connect/ado-net/introduction-microsoft-data-sqlclient-namespace

## 6. Verificación de información obtenida con IA

La IA puede ayudar a estructurar alternativas, explicar conceptos o proponer diagramas, pero no se toma como fuente única de los hechos del proyecto. Para evitar información inventada, se aplicó el siguiente criterio:

1. Las clases, rutas, métodos y tecnologías descritas como existentes se contrastan con el árbol y los archivos de `NexusV3.1`.
2. Los nombres de tablas y el orden de scripts se contrastan con `Database/02_CrearTablas.sql`, los scripts de instalación y el README.
3. Las recomendaciones se distinguen de las funcionalidades implementadas; una propuesta no se presenta como código terminado.
4. Las afirmaciones técnicas generales se apoyan en documentación oficial de Microsoft enlazada arriba.
5. Los diagramas representan las relaciones y dependencias observadas o propuestas, no sustituyen la inspección del código ni una prueba de ejecución.

**Limitación de verificación:** esta documentación es una revisión estática del repositorio. No constituye una prueba de compilación, conexión SQL ni recuperación real de partidas. Esas verificaciones deben registrarse con resultados y evidencias cuando se ejecuten.

## 7. Conclusión

La evolución propuesta es viable porque la mayor parte de la estructura requerida ya existe: Windows Forms aloja la experiencia, el motor mantiene las reglas y ADO.NET persiste perfiles y partidas en SQL Server. El trabajo futuro debe concentrarse en validar el flujo completo, mejorar la configuración por entorno, documentar pruebas reproducibles y extender el contenido sin romper la separación actual.

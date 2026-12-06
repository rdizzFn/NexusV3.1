# NEXUS — Casos de prueba QA (RC1)

**Versión:** v1.0.0-rc.1  
**Tipo de prueba:** Pruebas funcionales y de ejecución  
**Proyecto:** NEXUS Training System

## 1. Objetivo

Comprobar que las principales funciones de NEXUS funcionan correctamente y detectar errores antes de publicar una versión final.

## 2. Datos de prueba

No se entregan cuentas ni credenciales predefinidas. Cada evaluador puede crear un perfil de prueba desde el propio juego.

- **Nombre sugerido del perfil:** `QA_Explorador_01`
- **Nombre sugerido de la partida:** `Prueba_RC1`
- Utilizar datos ficticios y no información personal.
- Para probar guardado y carga, se necesita SQL Server con `NexusDB` configurada y una cadena de conexión válida.
- Si no se dispone de SQL Server, se pueden probar las funciones del juego que no requieren persistencia y marcar guardado/carga como **No probado**.

## 3. Casos de prueba

| ID | Prueba | Resultado esperado |
|---|---|---|
| QA-01 | Ejecutar `NEXUS.exe` | El juego inicia sin errores. |
| QA-02 | Crear un perfil | El perfil se registra correctamente. |
| QA-03 | Iniciar una nueva partida | Se muestra la configuración inicial de la partida. |
| QA-04 | Seleccionar explorador y dificultad | Se aplican las opciones seleccionadas. |
| QA-05 | Mover al personaje | El personaje responde a las teclas de movimiento. |
| QA-06 | Atacar a un enemigo | El ataque se ejecuta y produce daño. |
| QA-07 | Esquivar | El personaje realiza el impulso. |
| QA-08 | Escanear una entidad | Se muestra la información correspondiente. |
| QA-09 | Recoger y utilizar objetos | Los objetos se incorporan al inventario y pueden utilizarse. |
| QA-10 | Consultar misiones | Se muestran los objetivos y el progreso. |
| QA-11 | Interactuar con una terminal | Se abre la interfaz correspondiente. |
| QA-12 | Pausar el juego | Se muestra el menú de pausa. |
| QA-13 | Guardar una partida | El progreso se almacena correctamente si SQL Server está configurado. |
| QA-14 | Cargar una partida | Se recupera el progreso guardado. |
| QA-15 | Cambiar la configuración | Las opciones seleccionadas se aplican correctamente. |
| QA-16 | Activar pantalla completa | El juego se muestra en pantalla completa. |

## 4. Registro de resultados

Para cada prueba se debe indicar uno de estos estados:

- **Aprobado:** la función trabaja como se esperaba.
- **Fallido:** la función presenta un error.
- **No probado:** no se pudo realizar la prueba.

## 5. Reporte de incidencias

Cuando una prueba falle, registrar:

- ID de la prueba.
- Descripción del problema.
- Pasos para reproducirlo.
- Resultado esperado.
- Resultado obtenido.
- Captura de pantalla, si es posible.

## 6. Observaciones

Las pruebas de guardado y carga requieren que SQL Server esté instalado y que la conexión con `NexusDB` funcione correctamente.

Los resultados deben corresponder a pruebas realmente realizadas. No marcar como aprobada una función que todavía no se haya comprobado.

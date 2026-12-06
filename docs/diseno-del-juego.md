# Diseño del videojuego NEXUS

## 1. Visión del juego

NEXUS es un videojuego de escritorio 2D de acción, exploración y ciencia ficción. El jugador controla a un cadete que explora zonas de realidades IRIS, investiga anomalías, se enfrenta a entidades hostiles y cumple misiones relacionadas con la anomalía y el núcleo de resonancia.

La experiencia parte del proyecto H3: se conservan el universo narrativo, el cadete, la energía y estabilidad, los exploradores, los objetos, las misiones, los enemigos y la progresión. La evolución gráfica convierte la antigua interacción basada en texto en una experiencia visual en tiempo real, con mapa, personajes, animaciones, HUD, efectos, audio y pantallas navegables.

El jugador tendrá tres motivaciones principales: descubrir qué ocurre en las zonas IRIS, mejorar su capacidad para sobrevivir y completar objetivos para avanzar en la misión principal. La persistencia de perfiles y partidas permite continuar el progreso en sesiones posteriores.

## 2. Ciclo principal de juego

```mermaid
flowchart TD
 A[Iniciar NEXUS] --> B[Seleccionar o crear perfil]
 B --> C{¿Continuar partida?}
 C -- Sí --> D[Cargar partida guardada]
 C -- No --> E[Nueva partida: cadete, explorador y dificultad]
 D --> F[Explorar zona IRIS]
 E --> F
 F --> G[Encontrar recursos, anomalías y hostiles]
 G --> H[Combatir, esquivar, escanear o interactuar]
 H --> I[Actualizar energía, inventario y objetivos]
 I --> J{¿Objetivos completados?}
 J -- No --> F
 J -- Sí --> K[Recibir progreso y recompensas]
 K --> L[Guardar partida]
 L --> M{¿Continuar explorando?}
 M -- Sí --> F
 M -- No --> N[Salir conservando el progreso]
```

La partida se desarrolla en ciclos cortos de exploración, decisión y consecuencia. El jugador recorre el mapa, administra recursos, responde a amenazas y realiza acciones que actualizan los objetivos. Al completar objetivos recibe experiencia y recompensas. Puede guardar desde las opciones de pausa o el acceso rápido disponible.

## 3. Mecánicas y reglas

### Exploradores y cadete
El jugador crea la identidad del cadete (nombre, edad y realidad de origen), selecciona uno de los exploradores disponibles y elige dificultad. Los exploradores tienen atributos base que afectan la experiencia inicial. El cadete conserva energía, estabilidad, experiencia/rango, escudo, cargas de módulo y estado de acción.

### Mundo y mapas
La exploración se realiza en zonas 2D con casillas, obstáculos, terrenos especiales y elementos interactivos. El mapa actual se gestiona desde `MundoJuego`, que controla posición, cámara, colisiones, zonas, entidades y eventos. El estado de ciertos elementos del mundo se registra para conservar cambios entre sesiones.

### Energía y estabilidad
La energía representa la capacidad de supervivencia. Recibir daño, atravesar ciertos terrenos o realizar acciones puede consumirla; los objetos y puntos de recuperación permiten restaurarla. La estabilidad representa el estado del enlace con la realidad y puede aumentar o disminuir según las acciones. El escudo absorbe parte del daño y las cargas del módulo habilitan acciones especiales. La interfaz debe mostrar estos valores de forma permanente y legible.

### Combate y exploración
El jugador se mueve, ataca, esquiva con impulso y escanea entidades. El escaneo proporciona información táctica y puede revelar puntos débiles. Los enemigos responden mediante ataques y patrones; el guardián tiene estados propios. Las acciones deben producir señales visuales y sonoras.

### Misiones y progresión
Las misiones contienen objetivos identificados por claves. Algunas avanzan en orden secuencial. El progreso de los objetivos se actualiza por eventos del juego. Al completar una misión se entregan recompensas de experiencia y, cuando corresponda, objetos. El rango del cadete aumenta con la experiencia.

### Inventario
El inventario tiene ocho ranuras, asociadas a las teclas 1–8. Los objetos actuales incluyen célula de energía, escudo, módulo de ataque, analizador, núcleo de resonancia y módulo desconocido. Cada objeto muestra nombre, descripción y efecto. El inventario debe comunicar claramente cuándo está lleno y qué objeto se ha recogido o utilizado.

## 4. Diseño de pantallas y navegación

Los siguientes wireframes son propuestas funcionales de distribución, no capturas de interfaces ya implementadas. La aplicación actual ya contiene pantallas equivalentes; los bocetos sirven como referencia para mantener una jerarquía visual coherente.

### 4.1 Menú principal

```text
┌──────────────────────────────────────────────────────────────────┐
│                         N E X U S                                │
│                   TRAINING SYSTEM · IRIS                          │
│                                                                  │
│  [ NUEVA PARTIDA ]          [ CONTINUAR ]                         │
│  [ CARGAR PARTIDA ]         [ CAMBIAR JUGADOR ]                   │
│  [ ESTADÍSTICAS ]           [ LOGROS ]                            │
│  [ CONFIGURACIÓN ]          [ CRÉDITOS ]                          │
│                                                                  │
│                                           [ SALIR DEL JUEGO ]     │
│  Estado SQL: CONECTADO / NO DISPONIBLE                            │
└──────────────────────────────────────────────────────────────────┘
```

Elementos: identidad visual NEXUS, acciones principales, acceso a perfil, indicadores de disponibilidad de guardado y salida. Navegación: Nueva partida abre el asistente de tres pasos; Continuar carga la última partida; Cargar abre la lista de partidas; las opciones secundarias abren sus pantallas.

### 4.2 Exploración / mapa

```text
┌──────────────────────────────────────────────────────────────────┐
│ IRIS-01 · SECTOR MONTAÑOSO                    OBJETIVO: INVESTIGAR │
│                                                                  │
│ ┌──────────────────────────────────────────────┐ ┌─────────────┐ │
│ │                                              │ │ ENERGÍA  78 │ │
│ │             MAPA 2D / CÁMARA                 │ │ ESTAB.   92 │ │
│ │       cadete · terreno · hostiles            │ │ ESCUDO   25 │ │
│ │       recursos · terminales                  │ │ RANGO     2 │ │
│ │                                              │ └─────────────┘ │
│ └──────────────────────────────────────────────┘ ┌─────────────┐ │
│ │ MISIÓN ACTUAL: Analizar la anomalía           │ │ INVENTARIO  │ │
│ │ [1] Célula [2] Escudo [3] Analizador ...      │ │ 1 2 3 4 5  │ │
│ └──────────────────────────────────────────────┘ └─────────────┘ │
│ WASD mover · Espacio atacar · Shift impulso · E interactuar      │
│ F5 guardar · ESC pausa                                           │
└──────────────────────────────────────────────────────────────────┘
```

Elementos: mundo 2D como área dominante, HUD de recursos, misión activa, inventario rápido y ayuda de controles. Navegación: ESC abre pausa; interacción con terminales abre diálogos; el menú de pausa permite guardar, cargar, configuración o volver al menú.

### 4.3 Misiones

```text
┌──────────────────────────────────────────────────────────────────┐
│                         REGISTRO DE MISIONES                     │
│ [ PRINCIPAL ] [ SECUNDARIAS ]                                    │
│                                                                  │
│ LA ANOMALÍA PERDIDA                         EN PROGRESO           │
│ Investiga el fenómeno detectado en IRIS-01                       │
│                                                                  │
│ [✓] Localizar el sector                                         │
│ [ ] Analizar la anomalía                  0 / 1                  │
│ [ ] Recuperar el núcleo de resonancia    0 / 1                  │
│ [ ] Neutralizar la entidad               0 / 1                  │
│                                                                  │
│ Recompensa: experiencia y objeto                                 │
│                                      [ VOLVER A EXPLORAR ]       │
└──────────────────────────────────────────────────────────────────┘
```

Elementos: título, descripción, estado, objetivos con progreso y recompensa. Navegación: se consulta desde el HUD/pausa o desde el acceso de misiones; volver devuelve a la pantalla anterior sin perder el estado.

### 4.4 Exploradores / inventario

```text
┌──────────────────────────────────────────────────────────────────┐
│                    EXPLORADOR E INVENTARIO                       │
│                                                                  │
│ EXPLORADOR                 ESTADO DEL CADETE                      │
│ [ TARJETA / RETRATO ]      Energía       ███████░ 78              │
│ Nombre y descripción       Estabilidad   █████████ 92             │
│ Bonos iniciales            Escudo        ███░░░░░ 25              │
│                            Módulo        3 cargas                 │
│ INVENTARIO (8 RANURAS)                                             │
│ [1 Célula] [2 Escudo] [3 Vacío] [4 Analizador]                    │
│ [5 Vacío ] [6 Vacío ] [7 Vacío] [8 Vacío]                         │
│                                                                  │
│ Selecciona un objeto para ver su efecto y usarlo                  │
│ [ USAR ]                                      [ VOLVER ]          │
└──────────────────────────────────────────────────────────────────┘
```

Elementos: explorador seleccionado, atributos del cadete, ocho ranuras, descripción y acción contextual. Navegación: se abre desde el juego o el menú correspondiente; usar un objeto actualiza el estado y muestra una notificación.

## 5. Experiencia de usuario

- **Legibilidad:** tipografía clara, contraste suficiente y tamaños adecuados para resolución de escritorio.
- **Jerarquía visual:** el mapa y las acciones principales dominan; recursos y objetivos se mantienen visibles sin tapar la zona de juego.
- **Consistencia:** botones, colores de estados, iconos, paneles y atajos mantienen el mismo significado en todas las pantallas.
- **Navegación:** cada pantalla indica cómo volver; las acciones destructivas o de salida requieren confirmación cuando hay cambios sin guardar.
- **Retroalimentación:** recoger objetos, recibir daño, completar objetivos, guardar y fallar una conexión deben generar mensajes visuales; las acciones importantes pueden acompañarse de sonido.
- **Accesibilidad práctica:** no depender únicamente del color para indicar estados; acompañar barras con números o etiquetas.

## 6. Alcance y restricciones

### Prioritario
- Mantener la experiencia 2D de escritorio y las mecánicas centrales existentes.
- Menú, perfiles, creación/carga de partidas, exploración, combate, inventario, misiones, pausa y configuración.
- Guardado y recuperación de perfiles y partidas en SQL Server.
- HUD claro, navegación consistente y mensajes de error comprensibles.

### Opcional / evolución posterior
- Más zonas, enemigos, misiones, animaciones y efectos.
- Más variedad de exploradores y objetos.
- Mejoras de accesibilidad, remapeo ampliado de controles y opciones visuales adicionales.
- Nuevas estadísticas y logros.

### Restricciones
- La base tecnológica es C#, Windows Forms y SQL Server; no se plantea convertirlo en juego web ni cambiar el motor tecnológico sin una evaluación posterior.
- El diseño debe partir de las clases y sistemas existentes, no sustituirlos por una propuesta ajena al código.
- El guardado depende de una instancia SQL Server configurada. Sin conexión, las funciones persistentes no están disponibles; la interfaz debe informar al jugador.
- Los wireframes no representan interfaces nuevas ya construidas: son guía para las siguientes iteraciones.

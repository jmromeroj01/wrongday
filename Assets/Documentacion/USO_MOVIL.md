# Uso del móvil

## Probarlo en el juego

1. En una escena de juego, el objeto del jugador debe tener `CamaraPrimeraPersona` con `Camera Holder` y el `Animator` del modelo asignados. Para el Caballero, usa su Avatar Humanoid y `Assets/AnimationCharacter/Caballero_Final.controller`.
2. En **Play**, pisa suelo, ponte de pie y cierra cualquier diálogo. Bloquea el cursor como al jugar normalmente y pulsa **M**. El personaje se detiene, saca el teléfono y la cámara se acerca a su pantalla.
3. Usa el ratón para abrir **Mensajes**, **Contactos** o **Configuración**. El botón **Inicio** vuelve a la pantalla principal. También se mantienen los controles de teclado de Mensajes.
4. Pulsa **M** o **Esc** para guardarlo. Si pulsas al principio de la animación de sacar, el cierre queda en cola y se completa sin cortar la animación. **Esc** también funciona al escribir en el buscador. En ese campo **M** escribe una letra hasta que pulses **Intro** o salgas del campo.
5. Verifica que, al cerrar, vuelve la cámara, se bloquea el cursor y puedes volver a andar, saltar e interactuar.

La escena guardada `PruebaCamara` usa el modelo Humanoid anterior. La presentación también admite ese rig y toma las curvas directamente. Para probar al Caballero en esa escena, usa una instancia de `Caballero_Final.fbx` y asigna su Animator a `CamaraPrimeraPersona`. El cambio de modelo de la escena se mantiene como decisión de quien integra el personaje.

## Teléfono, cámara y animaciones

El teléfono se construye en tiempo de ejecución con carcasa redondeada, cristal, botones, altavoz y cámara trasera. Está anclado a la mano derecha. La interfaz existente se dibuja sobre el cristal mediante un **Canvas World Space** ajustado al área de pantalla. El ratón comprueba la posición del clic usando la cámara de ese Canvas.

| Clip | Duración | Acción |
|---|---:|---|
| `Phone_TakeOut` | 1,28 s | Alcance al bolsillo, agarre, subida y mirada hacia la pantalla |
| `Phone_Idle` | 3,60 s | Espera en bucle con variaciones pequeñas de alcance, agarre y mirada |
| `Phone_Interact` | 0,52 s | Acercamiento de la mano libre y gesto del índice |
| `Phone_PutAway` | 1,12 s | Bajada al bolsillo, liberación del teléfono y vuelta a la pose del Animator |

Los clips guardan curvas de alcance, agarre, mirada y toque. `PoseMovil` las convierte en rotaciones de hombro, brazos, muñecas, dedos y cabeza sobre el rig Humanoid. La posición de los codos se calcula con las longitudes reales de los brazos. La pose de locomoción sigue evaluándose debajo del ajuste. El teléfono aparece al llegar al agarre y se oculta cuando vuelve al bolsillo.

El controller conserva **Base Layer** y añade la capa **Teléfono** con el estado **Inactivo**, los cuatro clips y los triggers `Phone_Open`, `Phone_Tap` y `Phone_Close`. El ciclo coordinado limita cuándo se puede interactuar y controla el cursor, la cámara y la visibilidad. Durante el acercamiento, un barrido de esfera acorta el recorrido si encuentra geometría del entorno. Al cerrar se restauran transformaciones locales, FOV, plano cercano y estado del cursor.

## Contactos, mensajes y ajustes

- **Contactos.** La agenda muestra nombre, número y foto o inicial. Pulsa el campo para buscar por nombre o número y usa la rueda para cambiar de página. Selecciona un contacto y confirma dos veces para eliminarlo junto con su historial.
- **Mensajes.** Se conservan las conversaciones, los avisos de no leídos y las respuestas del sistema narrativo existente. La acción de enviar usa el mensaje previsto por el juego y sigue consultando `NpcMovil` para las respuestas.
- **Ajustes.** Pulsa **Fondo** para recorrer Azul, Menta y Cálido. El tema se guarda con el móvil.
- **Guardado.** Se conserva `movil.json` en `Application.persistentDataPath`. Las partidas anteriores usan el tema azul por defecto. El archivo sigue guardando contactos, mensajes, contadores y entregas pendientes.

### Añadir un NPC

1. Usa el `NpcDialogo` existente. Opcionalmente añade `NpcMovil` al mismo objeto para definir número, foto, condiciones y respuestas.
2. Asigna un **número único y estable** en `numero` cuando quieras compartir un contacto entre escenas. Si queda vacío, el sistema existente deriva un número del nombre del NPC y de su objeto.
3. Configura **Conversaciones necesarias** y las condiciones del juego. El gestor de diálogos registra los encuentros y desbloquea el contacto al cumplirlas.
4. Para un evento explícito, llama a `NpcMovil.Desbloquear()`. Para una entrega narrativa, llama a `Movil.Instancia.RecibirMensaje(npc, texto, retraso)`. Ambos utilizan el identificador del NPC para localizar su conversación. Las respuestas configuradas pueden mantener su JSON y los efectos de misión existentes.

## Qué ajustar en el Inspector

`Movil` se genera al iniciar el juego. Para configurar valores persistentes desde una escena inicial, puedes colocar `Movil` y `PresentacionMovil` juntos en un objeto raíz activo. El singleton utilizará esa instancia.

- **Pose y teléfono.** Ajusta `bolsillo`, `pecho`, `posicionTelefonoEnMano` y `rotacionPantalla`. Bolsillo y pecho se colocan desde el origen del modelo, en los ejes del jugador y con la escala del modelo. `instanteAgarre` e `instanteBolsillo` son fracciones normalizadas de sus clips.
- **Cámara.** `distanciaLectura`, `campoVisionLectura`, `suavizadoCamara` y `obstaculos` permiten adaptar el encuadre y el barrido al nivel.
- **Interfaz.** `teclaMovil`, resolución lógica, sprites, tipografías y sonido de notificación se mantienen configurables. Los sprites actuales conservan su plantilla de 1024 × 1536.
- **Duración.** Los clips definen la duración principal. `duracionSacar` y `duracionGuardar` se usan si falta el clip correspondiente.

## Archivos

| Archivo | Función |
|---|---|
| `Scripts/Menu/Movil.cs` | Entrada, interfaz física, agenda, ajustes y persistencia existente |
| `Scripts/Menu/PresentacionMovil.cs` | Secuencia, teléfono físico, visibilidad y cámara |
| `Scripts/Menu/PoseMovil.cs` | Evaluación de los clips y pose de manos, brazos y cabeza |
| `Scripts/Camara/CamaraPrimeraPersona.cs` | Bloqueo de movimiento y mirada durante el uso |
| `Scripts/Camara/CamaraDialogo.cs` | Evita abrir un diálogo mientras se usa el móvil |
| `Scripts/Camara/MiraPantalla.cs` | Oculta la mira durante el uso |
| `Resources/Movil/Phone_*.anim` | Cuatro clips de perfil |
| `AnimationCharacter/Caballero_Final.controller` | Capa y triggers del móvil |

## Validación y revisión en el nivel

En Unity 6000.6.0f1 se comprobó en Play Mode el ciclo de sacar, mostrar, tocar y guardar el móvil, tanto con el Caballero como con las proporciones y el controller del modelo anterior de `PruebaCamara`. La prueba hizo clic sobre el Canvas físico, cerró con Escape y comprobó el bloqueo y la recuperación de controles y cámara. También comprobó la supresión de contactos duplicados y el guardado y recarga de contactos, conversación y tema. Se revisaron capturas renderizadas del agarre en reposo. En el modelo anterior, un dedo puede sobresalir ligeramente sobre el borde lateral de la pantalla.

La ejecución por lotes no retuvo el bloqueo del cursor al simular **M**, por lo que la prueba inició la secuencia llamando al mismo método que usa esa tecla. Queda comprobar **M** con el foco en la ventana Game del nivel. Para revisar posibles intersecciones en tu escena, prueba el agarre y el toque de perfil, cerca de una pared y a las alturas de terreno que usarás en el juego.

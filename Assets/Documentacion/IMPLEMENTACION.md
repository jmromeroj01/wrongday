# Implementación de teléfono e inventario

## Controles

| Control | Acción |
| --- | --- |
| **M** | Sacar el teléfono y ver su pantalla de bloqueo. Pulsa **Desbloquear** para abrir Inicio. Al volver a pulsar **M** o **Esc**, el teléfono se guarda y devuelve el control. Si estás escribiendo, **M** se escribe en el campo y **Esc** cierra el teléfono. |
| **I** | Abrir o cerrar el inventario. **Esc** también lo cierra. Pulsa para inspeccionar un espacio y arrastra para mover o apilar. |
| **F** | Hablar con un NPC cercano que tenga diálogo, cuando lo tienes a la vista. |
| **E** | Recoger el objeto señalado. La pantalla muestra la interacción al mirar hacia el objeto desde cerca. La máscara conserva su interacción habitual. |
| **Q** | Guardar o volver a equipar el objeto de mano o la máscara. |
| **Esc** | Cerrar el móvil o el inventario si están abiertos. Durante el juego, abrir la pausa. |
| **Ratón** | Pulsar aplicaciones, seleccionar elementos y colocar o retirar marcadores en el mapa. |

## Teléfono

Se reutilizan la animación, el modelo en mano, el encuadre, los clips, los contactos y los mensajes existentes. El teléfono incorpora bloqueo con fecha y hora, inicio con iconos etiquetados, navegación, animaciones de entrada y salida y un centro de avisos. La carga y la cobertura de la barra de estado son indicadores visuales.

- **Inicio.** Mapa y Misiones siguen disponibles. Cámara y Galería se retiraron del inicio del teléfono.
- **Contactos y Mensajes.** Alta manual por número único, más el flujo existente de los NPCs. Se mantienen los avatares, el historial y los no leídos. Configura **Respuestas alternativas** en Movil para añadir frases seleccionables. NpcMovil sigue resolviendo las respuestas narrativas.
- **Llamadas.** Teclado, selección de contactos, estado saliente, pantalla entrante y acciones de aceptar, rechazar y finalizar. Usa Movil.Instancia.MostrarLlamadaEntrante(numero) para iniciar una llamada mediante un evento y EventoLlamada para enganchar audio o diálogo. Las conversaciones de voz y el interlocutor saliente quedan para la integración narrativa.
- **Mapa.** Vista cenital de la escena activa, centrada en el jugador. Pulsa para colocar un marcador o retirar uno próximo y usa los botones de zoom. Las marcas se guardan por escena.
- **Notas.** Crear, editar y borrar, con guardado automático. AñadirNota(titulo, contenido) permite crearlas desde una misión u otro evento.
- **Misiones.** Lee las misiones activas y completadas de Progreso y guarda cuál se sigue. El catálogo vacío está en Resources/misiones.json. Cada misión puede incluir objetivos en una lista de cadenas; Progreso.CompletarObjetivo(id, indice) marca cada objetivo como completado y lo guarda con las banderas existentes. Las ubicaciones requieren datos narrativos del nivel.
- **Ajustes y música.** Fondo, sonidos, volumen, brillo y avisos. La música continúa con el teléfono guardado. No había canciones disponibles; añade AudioClips al campo Canciones de Movil o a Assets/Resources/Movil/Musica.

Para añadir una aplicación, registra un valor en App y su constructor visual en DibujarApp, dentro de Movil.Aplicaciones.cs, y enlaza su acceso en AbrirApp de Movil.cs. Las aplicaciones comparten la pantalla física y su sistema de clics.

## Inventario y objeto equipable

El inventario dispone de 20 espacios, filtros, pilas, división, arrastre, vista del icono y detalles, aviso de capacidad y un espacio activo para objetos sostenidos en mano. Los movimientos de recogida, desenfundado, postura y guardado usan el mismo rig Humanoid y el solucionador de extremidades existente. La locomoción del Animator sigue en la capa base. No se añadieron disparos ni combate.

Los objetos equipables intentan pasar a la mano al recogerlos por primera vez. **Q** guarda o recupera el equipo rápido. La máscara se pone con **E** al recogerla y se guarda en el inventario o se vuelve a poner con **Q**. Su casilla aparece en **Todo** y **Máscaras** mientras la tengas. Desde la casilla puedes ver su estado y equiparla o guardarla. Para devolverla a su sitio en la escena, usa su interacción habitual con **E**. **M** guarda cualquier objeto de mano antes de abrir el teléfono.

En PruebaCamara se genera **Pistola (marcador)** junto a ZonaDejar con el tag `Pistola`. Para cambiar su aspecto, asigna un prefab visual en el campo **Modelo** de `Resources/Inventario/Pistola.asset`. El marcador queda fuera de la recogida y del equipamiento.

## Pausa

**Esc** abre el menú con Continuar, Opciones, Guardar partida, Menú principal y Salir. Opciones guarda el volumen general y la sensibilidad del ratón. Al continuar se restaura el estado del cursor y del juego.

## Menú principal y carga

El ejecutable abre en **Menú principal**. **Jugar** carga `PruebaCamara` y **Volver al menú principal** guarda la partida y vuelve desde Pausa. Ambos recorridos usan la misma pantalla negra de carga, con un coche blanco de perfil, el texto «CARGANDO» y una barra de progreso. La interacción se reanuda al terminar el fundido. El inicio usa sus botones originales sobre el vídeo de fondo, con un matiz ligeramente más cálido. **Opciones** comparte el volumen y la sensibilidad con Pausa. **Salir** abre una confirmación.

### Añadir un objeto o modelo equipable

1. Crea una ficha mediante **Create → Wrong Day → Objeto de inventario** y guárdala bajo Assets/Resources/Inventario. Asigna un ID único, categoría, icono, límite por pila y permisos.
2. Coloca el objeto de escena y añade RecogibleInventario. Asigna la ficha, cantidad e identificador único dentro de esa escena. Si duplicas el objeto en el editor, dale otro identificador. El modelo de la ficha debe ser un prefab visual; el sistema añade el componente de mundo a las copias que se sueltan.
3. Marca **Equipable** para utilizar el espacio de mano. Ajusta **Posición Mano** y **Giro Mano** en la ficha para encajar un modelo personalizado.

## Guardado

La posición y el progreso siguen en Progreso. Contactos y mensajes conservan su formato existente. Las aplicaciones guardan notas, ajustes, marcas y misión seguida en movil-apps.json; las capturas se almacenan en fotos-movil. El inventario guarda sus espacios, equipo, identificadores recogidos y objetos soltados por escena en inventario.json. La máscara guardada se registra en Progreso por escena. Estos archivos viven en Application.persistentDataPath. El guardado de Progreso también guarda inventario y ajustes.

## Archivos

- Nuevos: Scripts/Menu/Movil.Aplicaciones.cs, InventarioJugador.cs, ObjetoInventario.cs, RecogibleInventario.cs y sus metadatos.
- Nuevos: Resources/Inventario/Pistola.asset y PropPistola.png con sus metadatos.
- Nuevo: Scripts/Menu/PausaJuego.cs y su metadato.
- Modificados: Scripts/Movimiento/PonerMascara.cs, ProjectSettings/TagManager.asset y ProjectSettings/EditorBuildSettings.asset.
- Nuevo: Resources/misiones.json y su metadato.
- Modificados: Scripts/Menu/Movil.cs, PresentacionMovil.cs y PoseMovil.cs; Scripts/Camara/CamaraPrimeraPersona.cs, CamaraDialogo.cs y MiraPantalla.cs; Scripts/Progreso/Progreso.cs.
- Los FBX, los clips originales y las escenas guardadas conservan sus archivos.

## Validación

Unity 6000.6.0f1 compiló los scripts y abrió PruebaCamara en una copia temporal. La prueba automatizada verificó el jugador y la cámara, la pausa y su restauración, el acceso a Mapa y Misiones desde Inicio, el marcador Pistola sin componente de recogida y el guardado y equipamiento de la máscara y de un objeto de mano. Unity Search registró una excepción de indexación durante el arranque. La prueba de juego terminó correctamente.

Queda la revisión visual del inventario y la pausa en la ventana Game, así como comprobar el recorrido completo con pulsaciones reales del teclado.

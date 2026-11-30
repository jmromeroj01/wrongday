# Wrong Day

Proyecto modular de un videojuego narrativo en primera persona. El protagonista es el chófer del presidente y tiene hasta final de mes para reunir 100.000 euros tras el secuestro de su familia. Puede explorar la ciudad, conducir, hablar con sus vecinos y aceptar trabajos y encargos.

## Abrir y jugar

Abre la carpeta del repositorio desde Unity Hub con **Unity 6000.6.0f1**. En la ventana **Project**, abre `Assets/Scenes/MenuPrincipal.unity` y pulsa **Play**. Para inspeccionar directamente la ciudad, abre `Assets/Scenes/MapaV1.unity`. La escena `PruebaCamara.unity` sirve para probar al personaje.

## Dónde encontrar cada parte

| Carpeta | Contenido |
| --- | --- |
| `Assets/Scenes` | Menú, ciudad, escena de pruebas y datos de iluminación |
| `Assets/Scripts` | Código del juego agrupado por sistema |
| `Assets/Editor` | Herramientas de construcción de la ciudad, importadores y prueba de la misión del banco |
| `Assets/Resources` | Catálogos de misiones y conversaciones, objetos de inventario y recursos cargados por nombre |
| `Assets/Modelos`, `Assets/Prefabs` | Edificios, montañas y piezas reutilizables del mapa |
| `Assets/AnimationCharacter`, `Assets/NPCs` | Modelos, animaciones, variantes y herramientas de personajes |
| `Assets/Multimedia` | Imágenes de la interfaz, vídeos del menú y capturas |
| `Assets/Settings` | Perfiles gráficos de URP, materiales y shader del horizonte |
| `Assets/Documentacion` | Historial de desarrollo y guías del móvil y el inventario |

Los paquetes de terceros conservan sus carpetas de importación en `Assets`. Algunas herramientas del editor localizan sus modelos y materiales por ruta.

## Sistemas del juego

Las carpetas de `Assets/Scripts` siguen las tareas habituales de desarrollo:

- **Camara** y **Menu** contienen la vista en primera persona, la cámara de diálogo, la pausa y las transiciones de escena.
- **Ciudad** y **Vehiculos** reúnen la población, los locales, la seguridad, el tráfico y la conducción. Las posiciones de los coches conducibles se editan en [ConduccionCiudad.cs](Assets/Scripts/Vehiculos/ConduccionCiudad.cs).
- **Misiones** y **Dialogos** contienen los trabajos, las operaciones y las conversaciones. Los objetivos y las recompensas se consultan en [misiones.json](Assets/Resources/misiones.json).
- **Movil** e **Inventario** contienen las aplicaciones del teléfono, los contactos, los objetos y la interacción con las máscaras.
- **Cinematicas** contiene la introducción, el terminal y el desenlace. **Progreso** gestiona el guardado, el reloj, la economía y el resumen del día.

Para consultar los controles y las decisiones de implementación, véanse la [guía del móvil](Assets/Documentacion/USO_MOVIL.md), la [guía del teléfono e inventario](Assets/Documentacion/IMPLEMENTACION.md), el [historial de desarrollo](Assets/Documentacion/DESARROLLO.md) y el [catálogo de cinemáticas](Cinematicas.md).

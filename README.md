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

## Mapa y trabajo de la rama `feature/desarrollo-mapa`

La ciudad la construye Javier en la rama `feature/desarrollo-mapa`, que se mantiene al día con `develop`. Para probar lo último: en GitHub Desktop, **Fetch origin** y cambiar a esa rama. Después, abrir `Assets/Scenes/MapaV1.unity`; si ya estaba abierta, volver a abrirla sin guardar para que Unity no use la versión que tiene en memoria.

### La ciudad

- Ciudad hecha con los packs **SimplePoly City** y **Cartoon City Free**, con varios barrios.
- Edificios con interior visitable: casas, pisos, tiendas y restaurantes se amueblan al entrar con el pack House Interior ([InteriorEdificio.cs](Assets/Scripts/Ciudad/InteriorEdificio.cs) y [Habitacion.cs](Assets/Scripts/Ciudad/Habitacion.cs)).
- El mapa incluye lugares de la historia construidos a medida: casa del protagonista, mansión del presidente, comisaría, hospital, banco y parking.
- Las herramientas que montan cada zona están en `Assets/Editor/Ciudad` (por ejemplo `ConstruirMansion.cs`, `ConstruirCasaProtagonista.cs`, `MontarHospital.cs` o `CrearParking.cs`).

### Cambios del 14/12/2026

**Tráfico y policía**
- Los coches circulan por la derecha, como en España. Si dos se bloquean en un cruce, pasa el que viene por la derecha.
- Tras un atropello, los coches de policía ya no dan vueltas sobre el cuerpo: llegan, aparcan separados y los agentes bajan andando. También aparecían en el origen del mapa, y ya no.

**Personajes**
- Hay 12 modelos femeninos (4 nuevos), y varias vecinas de las conversaciones usan ya modelo de mujer ([AspectoPersonaje.cs](Assets/Scripts/Personajes/AspectoPersonaje.cs)).
- Las mujeres miden lo mismo que los hombres y ya no les sale el bigote, la perilla ni la barba del NPC base.
- El protagonista pasa de escala 1,2 a 1. Antes medía unos 2,20 m y el resto parecían niños a su lado.
- En los diálogos y en las escenas de la campaña, los personajes ya no se quedan "corriendo" sin moverse.

**Conducción y taxi**
- La barra inferior muestra todos los controles del coche.
- El coche acelera y frena mejor.
- Con el ratón se mira a los lados y con el clic derecho la vista vuelve al frente.
- Las luces de los coches van pegadas a la carrocería; en el coche antiguo del chófer, sobre sus faros redondos.
- Al dormir en casa, el coche clásico del protagonista amanece en la entrada de su casa, su sitio de siempre.
- Taxi: se ve al pasajero andar hasta la puerta, subir, bajar y alejarse, y al dejarlo aparece el cobro.

**Mapa e interiores**
- Minimapa al estilo GTA: gira el mapa, la flecha del jugador queda fija y se marca el norte.
- Punto de la misión en el mundo, al estilo de Vice City: un cilindro de luz tenue que late en el objetivo, un haz alto que se ve de lejos y la distancia en pantalla. Si el objetivo queda fuera de la vista, una flecha en el borde indica hacia dónde ir ([MarcadorObjetivo.cs](Assets/Scripts/Ciudad/MarcadorObjetivo.cs)).
- El tiempo pasa algo más rápido: 1,2 minutos de juego por segundo.
- En el móvil, **Misiones → Pasar el tiempo** permite avanzar 30 minutos, 1 hora o 3 horas, o saltar hasta las 9, 14, 18 o 21 h. No deja pasar de las 2:00; para eso hay que dormir en casa.
- Las alfombras de los dormitorios van en el suelo; antes salían a la altura de la cama.
- Gasolinera: la puerta y el punto de la misión estaban en los surtidores; ahora están en la puerta de la tienda.
- "Mi piso" ya no es un edificio del centro: la casa del protagonista es el chalet donde empieza la partida. En el mapa del móvil, "Mi piso" lleva al chalet, y se duerme y se despierta siempre allí.
- Se acabaron las rayas que cambiaban de color en paredes y marcos colocados en el mismo plano (z-fighting). [SinParpadeo.cs](Assets/Scripts/Ciudad/SinParpadeo.cs) los separa al cargar el mapa y al entrar en los edificios.

El móvil se mantiene tal y como lo dejó Raúl; solo se le ha añadido la opción de pasar el tiempo.

### Documentación

- [Resumen de cambios para revisar](Documentacion/WrongDay_Cambios_desarrollo-mapa.pdf), en una hoja.
- [Misiones, flujo de misiones y finales](Documentacion/WrongDay_Misiones_y_Finales.pdf).
- [Historia](Documentacion/WrongDay_Historia.pdf).

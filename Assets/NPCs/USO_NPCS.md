# NPC de Wrong Day

Los prefabs derivan de `Caballero_Final.fbx`. Comparten su esqueleto de 65 huesos, Avatar Humanoid y `Caballero_Final.controller`. El FBX, el controlador y los materiales originales conservan sus archivos.

## Usarlos en una escena

- Arrastra uno de `Prefabs/NPC_01.prefab` a `Prefabs/NPC_20.prefab`. Cada variante tiene un aspecto guardado.
- Para crear otro, arrastra `Base/NPC_Base.prefab`, abre `NPCVisualCustomizer` y cambia los colores y accesorios en el Inspector. Los índices de color apuntan a las listas de `Base/Paleta.asset`. La chaqueta y el pantalón se eligen por separado.
- Introduce una semilla y pulsa **Generar apariencia con la semilla**, o pulsa **Generar apariencia aleatoria** para elegir una semilla nueva. Guarda el prefab o la escena con los cambios. El resultado se serializa y se vuelve a aplicar al cargar. El juego no tira otra semilla.
- Cada prefab lleva el tag `NPC`, una cápsula y el componente `NpcDialogo`. Asigna el nombre del personaje y su JSON en ese componente para habilitar la interacción con **F**. Para NPC narrativos con teléfono, configura `NpcMovil` si quieres un número explícito. Si colocas varias copias como personajes distintos, usa nombres o números únicos.
- Las cápsulas y la presentación no implementan navegación. Un controlador de NPC puede fijar `Speed`, `IsGrounded` y los demás parámetros del Animator, o reproducir clips compatibles.

## Probar el reparto

Abre `NPC_Showcase.unity` en esta carpeta y pulsa **Play**. Los botones reproducen en el sitio reposo, caminar, correr, sentarse, interactuar, recoger y la pose de teléfono. Usa **Anterior** o **Siguiente** para el retrato de un NPC, y **Vista general** para volver a las cuatro filas. El clip de teléfono prueba la pose del rig. La escena de muestra no genera una interfaz ni un teléfono físico para cada NPC.

| Nº | Perfil | Nº | Perfil |
| --- | --- | --- | --- |
| 01 | Ciudadano | 11 | Policía |
| 02 | Costurero | 12 | Vigilante |
| 03 | Empresario | 13 | Encargado |
| 04 | Camarero | 14 | Empleado de tienda |
| 05 | Comerciante | 15 | Conserje |
| 06 | Trabajador | 16 | Camarero de noche |
| 07 | Joven adulto | 17 | Viajero |
| 08 | Jubilado | 18 | Agente de paisano |
| 09 | Contable | 19 | Bibliotecario |
| 10 | Recepcionista | 20 | Vecino |

## Validación

En Unity 6000.6.0f1 se verificaron las 20 referencias al Avatar original, las 20 configuraciones distintas, la repetición de una semilla y el anclaje de los accesorios a la cabeza. En Play Mode se evaluaron los siete clips de presentación sobre las 20 mallas y se revisaron renders de reposo. El FBX contiene 43 clips y el controlador referencia 10.

## Recursos y límites

- `Base` contiene el prefab y la paleta. `Hair` contiene cinco mallas corporales derivadas compartidas, una por peinado. Se mantiene el skinning. Se separa el color del pantalón del saco y se excluye la insignia propia del protagonista.
- `Materials` contiene materiales URP compartidos de color plano. `Accessories` contiene siete mallas rígidas reutilizables de barba, bigote, perilla, tocados y gafas, ancladas al hueso de la cabeza. No se duplicaron las texturas originales.
- La malla original tiene 5.888 vértices en Blender, y Unity importa 7.297 por las separaciones de atributos. En ambos casos hay 10.712 triángulos. Las variantes conservan los 7.297 vértices en Unity. Los recuentos de triángulos no incluyen accesorios. Las mallas con pelo tienen 10.612 triángulos y la calva tiene 9.896. Los accesorios añaden entre 96 y 360 triángulos cada uno.
- La complexión se diferencia mediante color, equipamiento y altura uniforme. La cara conserva su geometría. La chaqueta es la del protagonista con materiales independientes del pantalón. Las variantes de policía y seguridad son atuendos estilizados de prueba.
- El prefab usa el culling del Animator fuera de cámara. La escena de presentación mantiene los 20 animados para compararlos. No se generaron LOD ni se midió el rendimiento de una ciudad poblada.
- **Herramientas → Wrong Day → Crear NPCs que falten** permite recrear recursos ausentes en una escena guardada. Conserva los prefabs que ya existen.

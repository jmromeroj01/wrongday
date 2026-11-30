# Cinemáticas de Wrongday

## Referencias del proyecto

- `IntroduccionCiudad` dirige la apertura, la llamada y la entrega del mensaje con encuadres y subtítulos encadenados. `TelefonoIntroduccion` construye la utilería de la llamada.
- `SecuenciaDesenlace` dirige los dos finales. Combina el coche, varios actores humanoides, poses de manos y cabeza, luz, montaje, subtítulos y efectos de pantalla durante 34 segundos.
- `PonerMascara` anima la mano, la aproximación y el contacto con la máscara. `CamaraPrimeraPersona` cambia el encuadre y el renderizado del modelo del protagonista. `PresentacionMovil` utiliza clips dedicados de entrada, interacción y salida.
- `CamaraDialogo` ya busca encuadres libres de obstáculos y devuelve el control tras el fundido. `VidaSocialCiudad` dirige saludos y conversaciones breves entre vecinos y coordina sus gestos con el diálogo interactivo.
- `MapaV1` contiene la ciudad jugable. El banco y el interior de la fábrica se construyen desde `OperacionesCiudad`. El proyecto declara Timeline, carece de secuencias `.playable` versionadas y no declara Cinemachine. Esta fase sigue la dirección en tiempo real del proyecto y reutiliza su cámara, controlador y Animator.

El catálogo contiene una operación bancaria, doce operaciones de fábrica, cuatro favores, un desafío, 128 encargos de barrio y 40 trabajos físicos. Las fases del banco son llegada, preparación en el puesto, panel, recogida, huida y entrega. La fábrica reutiliza tres estaciones en distinto orden según la operación.

## Fase integrada

| Secuencia | Activación | Duración |
| --- | --- | --- |
| La ficha de la galería | Panel de **El gran golpe** | 26 s |
| Última lectura | Panel de las cuatro operaciones de registro | 22 s |
| Mesa de ensayo | Panel de las cuatro operaciones de simulación | 22 s |
| Entrega sin registrar | Panel de las cuatro operaciones de logística | 22 s |

`EscenaTerminal` construye la consola sobre la estación que corresponde a la misión. El protagonista se acerca mediante el controlador de colisiones y lleva las manos hacia las teclas con poses calculadas sobre el esqueleto humanoide. Los guiones ordenan los planos general, lateral, de detalle y de reacción, con lecturas ficticias, subtítulos, pulsos de audio y fundidos. La cámara de juego recupera su transformación local, lente y máscara de renderizado al terminar. La utilería, los materiales y el audio se liberan después de cada reproducción.

**Espacio** abre el mismo minijuego que se muestra al terminar la escena completa. Resolverlo sigue siendo el requisito para completar el objetivo. `Progreso` registra que la presentación se hizo por misión y conserva esa marca en el siguiente guardado de la partida. Si se cancela la escena por un cambio de misión, una transición, una alarma o una búsqueda, la reproducción se limpia sin registrar la presentación. Una alarma o búsqueda ya activa abre directamente el minijuego, igual que la interacción original.

Para editar estas secuencias, los cuatro guiones de `EscenaTerminal.cs` fijan la duración, el encuadre, la lente, el subtítulo y la lectura de cada plano. `OperacionesCiudad.PresentarTerminal` enlaza el guion con la estación y el estado de misión.

## Validación en Play Mode pendiente

1. Llegar a la galería del banco durante el objetivo del panel. Activar desde los lados accesibles de la mesa. Revisar el recorrido, los contactos de mano, la visibilidad facial con y sin máscara, la legibilidad y los encuadres cerca de paredes.
2. Completar una reproducción y saltar otra con Espacio. Comprobar que ambas abren el minijuego y que el objetivo se completa únicamente al acertar los símbolos. Volver del minijuego con Escape y entrar otra vez.
3. Probar un panel de cada familia industrial y comprobar la altura de la consola en las tres estaciones.
4. Intentar caminar, abrir el teléfono, usar el inventario, disparar e iniciar un diálogo durante la secuencia. Al salir, verificar la cámara, la pose, el cursor y el control.
5. Cancelar la misión o cambiar de escena durante la reproducción. Revisar que no se abra el panel ni quede activa la utilería. Guardar por el flujo normal después de ver una presentación y cargar para comprobar que el panel se abre directamente.

## Trabajo pendiente

Quedan por producir las demás fases del banco, las escenas propias de cada operación y misión secundaria, el selector de encuentros de relación y ambientales y las nuevas escenas narrativas. También quedan el ajuste visual sobre el modelo y los espacios reales en Play Mode, el trabajo facial y la grabación de voces.

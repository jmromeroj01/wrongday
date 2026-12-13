# Casino clandestino «El Sótano» · progreso

## Qué había antes
La «cafetería» del casino es en realidad el **Bar El Cruce**. De noche, al pulsar F en su puerta se abría un panel de blackjack a pantalla completa: era la «timba» de `ActividadesCiudad.cs`. Ese panel se conserva como reserva y ya no se usa.

## Qué hay ahora
- **Entrada:** de noche (de 21:00 a 01:45), F en la puerta del bar te baja al sótano con un fundido. El indicador dice «F · Bajar al sótano del bar». De día el bar no cambia.
- **Interior:** 26 × 22 m (unos 570 m²) en (50, −60, −140), construido la primera vez que entras y oculto mientras estás fuera. Tiene estas zonas:
  - Recepción, caja y cordones.
  - Doce tragaperras de cuatro modelos.
  - Dos ruletas, dos mesas de blackjack y una de dados.
  - Barra con botellero y zona de sofás.
  - Sala VIP tras unas cortinas, con una mesa de póker decorativa.
  - Puertas de servicio con placa física: aseos, despacho y personal.
- **Personal:** quince NPC entre crupieres, camarero, portero, seguridad, encargado y clientes.
- **Juegos funcionales:**
  - **Tragaperras:** rodillos animados y palanca. Tres 7 pagan ×20, tres BAR ×10, otros tríos ×5 y una pareja devuelve la apuesta. Devolución media del 84 %.
  - **Ruleta europea:** colores, par/impar y mitades ×2, docenas ×3, pleno ×36. La bola cae en la casilla del número calculado.
  - **Blackjack:** cartas físicas; la banca pide hasta 17. Ganar paga ×2, blackjack ×2,5 y un empate devuelve la apuesta.
  - **Dados:** «Bajo» y «Alto» pagan ×2; el siete paga ×5.
- **Juego justo:** primero se calcula el resultado con `Random` y después se anima el objeto. No hay casi-premios amañados.
- **Dinero:** solo el efectivo del juego. Las apuestas son de 50, 200 o 500 €; si no llevas suficiente, no juegas. Lo ganado suma al contador `timba_ganado` de los logros.
- **Ética:** −1 la primera vez que bajas cada noche, igual que la timba de antes.
- **Cierre:** a la 01:45 sale un aviso y no se abren partidas nuevas. A los 12 s te acompañan arriba, salvo que estés en mitad de una partida. Si la jornada termina a las 02:00 y el juego te lleva a casa, se devuelve la apuesta que estaba en marcha.
- **Guardado:** dentro del casino la posición se guarda como la puerta del bar, y el mapa y el minimapa te sitúan en el bar.
- **Audio:** murmullo de fondo, tirada, premio, fichas y cartas, generados por código. Respeta el volumen general.
- **Herramienta:** «Wrong Day > Casino Manager» (solo en el editor). Mientras está abierta en Play no se guarda la partida.

## Archivos
- `Scripts/Ciudad/CasinoClandestino.cs` (nuevo)
- `Editor/Pruebas/CasinoManager.cs` (nuevo)
- `WrongDay/Blender/ModelarCasino.py` y `CasinoWrongDay.blend` (nuevos)
- `Resources/Casino/Modelos/*.fbx` (29 modelos nuevos)
- Cambios pequeños:
  - `ActividadesCiudad.cs`: la puerta del bar lleva al casino.
  - `LocalesCiudad.cs`: posición en el mapa y cierre al acabar la jornada.
  - `GuardadoPosicion.cs`: la posición se guarda en la puerta del bar.
  - `DecoracionLocales.cs`: carga los modelos de `Casino/Modelos`.
  - `MiraPantalla.cs`: la mira se oculta mientras juegas.

## Pruebas hechas en Play Mode
- Entrada desde la puerta del bar a las 23:00. A mediodía no deja entrar.
- Salida por la puerta: el jugador aparece a 1,1 m de la puerta del bar.
- **Ruleta:** salió el 16, la bola acabó sobre la casilla 16 y la apuesta a rojo cobró 400 € por 200 €.
- **Tragaperras:**
  - Con 7-BAR-7 devolvió la apuesta.
  - Con 7-€-$ no pagó nada, y los rodillos mostraban esos símbolos.
- **Dados:** 2 + 4 con apuesta a «Alto» pierde.
- **Blackjack:** 17 contra 9 + 6; la banca pidió un 3, sacó 18 y ganó.
- **Fin de jornada en mitad de una apuesta de 500 €:** se devolvió la apuesta, se aplicó la multa normal de 100 € del juego, y el control y la cámara se restauraron.
- Los NPC están en Idle, sin pose de T.

## Pendiente o limitaciones
- Las partidas se lanzaron por código, simulando la tecla. No he jugado con teclado real.
- El póker de la sala VIP es decorativo; no hay juego de póker.
- Los NPC no tienen animaciones de repartir ni de girar la ruleta: están en reposo.
- No he medido el rendimiento con el Profiler. El casino tiene 10 luces puntuales y se desactiva entero al salir.
- La ventana Casino Manager compila, pero sus botones no los he pulsado a mano.

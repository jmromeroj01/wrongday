# Remasterización de cinemáticas — progreso (13-12-2026)

## Inventario (lo que existe de verdad en el código)
| Cinemática | Dónde | Estado |
|---|---|---|
| Introducción (llevar al presidente) | IntroduccionCiudad.cs | Rehecha antes; solo se lanza con partida nueva. Sin cambios. |
| Archivo del banco (ficha 27-B) | EscenaServicio.cs (Lugar.Archivo), la lanza OperacionesCiudad | **Reconstruida**: ahora usa modelos de Blender y el documento se ve |
| Terminal del banco | EscenaTerminal.cs (banco) | Revisada en Play, sin cambios visuales |
| Terminales ensayo / registro / logística | EscenaTerminal.cs | En la lista de pruebas; no las he revisado a fondo |
| Hospital / Comisaría | EscenaServicio.cs | Revisada (hospital) en Play; comisaría no la he visto |
| 13 conversaciones de la campaña | CampanaSecreta.cs | Recientes: solo comprobado que arrancan desde la herramienta |
| 5 finales | SecuenciaDesenlace / CasaFinal | Recientes: sin tocar; se lanzan desde la herramienta como antes |

## Causa del fallo de los documentos del banco
1. Los papeles eran cubos de 3 mm con materiales sacados con `Shader.Find`, que en la build no se incluye y sale rosa o invisible.
2. La ficha "se levantaba" hacia un punto fijo junto al cuerpo: acababa fuera de plano o dentro del brazo del jugador.
3. El texto no existía: la ficha solo tenía rayas.

## Arreglo
- Nuevos modelos (Blender, `WrongDay/Blender/ModelarCinematicas.py` → `UtileriaCinematicas.blend`, FBX en `Resources/Cinematicas/Utileria`):
  CarpetaBase, CarpetaTapa (con pivote en la bisagra), FichaArchivo, Folio, Sobre, Maletin, Boligrafo, Sello.
- La carpeta se abre girando la tapa; la ficha sube hasta delante de la cámara con texto legible
  («EXPEDIENTE 27-B · Titular: Salas Inversiones S.L. · Autoriza: Presidencia»), la mano la acompaña y al final se guarda.
- Materiales desde `Resources/Locales/BaseLit.mat` (ya no rosa).

## Cinematic Manager (Wrong Day > Cinemáticas > Cinematic Manager)
- Lista por categorías, buscador, reproducir una / categoría / todas, detener, pausar, siguiente, reiniciar, localizar, abrir escena, informe (`WrongDay/InformeCinematicas.md`).
- Condiciones de prueba en memoria: hora (día/noche), dinero y ética.
- Mientras la ventana está abierta en Play, **no se guarda la partida** ni los logros (`Progreso.EnPruebaDeEditor`).
- Estados: Pendiente / Completada (requiere revisión visual) / Advertencia / Error, más una casilla «revisada visualmente».
- Código de juego del lanzador: `Scripts/Cinematicas/LanzadorCinematicas.cs`, todo dentro de `#if UNITY_EDITOR`.

## Pruebas reales hechas (Play + capturas)
- Archivo del banco: arranca, la carpeta se abre, la ficha se lee en pantalla, se restaura el HUD al final.
- Hospital: arranca y se ve el mostrador.
- Terminal del banco: arranca (necesita un frame para posar al jugador, la herramienta lo reintenta sola).
- Conversación «Turno de mañana»: arranca con el presidente y subtítulos; Detener la corta y no avanza la misión.
- Durante la prueba `PuedeEscribirPartida = false`.

## Pendiente (no hecho o no comprobado)
- No he pulsado los botones de la ventana (MCP no puede): la cola «Reproducir todas» está sin probar de principio a fin.
- No he hecho una build para confirmar que compila sin el editor (el lanzador está entre `#if UNITY_EDITOR`).
- Maletín, sobre, folio, bolígrafo y sello están modelados pero todavía no se usan en ninguna escena.
- No he rehecho cámaras ni diálogos de terminales, comisaría ni conversaciones; no hay animaciones nuevas.
- El lanzador coloca al jugador junto a la mesa automáticamente; en la misión real el sitio depende de dónde pulses E.

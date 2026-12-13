# Rediseño de la UI de Wrong Day — progreso

## Identidad visual: "la hoja de servicio"
El protagonista es chófer: la interfaz se inspira en el parte de servicio de un conductor
y en la luz de las farolas de noche.

| Uso | Color |
|---|---|
| Tinta (fondos) | `#0E0F11` |
| Papel hueso (texto) | `#EDE6D6` (secundario al 58 %) |
| Ámbar de farola (único acento) | `#D9A34D` |
| Ladrillo (avisos, poco tiempo, fallos) | `#C75440` |
| Salvia (ganancias, cosas buenas) | `#8CAD78` |
| Azul niebla (investigación) | `#8FB3C7` |

- **Letra:** Barlow (texto) y Barlow Condensed (rótulos, títulos). Licencia OFL, en `Resources/UI/Fuentes` (incluye `OFL.txt`). Tiene tildes, ñ, ¿¡ y €.
- **Reglas:** sin cajas negras siempre que se pueda; texto con sombra corta; oscurecidos suaves solo donde hace falta para leer; un solo acento; raíles finos con marcas cada 25 %; teclas en un recuadro de papel con la acción al lado.
- **Código:** `Scripts/Menu/EstiloWD.cs` (paleta, fuentes, estilos cacheados, escala a 1080p, Tecla, Indicacion, Rail, BotonMenu).

## Protegido (no tocado)
- Menú principal (escena, botones `BotonHover`, vídeo, música).
- Sus vistas **Opciones** y **Salir** en `MenuPrincipal.cs`: se dibujan exactamente igual. Solo se desvían a la pantalla nueva las vistas `Partida` y `Reinicio` (después de pulsar Jugar).

## Hecho (compila sin errores)
| Interfaz | Archivo | Estado |
|---|---|---|
| Pantalla tras "Jugar" | `Menu/PantallaPartida.cs`, `MenuPrincipal.cs` | Visto en Play (captura) |
| HUD (fecha, dinero, objetivo, días, ética, resumen) | `Progreso/ResumenDia.cs` | Visto en Play |
| Pausa | `Menu/PausaJuego.cs` | Visto en Play |
| Diálogos | `Dialogos/GestorDialogo.cs` | Visto en Play |
| Avisos de misión y ética | `Dialogos/GestorDialogo.cs` | Código; no visto en pantalla |
| Cartel y objetivo de la campaña, subtítulos de sus escenas, documentos | `Cinematicas/CampanaSecreta.cs` | Cartel y objetivo vistos; documento no |
| Pantalla final (color propio por final, estadísticas, aviso de final secreto) | `Cinematicas/IntroduccionCiudad.cs` | Visto en Play (Contra todo pronóstico) |
| Subtítulos de intro y finales, "Espacio · Saltar" | `IntroduccionCiudad.cs` | Código; no visto |
| Indicaciones de interacción (todas iguales) | Puertas, locales, edificios, trabajos, operaciones, recoger, NPC, coche | Código; no visto |
| Velocímetro y controles al conducir | `Vehiculos/ConduccionCiudad.cs` | Código; no visto |
| Nivel de búsqueda policial | `Ciudad/SeguridadCiudad.cs` | Código; no visto |
| Minimapa: marco fino y flecha ámbar de dirección | `Ciudad/RutaCiudad.cs` | Visto en Play |
| Inventario: colores y letras de la guía | `Inventario/InventarioJugador.cs` | Código; no visto |
| Móvil: app propia "Recados" en vez de la imitación de WhatsApp; colores, bocadillos y letra Barlow | `Resources/Movil/movil_chats.png`, `movil_chat.png` (generadas con `WrongDay/GenerarFondosMovil.py`), `Movil/Movil.cs` | Imágenes revisadas; en Play no se pudo abrir el móvil (Unity sin foco no anima) |

Copias de las imágenes antiguas del móvil: `CopiaUIAnterior/` (raíz del repo). Capturas: `Documentacion/CapturasUI/`.
Arreglado de paso: el documento vacío de la campaña aparecía al empezar (`CampanaSecreta`, comprobación con `IsNullOrEmpty`).

## Pendiente
- Ver en Play: móvil, inventario, indicaciones, conducción, avisos, a 720p/1440p.
- Móvil: pantalla de inicio e iconos de apps propios, app de investigación con planos.
- Inventario: iconos renderizados de los modelos que no tienen icono.
- Transición entre días, pantalla de carga (`TransicionEscena.cs`), paneles de tiendas (`LocalesCiudad`), ascensor, bocadillos de NPC, sonidos de interfaz.

## Mecánicas nuevas (13-12-2026)

| Mecánica | Dónde | Estado |
|---|---|---|
| Conversaciones con opciones (ética, confianza en aliados, sospecha de Salas) | CampanaSecreta.cs | Compila. Sin probar en partida |
| Infiltración con guardias en la mansión (misiones 11 y 16) | AccionCampana.cs / CampanaSecreta.cs | Compila. Sin probar en partida |
| Tablero de pistas (Misiones → Tablero de pistas): 15 pruebas, 7 conclusiones | Movil/Movil.Pistas.cs | Compila. Sin ver en pantalla (el móvil no se abre desde MCP) |
| Taxi (J al volante) | Misiones/ActividadesCiudad.cs | Compila. Sin probar conduciendo |
| Carreras ilegales (Y, de noche, polígono) | ActividadesCiudad.cs | Ruta comprobada (36 puntos por calles). Carrera sin probar |
| Timba de blackjack (F, de noche, puerta del Bar El Cruce) | ActividadesCiudad.cs | Probada en Play con capturas |
| Apuestas en la pachanga (B al elegir dificultad) | Deportes/Pachanga.cs | Compila. Sin probar |
| Comentarios de vecinos según ética y lo que has hecho | Ciudad/VidaSocialCiudad.cs | Compila. Sin probar |
| 10 dibujos del hijo coleccionables | Ciudad/RecuerdosCiudad.cs + Resources/Coleccionables (GenerarDibujos.py) | Probado: aparecen, se cogen y se ven |
| 16 logros (partida + PlayerPrefs) y estadísticas finales | RecuerdosCiudad.cs / IntroduccionCiudad.cs | Aviso de logro visto en Play. Pantalla final sin ver |

# Mansión del presidente — progreso

Constructor: **Tools → Edificios → Construir mansión del presidente** (`Assets/Editor/Ciudad/ConstruirMansion.cs`).
Rehacerla borra solo el interior anterior de la mansión y vuelve a crearlo (no duplica).
Modelos: `Blender/Mansion/GenerarModelosMansion.py` → `Blender/Mansion/ModelosMansion.blend` y FBX en `Assets/WrongDay/Mansion/Models/`.
Planos SVG (generados con las mismas medidas): `Assets/WrongDay/Mansion/FloorPlans/` (versión Desarrollo y Jugador por planta).

## Hecho
- Planta baja: vestíbulo a doble altura con escalera de mármol, columnas, lámpara de araña, retrato y banderas; salón con chimenea; comedor para diez con la mesa puesta; cocina con isla; sala de reuniones; aseo; pasillo de servicio.
- Primera planta: galería, dormitorio del presidente, vestidor, baño presidencial, biblioteca (16 librerías con libros procedurales), despacho privado, dos habitaciones de invitados distintas.
- Sótano: garaje con 3 deportivos de exposición (copias sin física; los de la calle no se tocan), bodega, archivo (puerta con llave), sala de seguridad, cuarto de mantenimiento.
- 13 puertas, 44 luces (solo 3 con sombras), colliders de caja.
- Objetos de misión (`Elementos de misiones/Misión · <id>`): doc_actas_reunion, libro_falso_biblioteca, doc_agenda_presidente, telefono_despacho, caja_fuerte_despacho, carpeta_nombre_familia, plano_mansion, grabacion_seguridad.
- Puntos de cinemática en `Puntos de cinemática/`.

## Comprobado
- Compila. Capturas fijas (sin Play) de vestíbulo, salón, comedor, despacho, biblioteca, garaje y sala de seguridad.

## Pendiente
- Recorrido en Play: entrar por la puerta, escaleras (principal y del sótano), puertas.
- Los objetos de misión aún no están conectados a ninguna misión (la misión secreta no existe).
- Plano dentro del móvil (de momento solo los SVG).
- NPC (presidente, servicio), sonido ambiente, reflection/light probes, herramienta de pruebas.
- Más detalle en cocina, baños y habitaciones de invitados (usan las plantillas de `Habitacion`).

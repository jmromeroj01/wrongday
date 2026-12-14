# Personajes femeninos — progreso

## Versión 3 (14/12/2026, Javier): retoques sobre la V2 y 4 vecinas nuevas
Script: `Assets/WrongDay/Blender/ModelarPersonajesFemeninosV3.py` (parte del V2; se puede lanzar sin ventana:
`WD_ASSETS=<ruta a Assets> blender -b -P ModelarPersonajesFemeninosV3.py`). Después, en Unity:
**Wrong Day > Character Studio > 1 · Preparar mallas femeninas**.
- Cuello más corto y ancho con trapecio; cabeza un poco más grande y baja; mandíbula menos picuda.
- **Manos con cinco dedos** sobre los huesos de los dedos del esqueleto (antes manoplas): se ven los gestos.
- Jersey y sudadera con cuello redondo (antes dejaban medio pecho al aire).
- Falda medida sobre el cuerpo real: empieza en la cintura y ya no sobresale ni la atraviesa nada.
  Con falda, la rebeca es corta (hasta la cintura) para que la falda no la atraviese.
- Bajo de chaquetas y rebecas recto (antes en escalera).
- **Estatura**: ya no miden todas 1,83 m. `AspectoPersonaje.Estatura` escala cada modelo (1,58–1,74 m)
  desde el Animator; `Restaurar` devuelve la escala original.
- Vecinas nuevas: `NPC_Mujer_Oficina`, `NPC_Mujer_Deportista`, `NPC_Mujer_Abuela`, `NPC_Mujer_Estudiante`.
  En `ConversacionesCiudad.json` ahora ningún modelo se repite más de 2 veces (antes hasta 4):
  Mara y Sira → Oficina · Celia y Olga → Abuela · Elena y Luz → Estudiante · Noa y Duna → Deportista.
  El casino también las usa.
- Siguen pendientes de la V2: costura de hombro/axila de las chaquetas y revisar primeros planos de cinemáticas.

## Versión 2 (14/12/2026): rediseño desde cero
Script: `Assets/WrongDay/Blender/ModelarPersonajesFemeninosV2.py` · fuente: `PersonajesFemeninosV2.blend`.
La versión 1 (malla masculina deformada) está copiada en `Backup_Personajes_V1/` (fuera de Assets).

Del modelo base SOLO se conserva el esqueleto (65 huesos), para que sirvan todas las animaciones Humanoid.
- Cuerpo nuevo con el modificador Skin sobre las articulaciones + subdivisión: caderas, cintura, pecho, hombros, piernas y brazos con radios propios; la complexión (0–1) cambia la silueta.
- Cabeza nueva: cráneo, mandíbula ovalada, mentón, pómulos, nariz, ojos (blanco + iris), pestañas, cejas, labios y orejas; 5 parámetros por cara.
- Pelo modelado: media melena con flequillo, moño alto, trenza, pixie, coleta, corto rizado de señora mayor, afro, largo ondulado.
- Ropa: chaqueta con solapas, rebeca con botones, jersey, sudadera con capucha, vestido con cinturón, falda, falda larga, pantalón, medias, zapatos. Accesorios: gafas, pendientes.
- Pesos automáticos del esqueleto; cabeza, pelo y gafas en el hueso Head; trenza y melena larga repartidas con spine_03; faldas en la pelvis con poco peso de los muslos.

| Modelo | Personaje | Edad | Diseño |
|---|---|---|---|
| Lucia_Ferrer | Lucía Ferrer, periodista | joven adulta | media melena con flequillo, gafas, americana oliva, vaqueros |
| Inspectora_Navas | Inspectora Navas | adulta | complexión fuerte, moño alto, traje azul marino |
| Pareja_Protagonista | pareja del protagonista | adulta | trenza, jersey granate, falda, pendientes |
| NPC_Mujer_Pelirroja | vecinas | joven | pixie, sudadera verde, zapatillas blancas |
| NPC_Mujer_Rubia | vecinas | joven | coleta, cazadora vaquera clara |
| NPC_Mujer_Canosa | vecinas | mayor | rebeca, falda larga, gafas, espalda algo encorvada |
| NPC_Mujer_Rizos | vecinas | adulta | afro, jersey mostaza |
| NPC_Mujer_Morena | vecinas | joven adulta | pelo largo ondulado, vestido rojo |

No hay personajes adolescentes femeninos en la historia (el hijo es varón), así que no se ha creado ese modelo.

## Pruebas reales
- Render en Blender de los 8 personajes (frente, 3/4 y cara) en 3 iteraciones: `Capturas_Desarrollo/16_Rediseno_Personajes/`.
- Play en Character_Testing: los 8 caminan con la animación del juego junto al modelo masculino.
- Play en MapaV1: 17 vecinas activas con el nuevo modelo (Inés capturada caminando por la calle) y ningún error de consola.
- Las integraciones de la versión 1 (campaña, familia, casino) cargan el modelo por nombre, así que usan la versión 2 sin cambios de código.

## Pendiente / limitaciones
- Altura: todas miden lo mismo, porque el esqueleto y el Avatar son los del modelo base.
- Manos sin dedos separados (manopla low poly): los dedos de las animaciones no se ven.
- En las chaquetas, la costura hombro/axila se ve algo irregular al mover los brazos; el borde superior de la falda sobresale un poco de la cintura.
- Sin revisar visualmente: cinemáticas con primeros planos, sentarse, objetos en la mano.
- Falta volver a grabar la toma 036 del tráiler.

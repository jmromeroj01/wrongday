# Campaña de investigación — "Wrong Day"

Código: `Assets/Scripts/Cinematicas/CampanaSecreta.cs` (componente en `Managers` de MapaV1).
Pruebas: **Tools → Finales → Probar finales → Campaña de investigación** (en Play; salta a cualquier misión).

## La historia
El protagonista es el chófer del presidente **Varela**. Cada lunes le llevaba a una nave del polígono, donde
**Ernesto Salas** (jefe de gabinete) entregaba bolsas de dinero negro a **Bermúdez**, el empresario que lo blanquea.
El chófer era el único testigo. Para desacreditarle, Salas (con el visto bueno de Varela) secuestra a su familia:
si el chófer pasa un mes robando y endeudándose para pagar 100.000 €, nadie le creerá, y el rescate acabará
blanqueado en el polígono como las demás bolsas.

Pista preparada desde el principio: en la introducción, el mensaje de *Presidencia* y el de los secuestradores
llegan casi a la vez. En el capítulo IV se descubre que el teléfono privado del presidente llamó al número de los
secuestradores 20 minutos después de que el chófer le dejara en casa.

Falso aliado: **Salas**, que "ayuda" al principio para saber qué averigua el protagonista (su letra en la tarjeta
coincide con la de la dirección escrita en la caja fuerte). Aliados reales: **Lucía Ferrer** (periodista),
**Tomás Rey** (ex escolta despedido), **inspectora Navas** (policía honrada).

## Misiones (21) — día de desbloqueo / último día
| # | Capítulo | Misión | Días | Tipo de juego |
|---|---|---|---|---|
| 1 | I Algo no encaja | Número oculto | 1-5 | ir, conversación |
| 2 | I | Turno de mañana | 2-6 | mansión, conversación (presidente miente) |
| 3 | I | Martes | 3-7 | de noche, prueba (tique) |
| 4 | II Siguiendo el rastro | Un amigo en la escolta | 4-8 | conversación (Tomás) |
| 5 | II | La cinta | 5-8 | contrarreloj, prueba |
| 6 | II | Lo que dice la cinta | 6-9 | conversación (coche de Salas) |
| 7 | II | El señor Salas | 7-10 | conversación, prueba (tarjeta) |
| 8 | III Demasiadas coincidencias | Nave 7 | 8-11 | de noche, prueba, huida |
| 9 | III | V. | 10-13 | conversación (revelación) |
| 10 | III | Tomás no contesta | 12-15 | prueba, contrarreloj, conversación |
| 11 | IV El hombre detrás de todo | Turno de noche | 14-17 | mansión: 4 pruebas, huida |
| 12 | IV | El número | 16-19 | conversación (el motivo) |
| 13 | V Ahora vienen a por ti | Casa | 18-21 | contrarreloj, prueba, huida |
| 14 | V | La periodista | 20-23 | contrarreloj, prueba, comisaría |
| 15 | V | Persecución | 21-24 | huida (nivel 3) |
| 16 | VI La última pieza | El archivo | 23-26 | sótano de la mansión: 3 pruebas, huida |
| 17 | VI | La traición | 25-27 | conversación con Salas, huida |
| 18 | VI | La prueba definitiva | 26-28 | conversación con Navas y Lucía |
| 19 | VII No hay vuelta atrás | Último turno | 28-29 | conversación con Varela |
| 20 | VII | La víspera | 29-29 | reconocimiento, conversación |
| 21 | VIII Wrong Day | Wrong Day | 30-30 | conversación, huida, contrarreloj → final secreto |


## Reglas
- Una misión se abre con un mensaje en el móvil cuando la anterior está hecha y llega su día.
- Si pasa su último día sin completarla, la investigación se pierde (aviso de Lucía) y quedan los finales normales.
- Empezar tarde la hace imposible: la primera misión hay que empezarla antes del día 5 y cada una tiene su plazo.
- Cada paso es un objetivo guardado en Progreso → es un punto de control (al cargar se sigue desde ahí).
- Fallar un contrarreloj cuesta 1 hora; que te detengan en una huida, 2 horas. Nunca se pierde la campaña por un fallo.
- Las huidas de la campaña no restan ética (no son delitos del jugador).
- La ética cambia frases de Lucía, Tomás, Navas y Salas (variantes E+ / E-), nunca bloquea la campaña.
- Cada prueba se guarda como flag `prueba_<id>` y como nota en el móvil (app de Notas), y no se puede coger dos veces.
- Al entrar en la fábrica el día 30 se pone `mision_secreta_completada = 1` y el reloj avanza al final del plazo:
  se reproduce "Contra todo pronóstico" (que ya decía "No traigo vuestro dinero… Escuchad las sirenas").

## Comprobado
- Compila. En Play: la misión 1 se registra en el móvil y se activa el día 1; al llegar a la cafetería empieza la
  conversación (personaje delante, cámara de cine, HUD oculto). Captura tomada.

## Pendiente / limitaciones
- No hay combate con enemigos con IA: la "acción" son huidas usando la policía/búsqueda existente y contrarrelojes.
- Los personajes usan 5 modelos de NPC de la ciudad: no hay modelos femeninos identificados para Lucía y Navas.
- Las conversaciones no se han reproducido enteras en Play (Unity sin foco apenas avanza fotogramas).
- No se ha jugado ninguna misión de principio a fin ni el día 30 completo.
- El plano de la mansión en el móvil sigue sin hacer.

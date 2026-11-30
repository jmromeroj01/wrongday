# Wrong Day

## Fase 1 · Proyecto y arquitectura

- El personaje jugable de `PruebaCamara` utiliza `Caballero_Final`. El rig, el Animator y los sistemas de movimiento, máscara, inventario y diálogo se reutilizan.
- El guardado de misiones, contadores y posición vive en `Progreso`. El móvil ya presenta las misiones y conserva sus propios datos. El catálogo `Resources/misiones.json` está vacío.
- `MapaV1` contiene el mapa disponible. Las escenas `MapaV1` y `PruebaCamara` carecen de datos NavMesh horneados. `NPCs/NPC_Showcase.unity` sirve de catálogo visual de personajes.
- `NPCs/Materials/Presentacion_Suelo.mat` tenía cambios locales antes de esta fase.

## Fase 2 · Tiempo, plazo y economía

- El calendario comienza el 1 de noviembre de 2026 a las 08:00. El plazo termina el 1 de diciembre a las 00:00. La fecha inicial es una decisión provisional de implementación.
- En `PruebaCamara`, selecciona **Directional Light** para ajustar el ritmo, la luz del amanecer y del atardecer, el objetivo económico y la hora de despertar en **Reloj Escena**. Durante Play, la opción **Dormir hasta la hora configurada** del menú del componente permite probar el avance. El método público `Dormir` puede conectarse a un evento de una cama.
- Abre **Misiones** en el móvil para consultar la hora del mundo, el efectivo, el saldo bancario, el dinero que falta y los días disponibles.
- Ingresos, pagos, traspasos y recompensas utilizan los contadores de `Progreso` y registran sus movimientos en el guardado existente. Las partidas antiguas conservan el efectivo y arrancan el calendario en el día inicial.
- `AlAvanzarTiempo` entrega el intervalo completo. Los futuros eventos que tengan hora fija pueden comprobar si el reloj la ha cruzado incluso tras dormir. `EnHorario` admite turnos nocturnos.
- **Probado fuera de Play Mode:** cálculo del plazo, sueño, horarios nocturnos, saldo previo, traspaso, pago, recompensa única y guardado/carga en un archivo aislado con sustitutos de las API de Unity.
- **Compilación:** el compilador de Unity 6000.6.0f1 compiló los scripts de ejecución del proyecto, incluido `RutinaNpc`. Solo emitió avisos de API obsoleta en el móvil. Unity en modo batch no llegó a ejecutar la validación por fallos de conexión con su servicio de licencias.
- **Pendiente de Play Mode:** aspecto del ciclo solar, encuadre y actualización de la app de misiones. Faltan camas interactivas, comercios y salarios configurados como contenido jugable.

## Fase 3 · Navegación de NPC

- `RutinaNpc` utiliza `NavMeshAgent` y consulta el calendario del juego para escoger destinos. Admite desfases por identificador, variación de velocidad, interrupción de destinos y pausa para futuras conversaciones.
- En una escena con NavMesh horneado, añade el componente a un NPC y asigna un identificador y los destinos de sus turnos. Los horarios se introducen en minutos desde medianoche. El parámetro de velocidad del Animator es opcional.
- **Pendiente de Play Mode:** recorrido real, cambios de tramo, obstáculos, interrupción y reanudación con los modelos existentes. Todavía falta colocar los destinos y hornear la navegación en una escena de pruebas o en el mapa.

## Fases 4 a 11 · Pendientes

4. Necesidades, establecimientos, compra de productos y reserva de asientos.
5. Memoria y relaciones persistentes, diálogos condicionados y respuestas del jugador.
6. Misiones dinámicas, condiciones y objetivos conectados con ubicaciones reales.
7. Turnos de chófer, conducción, eventos narrativos y desenlaces configurables.
8. Animación y combate virtual, requisitos de inventario y consecuencias ficticias.
9. Nivel de búsqueda, patrullas, persecución y detención ficticia.
10. Integración de los nuevos sistemas con teléfono, inventario y guardado.
11. Herramientas de autoría, niveles de simulación, rendimiento y pruebas integrales.

## Archivos de esta entrega

- Nuevos: `Scripts/Progreso/Progreso.Mundo.cs`, `Scripts/Progreso/RelojEscena.cs`, `Scripts/Movimiento/RutinaNpc.cs`, sus metadatos y este documento.
- Modificados: `Scripts/Progreso/Progreso.cs`, `Scripts/Menu/Movil.cs`, `Scripts/Menu/Movil.Aplicaciones.cs` y `Scenes/PruebaCamara.unity`.

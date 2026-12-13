# Rediseño de edificios — progreso (13-12-2026)

## Hecho y comprobado en Play (capturas en Assets/Screenshots, 15:43–15:47)
| Local | Puerta | Fachada | Interior |
|---|---|---|---|
| Bar El Cruce | movida al hueco real del modelo (x 47.9) | placa "El Cruce", pizarra con menú, terraza 2 mesas, luz cálida | barra con botelleros, tirador, caja, taburetes, 2 mesas de comedor, pizarra |
| Máscaras | ya estaba en su hueco; hoja de cristal | letrero "MÁSCARAS · Disfraces y fiesta" tapa "Trendy Gift Shop", maniquí, macetero | vitrina, percheros, maniquíes, espejo |
| Armería | ok | "ARMERÍA PRADO" + placa lateral + reja | expositores de armas, vitrina, archivador, aviso |
| Mi piso | ok | número 27, buzón, felpudo, macetero | sofá, mesa baja, mueble TV, escritorio, silla (la cama original se mantiene para dormir) |
| Taller La Nave | puerta doble | letrero amarillo, 2 persianas, neumáticos, bidones | bancos de trabajo, cajas de herramientas, gato, compresor, neumáticos, manchas de aceite |
| Café del Norte | ok; hoja de cristal | letrero "Café del Norte" tapa "PIZZA", pizarra, 3 mesas de terraza | cafetera, molinillo, vitrina de bollería, estantes con tazas y café, 5 mesas |
| Estación Oeste | movida al hueco real (x 26.85) | "ESTACIÓN OESTE" tapa "Restaurant", banco, máquina de billetes | panel de salidas, bancos, máquinas, monitores, fuente de agua |
| Hospital | puerta doble de cristal | letrero + "Urgencias 24 h", cruz, banco; parada de bus apartada (x 205.5, escena guardada) | sala de espera, camilla, archivadores, aviso |
| Comisaría | movida a la fachada (z 171.1); puerta doble | "COMISARÍA", luz azul, tablón | sala de espera, archivadores, aviso de turnos |
| Banco Central | sin tocar | sin tocar | sin tocar |

- Quitados todos los carteles flotantes ("Placa" + texto sobre cada puerta). Los nombres internos (`Nombres[]`, mapa, móvil, misiones) siguen igual.
- El nombre dentro de cada local ahora es una placa en la pared del fondo, no texto suelto.

## Archivos
- Nuevos: `Scripts/Ciudad/DecoracionLocales.cs`, `Scripts/Ciudad/CatalogoLocales.cs`, `Resources/Locales/CatalogoLocales.asset`,
  `Resources/Locales/Modelos/*.fbx` (43 modelos), `WrongDay/Blender/ModelarLocales.py`, `WrongDay/Blender/LocalesWrongDay.blend`.
- Modificados: `Scripts/Ciudad/LocalesCiudad.cs` (coordenadas de 3 puertas, puertas dobles/cristal, llamadas a DecoracionLocales), `Scenes/MapaV1.unity` (solo la parada de bus).

## Pendiente / sin comprobar
- No he recorrido con el personaje cada puerta doble (solo capturas); falta probar entrar/salir en Hospital, Comisaría y Taller.
- No revisado de noche.
- Los edificios de la ciudad sin interior (resto de viviendas) no se han tocado.
- El espejo de Máscaras y los expositores de la Armería se ven algo simples.

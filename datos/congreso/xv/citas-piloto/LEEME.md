# Citas del piloto de la XV legislatura

Las 26 citas con que empieza la beta, de los 13 perfiles piloto, preparadas en T12 (D-28 en `docs/decisiones.md`). Son borradores: ninguna se publica sin que una persona la contraste con el Diario de Sesiones. La regla, resumida, está en [fuentes y evidencias](../../../../docs/fuentes-y-evidencias.md#perfiles-y-citas-del-piloto).

| Fichero | Qué es |
| --- | --- |
| `citas.json` | Los perfiles, los diarios citados y cada cita, con su fecha, su referencia y su texto |

## Perfiles

El portavoz titular de cada uno de los nueve grupos parlamentarios y, en los cuatro con más diputados al disolverse la Cámara, el primero de sus portavoces adjuntos en la lista de la Junta, que los ordena por apellido. Salen de la [Junta de Portavoces](https://www.congreso.es/es/junta-de-portavoces), consultada el 8 de diciembre de 2026: quien ocupaba el puesto el 6 de octubre de 2026, el día en que se disolvieron las Cámaras (Real Decreto 806/2026, de 5 de octubre). La portavocía del Grupo Mixto rota: Néstor Rego Candamil era su titular desde el 1 de octubre.

El tamaño de cada grupo sale de los ficheros abiertos de diputados del 8 de diciembre de 2026, completos (la [muestra](../muestra/LEEME.md) solo toma unas filas): los 137 en activo más los 213 que causaron baja el 6 de octubre, 350 en total.

| Grupo | Diputados | Perfil | Puesto | Citas |
| --- | --- | --- | --- | --- |
| Popular en el Congreso | 137 | Ester Muñoz de la Iglesia | Portavoz | 23/09/2026 (núm. 207, pág. 11) y 30/09/2026 (núm. 209, pág. 12) |
| | | Cayetana Álvarez de Toledo Peralta-Ramos | Portavoz adjunta | 16/09/2026 (núm. 205, pág. 22) y 30/09/2026 (núm. 209, pág. 24) |
| Socialista | 121 | Patxi López Álvarez | Portavoz | 03/09/2026 (núm. 201, pág. 54) y 02/10/2026 (núm. 210, pág. 25) |
| | | Javier Alfonso Cendón | Portavoz adjunto | 11/06/2026 (núm. 191, pág. 39) y 23/07/2026 (núm. 199, pág. 100) |
| VOX | 32 | María José Rodríguez de Millán Parro | Portavoz | 23/09/2026 (núm. 207, pág. 13) y 30/09/2026 (núm. 209, pág. 25) |
| | | José María Figaredo Álvarez-Sala | Portavoz adjunto | 30/09/2026 (núm. 209, pág. 17) y 02/10/2026 (núm. 210, pág. 46) |
| Plurinacional SUMAR | 26 | Verónica Martínez Barbero | Portavoz | 29/09/2026 (núm. 208, pág. 19) y 02/10/2026 (núm. 210, pág. 53) |
| | | Alberto Ibáñez Mezquita | Portavoz adjunto | 15/09/2026 (núm. 204, pág. 20) y 02/10/2026 (núm. 210, págs. 22 y 23) |
| Mixto | 9 | Néstor Rego Candamil | Portavoz | 30/09/2026 (núm. 209, págs. 78 y 79) y 02/10/2026 (núm. 210, pág. 11) |
| Junts per Catalunya | 7 | Míriam Nogueras i Camero | Portavoz | 16/09/2026 (núm. 205, pág. 11) y 02/10/2026 (núm. 210, pág. 17) |
| Republicano | 7 | Gabriel Rufián Romero | Portavoz | 09/09/2026 (núm. 202, pág. 10) y 02/10/2026 (núm. 210, pág. 20) |
| Euskal Herria Bildu | 6 | Mertxe Aizpurua Arzallus | Portavoz | 03/09/2026 (núm. 201, pág. 37) y 16/09/2026 (núm. 205, pág. 13) |
| Vasco (EAJ-PNV) | 5 | Maribel Vaquero Montero | Portavoz | 30/09/2026 (núm. 209, pág. 32) y 02/10/2026 (núm. 210, pág. 13) |

Cobertura: cuatro citas de cada uno de los cuatro grupos mayores y dos de cada uno de los otros cinco. Cinco son traducciones del diario: las dos de Rego Candamil (del gallego), las dos de Nogueras i Camero (del catalán) y la de Vaquero Montero del 02/10/2026 (del euskera).

## Regla de selección

La misma para todos los perfiles. Nadie elige las frases:
1. **Días.** Los dos últimos días de Pleno antes del 6 de octubre de 2026 en que intervino, según los diarios de esas sesiones (núms. 191 a 210; el 200 es de la Diputación Permanente).
2. **Intervención.** La primera de ese día, con lo que sigue tras una breve interrupción de la Presidencia.
3. **Párrafo.** El primero que no es solo un saludo ni una frase cortada. `skipped` dice lo que se saltó: el texto del diario y, entre corchetes, las notas de quien preparó el lote.
4. **Corte.** Si pasa de 500 caracteres, se corta al final de la última frase completa dentro de ellos y se marca con « […]». Si la primera frase ya pasa de 500, va entera.
5. **Texto.** Literal, con las acotaciones del diario («(Aplausos)», «(Rumores)»). De una intervención en catalán, euskera o gallego, la traducción al castellano que publica el diario. La referencia lo dice.

La referencia da la página, lo que se debatía según el epígrafe del diario y el expediente. Lo que se debatía es a quién se dirige la pregunta, quién comparece y sobre qué, o la fase y la iniciativa. La iniciativa va sin fechas y sin los números de las normas que cita, con su objeto abreviado si no cabe en los 200 caracteres de la referencia.

## Campos de `citas.json`

| Campo | Qué es |
| --- | --- |
| `profilesSource` | De dónde salen los perfiles y cuándo se consultó |
| `profiles[]` | Cada perfil: `codParlamentario`, `fullName` (como en su ficha), `group`, `role` (su puesto en la Junta de Portavoces) y `url` (su ficha) |
| `sources[]` | Cada diario: `issue` (su número), `url` (el texto íntegro en HTML, que es la fuente de las citas), `pdf` (la edición en PDF), `title`, `publisher`, `publishedOn` y `accessedOn` |
| `statements[]` | Cada cita: `codParlamentario`, `person`, `statedOn`, `issue` (su diario), `pages`, `section` (el epígrafe del orden del día), `initiatives` (los expedientes), `originalLanguage` (si es una traducción), `reference` (la que lleva en el archivo), `skipped`, `text` y, si hay que mirarla en el PDF, `checkInPdf` |

## Cómo se comprobó

El 8 de diciembre de 2026, Claude, con un script que no está en el repositorio:
- Sacó los días de la lista de intervenciones de cada perfil en congreso.es. Los expedientes y el texto los sacó del texto íntegro del diario (`sources[].url`), que marca cada página («Página 11») y quién habla («El señor REGO CANDAMIL:»).
- Comparó cada cita con ese texto: que esté literal tras la etiqueta de quien habla, en las páginas de su referencia, que sea su primera intervención del día y que empiece un párrafo o siga a la etiqueta, y que el corte siga la regla.
- Abrió la ficha de los 13 perfiles y la comparó con lo importado (nombre, cargo, grupo y formación electoral). Coinciden, y se registró con `importar-diputados comprobar` (`docs/importacion.md`).

El 9 de diciembre, la revisión editorial buscó la etiqueta de cada perfil en todos los diarios del Pleno del periodo. A tres perfiles les faltaba el Pleno del 16 de septiembre de 2026 (núm. 205): Álvarez de Toledo, Nogueras i Camero y Aizpurua Arzallus. Claude cambió sus citas por las de ese día, con la regla. También añadió a las referencias lo que se debatía, porque solo daban el tipo de iniciativa. Ahora el script también comprueba los días de cada perfil y que lo que la referencia dice del debate esté en el epígrafe del diario. Los dos días deben ser los dos últimos diarios del Pleno en que aparece su etiqueta. Coinciden las 26.

El HTML del diario pierde los guiones de algunas palabras compuestas («decretos leyes») y muestra las rayas como guiones. Tampoco distingue la traducción del original: solo se deduce porque va después. Antes de publicarlas, hay que mirar en el PDF (`sources[].pdf`) las siete citas con `checkInPdf`:

| Cita | Qué mirar |
| --- | --- |
| Patxi López Álvarez, 03/09/2026 | Dos incisos entre guiones: en el PDF serán rayas |
| Patxi López Álvarez, 02/10/2026 | Un inciso entre guiones |
| Néstor Rego Candamil, 30/09/2026 | Que el texto citado es la traducción del diario |
| Néstor Rego Candamil, 02/10/2026 | Un inciso entre guiones y que el texto citado es la traducción del diario. El inciso («-y las considera-») no está en el original en gallego. Para la revisión editorial no cambia el sentido: el párrafo siguiente del original dice «aquilo que o BNG considera insuficiente» |
| Míriam Nogueras i Camero, 16/09/2026 | Que el texto citado es la traducción del diario |
| Míriam Nogueras i Camero, 02/10/2026 | Que el texto citado es la traducción del diario |
| Maribel Vaquero Montero, 02/10/2026 | «decretos leyes», que en el PDF llevará guion, y que el texto citado es la traducción del diario |

El PDF solo confirma el texto: la fuente de cada cita sigue siendo el HTML, y la cita, literal a él. Si el PDF da otro signo, como una raya o un guion, la cita no cambia, y `checkInPdf` ya anota la diferencia. Si da otras palabras, la cita no se publica. Cada traducción se compara, además, con el original de la misma página. Si cambia el sentido, la cita no se publica y el borrador se retira con ese motivo.

La cita de Ester Muñoz de la Iglesia del 23/09/2026 atribuye una situación penal a terceros sin nombrarlos: «los dos hombres fuertes del presidente del Gobierno en prisión». La persona responsable decide qué se hace con una cita así antes de publicarla («Pendiente de decidir» en [fuentes y evidencias](../../../../docs/fuentes-y-evidencias.md#pendiente-de-decidir)).

## Cómo se cargan

En la base de pruebas de T12 se crearon como borradores, sin temas, por las rutas del panel, y se comprobaron después contra este fichero. Allí, las tres citas que cambió la revisión se retiraron con un motivo que da el número de la que las sustituye. Para llevarlas a otra base:
1. Importar el lote de diputados (`docs/importacion.md`) y registrar la comprobación de la ficha de los 13 perfiles.
2. Revisar y publicar en el panel a cada perfil: sus citas no se ven mientras siga en borrador.
3. Crear cada cita en el panel («Citas», «Nueva cita») con su persona, su texto, su fecha, la fuente de su diario (`url`, `title`, `publisher`, `publishedOn` y la fecha en que se contrasta) y su referencia.
4. Contrastarla con el diario y, si coincide, publicarla. Las que llevan `checkInPdf`, después de mirarlas en el PDF. La de Ester Muñoz de la Iglesia del 23/09/2026, solo cuando se decida qué se hace con ella (ver «Cómo se comprobó»).

No hay comando que cargue un lote de citas («Pendiente» en `docs/decisiones.md`).

## Fuente

Congreso de los Diputados: Diario de Sesiones del Congreso de los Diputados, Pleno y Diputación Permanente, XV legislatura, núms. 191, 199, 201, 202, 204, 205 y 207 a 210, del 11 de junio al 2 de octubre de 2026. Se consultaron el 8 de diciembre de 2026, salvo el núm. 205, consultado el 9. Los perfiles salen de la Junta de Portavoces y de la ficha de cada diputado en la misma web.

Se reutilizan según el [aviso legal](https://www.congreso.es/es/cem/aviso-legal) del Congreso: sin alterar su contenido ni desnaturalizar su sentido, citando la fuente con su fecha, que en un diario es la de la sesión y va en su título, y con un uso diligente. Cada cita es un fragmento literal y lleva su diario y su página.

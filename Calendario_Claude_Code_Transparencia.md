# Calendario para construir la web de transparencia política con Claude Code

**8 semanas · 25 tareas · 8–10 horas por semana.** El calendario supone que desarrollas tú solo. Dedica unas dos horas a cada tarea y deja margen para probar, revisar fuentes y resolver imprevistos. La primera semana tiene cuatro tareas porque incluye la vista de roadmap. Las siguientes tienen tres. Si una tarea se atasca, divídela en dos sesiones y conserva su identificador y el orden de las dependencias.

El primer hito es abrir una ficha en local y seguir su declaración hasta la fuente. La beta cubrirá una legislatura del Congreso, con un directorio basado en fuentes oficiales y una muestra revisada de 10–15 personas de varios grupos. Usa los mismos criterios de selección y revisión en todos los grupos y haz público qué periodos y perfiles cubres. La cifra de perfiles es un objetivo de trabajo. Cada ficha puede tener distinta cobertura de citas, votos y economía.

**Stack de partida.** Next.js con TypeScript para la web y el panel, ASP.NET Core con Entity Framework Core para la API, PostgreSQL para los datos y Docker Compose para el entorno local. Empieza con importaciones manuales o por comando. Añade Quartz.NET cuando tengas un importador repetible y necesites ejecutarlo periódicamente.

## Cómo usar este calendario con Claude

Guarda este archivo en la raíz del repositorio. Empieza cada sesión con el identificador de una tarea, su comprobación y el alcance que vas a cubrir. Puedes pegar la fila de la tarea en Claude si estás trabajando desde el chat. En Claude Code puedes pedirle que lea el archivo y trabaje directamente en el repositorio. Si ya hay instrucciones de proyecto, consérvalas y añade solo las reglas que falten.

1. Abre una rama corta para la tarea, por ejemplo `t01-arranque`. Cuando exista el roadmap, marca la tarea en curso con `node scripts/roadmap.mjs start TXX`.
2. Pide a Claude que revise el estado del repositorio, describa el cambio en pocos pasos y lo implemente.
3. Comprueba el resultado en el navegador o mediante el comando de la tarea. Revisa el diff, especialmente las migraciones, los permisos y las URLs de origen.
4. Si pasa la comprobación, ejecuta `node scripts/roadmap.mjs complete TXX` y guarda el cambio de estado junto con la tarea. Si falla, deja la tarea en curso y cierra el fallo antes de empezar una tarea que dependa de esta.

La columna «Depende de» indica qué tareas deben estar terminadas antes y, entre paréntesis, qué aporta cada una. Solo recoge lo que la tarea necesita, no el orden del calendario: si hay varias disponibles, sigue el orden. `node scripts/roadmap.mjs show TXX` muestra el estado de cada dependencia y el criterio de cierre, y `start` no empieza una tarea a la que le falte alguna.

Prompt reutilizable:

```text
Lee Calendario_Claude_Code_Transparencia.md y las instrucciones del repositorio.
Trabaja únicamente en la tarea TXX. Revisa las dependencias de la tarea y el
estado de Git. Describe en tres pasos el cambio y ejecútalo en esta sesión.

Conserva los cambios existentes y haz el cambio más pequeño que cumpla el
criterio de aceptación. Usa los datos de prueba y las fuentes de la tarea.
Si faltan datos reales, muestra el estado «Sin dato publicado» o «Pendiente
de revisar», según corresponda. Los ejemplos inventados van marcados como demo.

Si el roadmap ya existe, marca la tarea en curso con
`node scripts/roadmap.mjs start TXX`. Ejecuta el criterio de aceptación y
los tests afectados. Si se cumple el criterio y se han hecho las
comprobaciones pertinentes, cierra con `node scripts/roadmap.mjs complete TXX`
y guarda el JSON junto con el cambio. Si falta alguna comprobación, deja
la tarea en curso e indica qué falta. Dime qué cambió, qué comprobaste y
cómo puedo reproducir el resultado.
```

## Semana 1 · Primera ficha funcionando de extremo a extremo

| Tarea | Qué pedir a Claude | Depende de | Se puede cerrar cuando |
|---|---|---|---|
| T01 | Crea el repositorio con `web/`, `api/` y PostgreSQL en Docker Compose. Añade `.env.example`, instrucciones de arranque y un endpoint de salud. | — | La web abre en local, `GET /health` responde y la API se conecta a PostgreSQL. |
| T01A | Incorpora `/roadmap` y enlázalo desde la web. Carga las 25 tareas desde el JSON, añade el comando de actualización y deja sus reglas en las instrucciones del repositorio. Haz esta tarea justo después de T01. | T01 (la web en marcha) | La vista muestra el porcentaje global y por semana. Al cerrar una tarea verificada el total sube 4 puntos. Con las 25 terminadas, muestra el 100 %. |
| T02 | Crea la primera migración con partidos, personas, fuentes y declaraciones. Añade dos declaraciones ficticias identificadas como demo, una pública y otra en borrador. | T01 (la API conectada a la base) | Una base vacía se puede preparar desde cero y repetir la carga de demo conserva el mismo número de registros. |
| T03 | Muestra una ficha en `/politicos/[slug]` leyendo la API. Incluye una cita de demo, su fecha y su referencia de ejemplo. | T02 (personas, fuentes y declaraciones) | El navegador muestra el dato de la base, omite el borrador y un identificador inexistente devuelve 404. |

Prompt listo para iniciar T01:

```text
Implementa T01 del calendario. Inspecciona primero el repositorio. Si está
vacío, crea web/ con Next.js App Router y TypeScript, api/ con ASP.NET Core
y PostgreSQL para desarrollo mediante Docker Compose. Añade GET /health,
.env.example y un README con los comandos exactos de arranque.

Limita esta tarea al entorno de desarrollo y a comprobar la conexión de
la API con PostgreSQL. Arranca los servicios si el entorno lo permite.
Verifica la web y el endpoint de salud, y dime cómo repetir la prueba.
Indica cualquier requisito local que hayas encontrado.
```

## Seguimiento del avance en la propia web

En `/roadmap` se verá el avance de toda la beta y el de cada semana. Cada tarea puede estar pendiente, en curso o terminada. La fecha de cierre aparece al terminarla. El porcentaje global es `tareas terminadas / 25 × 100`. Abrir una tarea cambia su estado. Terminarla después de verificarla suma cuatro puntos porcentuales.

El estado vive en `roadmap.json`, dentro de la ruta de Next.js. El paquete `Roadmap_NextJS.zip` incluye la página, las 25 tareas, sus estilos y el comando de actualización. En T01A, Claude lo integra, enlaza la vista desde la web y copia la regla de actualización del final de este calendario a `CLAUDE.md` o a las instrucciones que ya utilice el repositorio. Registra el cierre de T01 si el arranque ya está comprobado.

```bash
node scripts/roadmap.mjs show T02
node scripts/roadmap.mjs start T02
node scripts/roadmap.mjs complete T02
node scripts/roadmap.mjs reopen T02
node scripts/roadmap.mjs check
```

En desarrollo, el cambio se ve al recargar la vista. En la web pública, se verá cuando se despliegue el commit con el JSON actualizado. Ejecuta `check` en la validación del repositorio. Reabre una tarea si deja de cumplir su criterio de aceptación. Mantén las 25 tareas para medir esta beta y abre otro roadmap para ampliaciones posteriores.

## Semana 2 · Directorio, historial y búsqueda

| Tarea | Qué pedir a Claude | Depende de | Se puede cerrar cuando |
|---|---|---|---|
| T04 | Añade institución, legislatura, cargos y pertenencia a partido o grupo parlamentario con intervalos de fechas, si constan en la fuente. | T02 (personas, partidos y declaraciones) | Una persona puede tener varios cargos y un cambio de grupo conserva el grupo que le correspondía en un acto anterior. |
| T05 | Crea los listados de partidos y políticos y la ficha de partido con enlaces a las personas documentadas. | T03 (la ficha), T04 (los cargos y sus periodos) | Desde el directorio se llega a una ficha en móvil y se ven los cargos y sus periodos. |
| T06 | Etiqueta las declaraciones con temas como vivienda, sanidad e impuestos. Implementa búsqueda en PostgreSQL y filtros por persona, partido, tema y fechas. | T04 (el partido o grupo de cada fecha) | Se pueden combinar filtros, compartir la URL del resultado y ver un mensaje claro cuando no hay coincidencias. |

## Semana 3 · Panel privado y flujo editorial

| Tarea | Qué pedir a Claude | Depende de | Se puede cerrar cuando |
|---|---|---|---|
| T07 | Protege el panel y sus operaciones de escritura con una cuenta interna y autorización en la API. | T01 (la web y la API) | Una petición directa sin credenciales tampoco puede crear, modificar o publicar datos. |
| T08 | Añade formularios privados para crear y editar partidos y personas, con validación, registro de origen y enlaces públicos estables. | T05 (el directorio), T07 (el panel protegido) | Puedes añadir un partido y una persona con sus fuentes desde el panel y encontrarlos en el directorio al publicarlos. |
| T09 | Crea y edita declaraciones con autor, fecha, fuente y referencia a página, minuto o sección cuando exista. Implementa borrador, publicación, retirada e historial de correcciones. | T06 (el buscador), T08 (los formularios del panel) | La API rechaza una publicación sin fuente. El borrador queda privado y la retirada surte efecto tanto en la ficha como en el buscador. |

## Semana 4 · Primera importación desde el Congreso

| Tarea | Qué pedir a Claude | Depende de | Se puede cerrar cuando |
|---|---|---|---|
| T10 | Elige una legislatura según los archivos disponibles. Prepara un importador del listado oficial de diputados en CSV o JSON. Guarda el identificador de origen, la URL y la fecha de consulta. | T04 (legislatura, cargos y grupos) | Puedes procesar una muestra del archivo real y confrontar tres resultados con la fuente. |
| T11 | Añade una vista previa del lote con altas, coincidencias y errores. Envía los cambios a revisión y registra cada ejecución. | T08 (la edición manual), T10 (el importador) | Ejecutar dos veces el mismo lote deja los mismos registros. Los conflictos quedan pendientes y las correcciones manuales se conservan. |
| T12 | Incorpora las primeras intervenciones parlamentarias, por importación cuando el formato lo permita o por alta manual con referencia al Diario de Sesiones. | T09 (declaraciones con fuente y revisión), T11 (los diputados revisados) | Cada cita enlaza a su fuente y se ha contrastado con el texto original. El piloto tiene una muestra revisada de varios grupos. |

Como meta editorial inicial, prepara unas **20–30 declaraciones repartidas entre los perfiles piloto**. Si la fuente solo ofrece metadatos de una intervención, abre el Diario de Sesiones para sacar una cita breve con su contexto.

## Semana 5 · Votos y posiciones por temas

| Tarea | Qué pedir a Claude | Depende de | Se puede cerrar cuando |
|---|---|---|---|
| T13 | Añade votaciones nominales de ejemplo con expediente, texto o propuesta votada, fecha y voto registrado. Carga dos o tres votaciones oficiales. | T03 (la ficha), T10 (los diputados importados) | El voto de una persona se puede contrastar con el acta y la web distingue votos a favor, votos en contra, abstenciones y ausencias cuando constan. |
| T14 | Implementa posiciones por tema como resúmenes editoriales revisables. Vincula cada resumen a una cita, programa oficial o votación que el lector pueda abrir. | T06 (los temas), T09 (borradores y revisión), T13 (las votaciones) | Una posición queda respaldada por uno o varios documentos y su fecha. Si faltan evidencias, se muestra «Sin posición documentada». |
| T15 | Crea una comparación sencilla de dos partidos sobre un mismo tema. Señala quién emitió cada declaración y si procede de un programa, una intervención o una votación. | T14 (las posiciones por tema) | Puedes comparar, por ejemplo, vivienda durante un mismo periodo y abrir cada evidencia desde la comparación. |

## Semana 6 · Retribuciones, dietas e indemnizaciones

| Tarea | Qué pedir a Claude | Depende de | Se puede cerrar cuando |
|---|---|---|---|
| T16 | Modela conceptos económicos con importe decimal, moneda, periodo, alcance y fuente. Identifica si el importe es un baremo, una cifra declarada o un pago documentado. | T04 (los cargos) | Se puede registrar una cuantía vinculada al cargo y otra acreditada para una persona sin confundirlas. |
| T17 | Crea la edición y la sección pública de remuneración. Muestra concepto, periodo, categoría de evidencia y enlace a la fuente junto al importe. | T09 (borradores, publicación y correcciones), T16 (los conceptos económicos) | En una ficha se puede comprobar el baremo aplicable y en otra aparece «Sin dato publicado» si falta el importe. |
| T18 | Carga una muestra de asignaciones, dietas o indemnizaciones del piloto, según los documentos disponibles. Comprueba periodicidad, vigencia y conceptos antes de publicar. | T12 (los perfiles del piloto), T17 (la edición y la sección pública) | Se pueden verificar las cifras desde la ficha y los importes de distinto periodo o tipo aparecen claramente identificados. |

## Semana 7 · Bienes declarados y correcciones

| Tarea | Qué pedir a Claude | Depende de | Se puede cerrar cuando |
|---|---|---|---|
| T19 | Modela la declaración patrimonial como un documento fechado. Separa categorías como inmuebles declarados y otros bienes, conserva el periodo y registra valores solo cuando la fuente los indica. | T02 (personas y fuentes) | Una persona puede tener dos declaraciones fechadas, cada una enlazada a su documento original. |
| T20 | Carga manualmente tres a cinco declaraciones institucionales para probar el flujo. Revisa las condiciones de reutilización y muestra solo información pertinente, sin direcciones exactas ni identificadores personales innecesarios. | T12 (los perfiles del piloto), T19 (las declaraciones de bienes) | La ficha indica la fecha y el alcance de lo declarado y cualquier ausencia se muestra como falta de información. |
| T21 | Ofrece una vía visible para solicitar rectificaciones y tramítalas desde el panel. Asegura que editar o retirar también actualiza el detalle, las listas y el buscador. | T09 (la retirada y el historial de correcciones) | Puedes reproducir una rectificación completa, comprobar la versión pública y ver la acción registrada en el panel. |

## Semana 8 · Pruebas y beta

| Tarea | Qué pedir a Claude | Depende de | Se puede cerrar cuando |
|---|---|---|---|
| T22 | Recorre directorio, búsqueda, fuentes, edición y roadmap en escritorio y móvil. Comprueba navegación con teclado, resultados vacíos, publicación, retirada y permisos. | T01A (el roadmap), T21 (edición, retirada y rectificaciones) | Pasan los recorridos principales. Una copia de pruebas del roadmap verifica el 0 %, el avance al cerrar y el 100 % al terminar las 25 tareas. |
| T23 | Prepara preproducción, variables de entorno, una comprobación de compilación y migraciones, y una copia de seguridad comprobada mediante restauración. | T02 (las migraciones y la base) | Puedes reconstruir el entorno de prueba y restaurar la base en una instancia distinta. |
| T24 | Publica la metodología, el alcance y la fecha de actualización. Revisa con una muestra las citas, el etiquetado económico y las declaraciones de bienes. Prepara la beta para publicar. | T12 (las citas), T18 (las cifras económicas), T20 (las declaraciones de bienes), T22 (los recorridos probados), T23 (la preproducción) | La beta funciona en preproducción y tiene criterios claros para su apertura. Al abrirla, directorio, fichas, buscador y metodología funcionan desde la URL pública. |

## Reglas que conviene dejar en el repositorio

Puedes copiar este bloque a `CLAUDE.md` o integrar su contenido en las instrucciones que ya utilices.

```markdown
# Web de transparencia política

- Trabaja en una tarea del calendario cada vez. Respeta los cambios previos
  del repositorio y ejecuta una comprobación al terminar.
- Si ya existe el roadmap, marca la tarea en curso al empezarla. Márcala
  como terminada con `node scripts/roadmap.mjs complete TXX` después de que
  supere su criterio de aceptación. Guarda el JSON en el mismo cambio.
- La API conserva el origen de cada dato publicado. Guarda URL, fecha del
  hecho, fecha de consulta y referencia a página, minuto o sección cuando exista.
- Distingue partido, coalición, grupo parlamentario, persona y cargo.
  Respeta los periodos en fichas y filtros.
- Trata el programa de un partido, una cita personal y un voto como
  evidencias distintas. Vincula los resúmenes a sus fuentes.
- Los datos económicos muestran concepto, periodo y naturaleza de la cifra.
  Cuando falta un importe, conserva la ausencia del dato.
- El panel trabaja con borradores revisables y registra correcciones.
  Toda modificación exige autorización de la API.
- Usa ejemplos identificados como ficticios. Mantén fuera de Git las
  credenciales y los documentos que no deban redistribuirse.
```

Después de la beta, prueba a incorporar una segunda institución. El Parlamento de Cantabria puede servir como piloto autonómico. Añade importaciones programadas cuando una ejecución repetida y su revisión manual funcionen bien. Si el volumen de PDFs justifica OCR o IA, úsalos para preparar borradores con su referencia exacta y conserva la revisión editorial antes de publicar.

Para preparar la primera importación, parte del [catálogo de datos abiertos del Congreso](https://www.congreso.es/es/datos-abiertos) y del [apartado de transparencia de los diputados](https://www.congreso.es/es/transparencia/diputados). La [guía de Claude Code](https://code.claude.com/docs/en/overview) explica cómo usar las instrucciones de proyecto en `CLAUDE.md`.

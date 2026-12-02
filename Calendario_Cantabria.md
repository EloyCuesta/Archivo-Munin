# Piloto de Cantabria

**4 semanas · 12 tareas.** Lleva al Parlamento de Cantabria lo mismo que la beta hace con el Congreso: directorio, fichas, citas, votos, posiciones, retribuciones y bienes declarados, cada dato con su fuente oficial. De momento solo cubre Cantabria. Otra comunidad tendría su propio plan y su propio roadmap.

El avance se ve en `/roadmap/cantabria`. El estado vive en `web/app/roadmap/cantabria/roadmap.json`. Este plan no cambia la beta: sus 25 tareas siguen midiendo el Congreso en `/roadmap` ([Calendario_Claude_Code_Transparencia.md](Calendario_Claude_Code_Transparencia.md)).

## Alcance
- Una legislatura del Parlamento de Cantabria, con un directorio basado en fuentes oficiales y una muestra revisada de perfiles de todos los grupos.
- Los mismos criterios de selección, revisión y presentación que la beta (`docs/fuentes-y-evidencias.md`). Se hace público qué periodos y perfiles cubre.
- Se reutiliza lo que construye la beta: modelo, panel, importadores, fichas y buscador. Cada tarea regional depende de las tareas de la beta que indica su columna «Depende de» y no las duplica.

## Cómo se trabaja
Igual que una tarea de la beta, con la skill `tarea-del-calendario` (procedimiento en `docs/procedimientos/tarea-del-calendario.md`):

1. Consulta la tarea con `node scripts/roadmap.mjs show CANNN`: muestra sus dependencias con su estado y el criterio de cierre.
2. Abre una rama corta, por ejemplo canNN-descripcion, y marca la tarea en curso con `node scripts/roadmap.mjs start CANNN`, que no la empieza si le falta alguna dependencia.
3. Implementa el cambio más pequeño que cumpla el criterio de aceptación.
4. Si lo cumple, ciérrala con `node scripts/roadmap.mjs complete CANNN` y guarda el JSON en el mismo commit. Si falta una comprobación, se queda en curso.

Cada tarea terminada suma unos 8 puntos (100 / 12).

## Fuentes
Las oficiales del Parlamento de Cantabria: su composición, el Diario de Sesiones, el Boletín Oficial del Parlamento de Cantabria y, si los publica, los datos de retribuciones y las declaraciones de bienes. Cuando un dato solo consta en el Boletín Oficial de Cantabria, se usa esa publicación. CAN04 fija las URL exactas y las añade a `docs/fuentes-y-evidencias.md`.

## Semana 1 · Institución y apartado regional

| Tarea | Qué pedir a Claude | Depende de | Se puede cerrar cuando |
|---|---|---|---|
| CAN01 | Registra el Parlamento de Cantabria como institución autonómica, con la legislatura elegida y sus fechas. Distingue el ámbito estatal del autonómico en cargos, fichas y filtros. | T04 | Una persona puede tener un cargo en el Congreso y otro en el Parlamento de Cantabria, cada uno con su periodo, y los filtros los separan. |
| CAN02 | Añade los partidos de ámbito autonómico, las organizaciones territoriales de los partidos estatales cuando la fuente las distinga y los grupos parlamentarios del Parlamento de Cantabria, con sus intervalos de fechas. | T04, T08 | Un grupo del Parlamento de Cantabria no se confunde con el grupo del mismo partido en el Congreso, y un cambio de grupo conserva el que correspondía en cada fecha. |
| CAN03 | Crea el apartado /cantabria con el directorio de diputados y grupos del Parlamento de Cantabria y enlázalo desde la navegación principal. Reutiliza los listados y las fichas de la beta. | T05 | Desde /cantabria se llega en móvil a una ficha con su cargo autonómico y su periodo. |

## Semana 2 · Datos del Parlamento de Cantabria

| Tarea | Qué pedir a Claude | Depende de | Se puede cerrar cuando |
|---|---|---|---|
| CAN04 | Elige la legislatura según los archivos disponibles. Adapta el importador de T10 al listado oficial de diputados del Parlamento de Cantabria y guarda el identificador de origen, la URL y la fecha de consulta. | T10, T11 | Puedes procesar el listado real, confrontar tres resultados con la fuente y repetir el lote sin duplicar registros. |
| CAN05 | Registra las altas, bajas y sustituciones de escaño de la legislatura, con su fecha y su referencia en el Boletín Oficial del Parlamento de Cantabria. | CAN04 | Una sustitución conserva quién ocupaba el escaño en cada fecha y cada cambio enlaza a su publicación oficial. |
| CAN06 | Incorpora las primeras intervenciones del Diario de Sesiones del Parlamento de Cantabria, por importación si el formato lo permite o por alta manual con su referencia. | T09, T12 | Cada cita enlaza a su fuente con página o sección, se ha contrastado con el original y la muestra incluye a todos los grupos. |

## Semana 3 · Votos y posiciones

| Tarea | Qué pedir a Claude | Depende de | Se puede cerrar cuando |
|---|---|---|---|
| CAN07 | Carga dos o tres votaciones del Pleno con expediente, texto votado, fecha y resultado. Si el acta solo da el resultado por grupo, guárdalo así y no lo atribuyas a cada persona. | T13 | La web distingue un voto nominal de un resultado por grupo y solo muestra el voto de una persona cuando consta en el acta. |
| CAN08 | Documenta posiciones por tema con programas de las elecciones autonómicas, intervenciones y votaciones del Parlamento de Cantabria. | T14 | Cada posición enlaza a sus evidencias y distingue un programa autonómico de uno estatal. Sin evidencias, muestra «Sin posición documentada». |
| CAN09 | Compara dos partidos sobre un mismo tema en Cantabria. Señala quién emitió cada evidencia y si procede de un programa, una intervención o una votación. | T15 | Puedes comparar un tema en un mismo periodo autonómico y abrir cada evidencia desde la comparación. |

## Semana 4 · Economía, bienes y apertura

| Tarea | Qué pedir a Claude | Depende de | Se puede cerrar cuando |
|---|---|---|---|
| CAN10 | Carga las asignaciones, dietas o indemnizaciones que publique el Parlamento de Cantabria, con concepto, periodo, naturaleza de la cifra y fuente. | T16, T17, T18 | Se distinguen baremo, cifra declarada y pago documentado, y lo que no consta aparece como «Sin dato publicado». |
| CAN11 | Carga de tres a cinco declaraciones de bienes de diputados autonómicos desde su publicación oficial. Revisa las condiciones de reutilización y omite los datos personales innecesarios. | T19, T20 | Cada declaración muestra su fecha, su alcance y el enlace al documento original, y las ausencias se muestran como falta de información. |
| CAN12 | Recorre el apartado de Cantabria en escritorio y móvil. Publica en la metodología la legislatura, los perfiles y los periodos que cubre. | T22, T24 | Pasan los recorridos del apartado, la metodología indica el alcance regional y su fecha de actualización, y `/roadmap/cantabria` llega al 100 % con las 12 tareas terminadas. |

## Pendiente
- Qué legislatura cubre el piloto (antes de CAN04).
- Si el apartado incluye más adelante al Gobierno de Cantabria. Queda fuera de este plan: iría en otro roadmap.
- Si las tareas CANXX deben depender también unas de otras. Hoy «Depende de» solo recoge tareas de la beta, salvo en CAN05; por ejemplo, CAN03 muestra el cargo autonómico que registra CAN01.

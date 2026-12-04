# Roadmap de la beta del Congreso

**25 tareas en ocho hitos.** Las semanas agrupan entregas: no son fechas ni compromisos de duración. El alcance es una legislatura del Congreso, con un directorio respaldado por fuentes oficiales y una muestra revisada de 10–15 perfiles de varios grupos. Estado y fechas viven en el JSON del roadmap; cada cierre verificado suma cuatro puntos. El stack es el del [README](README.md): Next.js, ASP.NET Core, EF Core y MySQL.

## Por dónde seguir

Prioriza un recorrido completo: **edición privada → citas publicadas con fuente → votos y comparación → economía y bienes → beta verificable**. No saltes a un importador generalista, un rediseño ni al piloto regional solo porque tengan tareas disponibles.

1. Ejecuta `node scripts/roadmap.mjs next beta` para ver qué retomar y qué tareas están listas. Consulta solo la elegida con `node scripts/roadmap.mjs show ID`.
2. Usa `Planifica ID` para una sesión de solo lectura, `Implementa ID` para ejecutar una tarea y `Continúa ID` para retomar la primera comprobación pendiente. Aplica el [procedimiento común](docs/procedimientos/tarea-del-calendario.md).
3. Si no cabe en una sesión, conserva el ID y divide en entregas internas verticales. Cierra solo cuando pase el criterio completo. Si detectas trabajo ajeno, apúntalo aparte; no lo implementes en la misma rama.

T10 puede prepararse cuando su dependencia esté terminada, pero por defecto se termina primero el flujo T07–T09. T23 puede prepararse aparte con un entorno de pruebas; T24 es la puerta editorial y técnica de apertura. Los IDs y estados de tareas ya realizadas no se reinician al precisar sus descripciones.

## Semana 1 · Primera ficha funcionando de extremo a extremo

| Tarea | Entregable | Depende de | Se puede cerrar cuando | Fuera de alcance |
| --- | --- | --- | --- | --- |
| T01 | Prepara web, API y MySQL 8.4 en Compose como alternativa al MySQL local. Documenta variables, comandos y diagnóstico de salud. | — | Arranca web y API desde una copia limpia. GET /health da 200 con MySQL accesible y 503 si la conexión se interrumpe en un entorno de prueba. | Hosting, datos reales y autenticación. |
| T01A | Muestra en /roadmap el estado de las 25 tareas y su progreso global y semanal. Enlaza la vista y documenta el comando de actualización. | T01 (web operativa) | En una copia, comprueba 0 %, el incremento de 4 puntos al cerrar una tarea y 100 % al cerrar las 25. Abrir una tarea no suma progreso. | Panel de edición visual y métricas de horas. |
| T02 | Crea la migración inicial de personas, partidos, fuentes y declaraciones. Añade demo mediante cargar-demo, con una cita publicada y otra en borrador. | T01 (API y MySQL) | Migra una base de pruebas vacía y ejecuta dos veces la carga. Los recuentos se mantienen, las citas se distinguen por estado y todos los datos de la demo se identifican como ficticios. | Importar datos reales o cargar demos desde migraciones. |
| T03 | Expón desde la API la ficha y muéstrala en /politicos con autor, fecha y referencia a la fuente. | T02 (personas, fuentes y declaraciones) | Abre la ficha en navegador: se ve la cita publicada y su referencia, no se ve el borrador y un identificador inexistente devuelve HTTP 404. | Búsqueda, altas desde panel e importación. |

## Semana 2 · Directorio, historial y búsqueda

| Tarea | Entregable | Depende de | Se puede cerrar cuando | Fuera de alcance |
| --- | --- | --- | --- | --- |
| T04 | Añade institución, legislatura, cargos y afiliaciones históricas. Separa partido y grupo, conserva fechas incompletas sin inventarlas y enlaza su fuente. | T02 (personas y partidos) | Una persona puede tener varios cargos; al cambiar de grupo conserva el grupo que le correspondía en un acto anterior. Un periodo sin dato no hereda la afiliación actual. | Deducir la afiliación por el nombre del grupo ni importar aún el Parlamento autonómico. |
| T05 | Crea listados de partidos y políticos y fichas de partido enlazadas al historial correspondiente. Reutiliza el contrato público de fichas. | T03 (ficha pública), T04 (cargos y periodos) | En móvil navega desde ambos directorios hasta una ficha. Comprueba periodos, referencia y un listado vacío sin romper navegación. | Panel, búsqueda avanzada y paginación si la muestra no la necesita. |
| T06 | Etiqueta citas con un vocabulario inicial y crea búsqueda en MySQL por texto, persona, partido, tema y fechas. Guarda los filtros en la URL. | T04 (afiliación histórica) | Combina filtros en una URL compartible; la misma persona no aparece vinculada al partido equivocado tras un cambio, el borrador no sale y el estado vacío permite limpiar filtros. | Buscador externo, IA semántica y etiquetado automático. |

## Semana 3 · Panel privado y flujo editorial

| Tarea | Entregable | Depende de | Se puede cerrar cuando | Fuera de alcance |
| --- | --- | --- | --- | --- |
| T07 | Protege una ruta privada mínima y las operaciones editoriales de la API con una cuenta interna. Documenta cómo provisionarla sin registrar ni exponer credenciales. Cubre sesión y cierre de sesión. | T01 (web y API) | Prueba acceso anónimo al panel y a la API directamente: no leen contenido privado ni escriben; el usuario autorizado entra, y tras cerrar sesión se vuelve a denegar. Si la sesión usa cookies, comprueba que las escrituras rechazan peticiones de otro origen no autorizado. | Formularios T08, roles avanzados, registro público y SSO. Sin dependencias nuevas sin autorización. |
| T08 | Añade altas y ediciones privadas de personas y partidos con validación en servidor, fuente y slug persistente. Reutiliza directorio y protección existentes. | T05 (directorio), T07 (autorización) | Crea y publica una pareja persona-partido con fuente; aparece en el directorio, editar el nombre no rompe su enlace y un duplicado o una fuente inválida se rechazan con un error entendible. | Edición masiva, fusión automática de homónimos y flujo de citas. |
| T09 | Gestiona borrador, publicación, rectificación y retirada de citas. Guarda autor, fecha, fuente, localizador cuando exista y un historial de cambios autorizado. | T06 (buscador), T08 (panel y personas) | Ejecuta el ciclo completo: sin fuente no publica, el borrador no aparece, la publicación se ve, la edición deja rastro y la retirada desaparece de ficha y búsqueda. | Publicación por IA y automatización de importaciones. |

## Semana 4 · Primera importación desde el Congreso

| Tarea | Entregable | Depende de | Se puede cerrar cuando | Fuera de alcance |
| --- | --- | --- | --- | --- |
| T10 | Elige una legislatura por disponibilidad oficial. Documenta fichero, formato y columnas; crea un importador por comando con ID institucional, URL y fecha de consulta. Empieza por una muestra guardada de forma reproducible. | T04 (modelo de cargos e institución) | Con un fichero oficial, compara tres filas con su ficha de origen y prueba una fila inválida sin que se convierta en un alta. La selección de legislatura queda razonada. | Intervenciones, ejecución programada y emparejar solo por nombre. |
| T11 | Separa vista previa, revisión y aplicación del lote. Registra ejecución y errores; diferencia altas, coincidencias y conflictos sin pisar correcciones manuales. | T08 (edición manual), T10 (importador) | Compara recuentos antes y después de la vista previa; no cambia el catálogo. Aplica dos veces el mismo lote; no duplica filas y un conflicto revisable conserva la edición manual. | Sobrescribir en automático, colas y planificador. |
| T12 | Prepara 20–30 citas de varios grupos entre los perfiles piloto. Si el catálogo solo trae metadatos, usa el Diario de Sesiones para citar texto, página y contexto. | T09 (flujo editorial), T11 (diputados revisados) | Cada cita pública se contrasta con su original y tiene autor, fecha, fuente y página, minuto o sección si constan. Anota cobertura por grupo y la misma regla de selección. | OCR masivo, extraer citas de resúmenes ni publicar el lote sin revisión. |

## Semana 5 · Votos y posiciones por temas

| Tarea | Entregable | Depende de | Se puede cerrar cuando | Fuera de alcance |
| --- | --- | --- | --- | --- |
| T13 | Muestra 2–3 votaciones nominales oficiales: expediente, propuesta concreta, fecha, resultado individual y fuente. Vincula únicamente personas resueltas mediante identidad oficial. | T03 (ficha), T11 (diputados revisados) | Contrasta votos de una muestra contra el acta. A favor, en contra y abstención son distintos; ausencia solo si consta. Si el dato no consta, no se deduce del grupo ni se marca ausente. | Gráficos históricos, imputar votos por disciplina de grupo o cargar toda la legislatura. |
| T14 | Redacta posiciones por tema como síntesis editoriales revisables: sujeto, periodo y evidencias fechadas. Identifica si respaldan una propuesta, una cita o un voto. | T09 (revisión editorial), T13 (votos nominales) | Abre desde el resumen sus evidencias originales y verifica qué sujeto y periodo describen. Sin evidencia válida, muestra «Sin posición documentada». | Puntuaciones ideológicas, atribuir al partido una cita personal y generar posiciones automáticamente. |
| T15 | Compara dos partidos sobre el mismo tema y periodo. Muestra autor y tipo de evidencia y deja visible si la cobertura es desigual. | T14 (posiciones con fuentes) | En un caso con dos partidos y en otro con un lado sin dato, la comparación conserva tema y periodo y los enlaces llevan a las fuentes; no equipara ausencia de evidencia a oposición. | Rankings, recomendación de voto y comparación de más de dos partidos. |

## Semana 6 · Retribuciones, dietas e indemnizaciones

| Tarea | Entregable | Depende de | Se puede cerrar cuando | Fuera de alcance |
| --- | --- | --- | --- | --- |
| T16 | Modela conceptos económicos: decimal, moneda, unidad o periodicidad, vigencia, fuente y alcance institucional o individual. Separa baremo, cifra declarada y pago acreditado. | T04 (cargos y vigencia) | Guarda un baremo de cargo y un pago individual con igual importe y comprueba que siguen siendo distinguibles. Sin cuantía documentada, no se guarda cero por defecto. | Estimaciones salariales, sumar conceptos heterogéneos y generar importes netos. |
| T17 | Edita y publica importes del modelo económico sin perder periodo, alcance ni fuente. Explica las categorías en la ficha. | T09 (revisión y retirada), T16 (modelo económico) | Una ficha identifica un baremo y no lo presenta como cobrado; otra sin importe muestra «Sin dato publicado». Prueba que un borrador no se filtra en la API pública. | Totales anuales inferidos, liquidaciones y calculadora salarial. |
| T18 | Registra una muestra revisada de asignaciones, dietas o indemnizaciones del piloto. Contrasta cada concepto con periodo, unidad y documento oficial. | T12 (perfiles piloto), T17 (sección económica) | Verifica desde las fichas ejemplos de dos tipos o periodos disponibles y registra qué no está publicado. Un baremo mensual no se mezcla con un pago puntual. | Estimar pagos o completar fichas mediante fuentes no verificadas. |

## Semana 7 · Bienes declarados y correcciones

| Tarea | Entregable | Depende de | Se puede cerrar cuando | Fuera de alcance |
| --- | --- | --- | --- | --- |
| T19 | Modela el documento patrimonial versionado por fecha y persona. Guarda la categoría y el alcance de lo declarado sin añadir números que no consten. | T02 (personas y fuentes) | Dos declaraciones de una persona mantienen fecha, enlace y valor informado o desconocido distintos. El esquema público no necesita direcciones ni identificadores personales. | Consultar catastros, inferir patrimonio actual o redistribuir PDFs sin comprobar permisos. |
| T20 | Carga manualmente 3–5 declaraciones oficiales del Congreso. Anota la comprobación de reutilización y registra solo datos pertinentes con su fecha y referencia. | T12 (perfiles piloto), T19 (modelo de bienes) | Revisa documento por documento; cada ficha muestra fecha, alcance y fuente. Verifica que las respuestas públicas no incluyan direcciones, identificadores innecesarios ni ceros inventados. | OCR, carga masiva, descarga alternativa de datos no públicos y estimación patrimonial. |
| T21 | Añade una vía visible de rectificación y gestión privada. Traza recepción, resolución editorial y actualización o retirada del dato público afectado. | T09 (historial y retirada) | Simula una solicitud sin usar datos reales de contacto. Revisa el rastro privado y comprueba que el dato corregido o retirado se actualiza en detalle, listas y búsqueda cuando corresponda. | CRM de reclamaciones, exponer datos del solicitante y resolución automática. |

## Semana 8 · Pruebas y beta

| Tarea | Entregable | Depende de | Se puede cerrar cuando | Fuera de alcance |
| --- | --- | --- | --- | --- |
| T22 | Prueba recorridos de la beta con escritorio, móvil y teclado. Reutiliza Playwright y axe de D-21; cubre navegación, publicación, retirada, estados vacíos, permisos y vistas temáticas, económicas y patrimoniales. | T01A (roadmap), T15 (comparación), T18 (muestra económica), T20 (bienes piloto), T21 (rectificaciones) | Registra pruebas funcionales y de UX con resultados reproducibles, incluida la denegación en ruta privada y API, y el 0 %, incremento y 100 % del roadmap en copia de pruebas. | Rediseñar, rehacer las pruebas existentes o sustituir comprobaciones funcionales por axe. |
| T23 | Documenta un despliegue de preproducción repetible: variables sin secretos, compilación, migraciones y copia restaurada en otra instancia de prueba. | T02 (migraciones y datos) | Realiza una restauración real en una instancia distinta y verifica salud y una lectura de muestra. Deja pasos de recuperación y registra el resultado sin secretos. | Comprar infraestructura, tocar producción o desplegar públicamente sin autorización. |
| T24 | Publica la metodología en preproducción: cobertura, fechas, selección, revisión, limitaciones y correcciones. Deja un informe de apertura con enlaces y comprobaciones. | T22 (recorridos completos), T23 (preproducción y restauración) | Desde preproducción se navega de la portada a una ficha, una fuente y la metodología; se registra la auditoría editorial de citas, importes y bienes y se documenta lo no cubierto. | Publicación en producción sin autorización y ampliar el piloto para cubrir huecos. |

## Fuentes de partida y decisiones aplazadas

- [Datos abiertos del Congreso](https://www.congreso.es/es/datos-abiertos), [intervenciones](https://www.congreso.es/es/opendata/intervenciones) y [transparencia de los diputados](https://www.congreso.es/es/transparencia/diputados). Un registro de intervención no equivale por sí solo a una transcripción.
- Criterios transversales: [fuentes y evidencias](docs/fuentes-y-evidencias.md), [reglas de trabajo](AGENTS.md) y [piloto regional](Calendario_Cantabria.md).
- Planificador, OCR, IA editorial y carga masiva quedan fuera del piloto inicial. Reevalúalos solo con datos sobre volumen, errores y esfuerzo de revisión.

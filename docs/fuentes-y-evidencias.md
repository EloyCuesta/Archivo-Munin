# Fuentes y evidencias

Qué se publica en Archivo Munin, de dónde sale y cómo se presenta. Vale para la API, la web, el panel y cualquier carga de datos. Los términos están definidos en `docs/glosario.md`.

## Principios
1. **Cada dato publicado tiene una fuente que el lector puede abrir.** Sin fuente no se publica: la base lo impide para las declaraciones, los partidos y las personas (`ck_statements_published_has_source`, `ck_parties_published_has_source` y `ck_people_published_has_source`).
2. **Fuentes oficiales primero.** El directorio y la beta se basan en fuentes oficiales: el [catálogo de datos abiertos del Congreso](https://www.congreso.es/es/datos-abiertos), el Diario de Sesiones, las actas de votación, el [apartado de transparencia de los diputados](https://www.congreso.es/es/transparencia/diputados) y los programas oficiales de los partidos.
3. **Mismo criterio para todos.** Los criterios de selección, revisión y presentación son los mismos para todos los partidos y grupos. Se hace público qué periodos y qué perfiles cubre la web.
4. **La ausencia de un dato es información.** Si un dato falta, se dice; no se rellena, no se estima y no se pone a cero.
5. **Se describe, no se opina.** Los textos propios son neutros y verificables; las valoraciones las hace el lector.

## Qué se guarda de cada dato
| Campo | Qué es | Ejemplo |
| --- | --- | --- |
| URL | El documento original, no una página que lo cite | Diario de Sesiones en congreso.es |
| Fecha del hecho | Cuándo se dijo, se votó o se declaró | `StatedOn` de una declaración |
| Fecha de consulta | Cuándo se abrió la fuente para comprobarlo. Es de la fuente: cambiarla significa que se ha vuelto a comprobar todo lo que la cita. Lo importado del Congreso es la excepción hasta que se comprueba («Cargos y pertenencias») | `AccessedOn` de una fuente |
| Fecha de actualización | La última actualización de los datos según quien los publica, cuando la da. No es la fecha del documento ni la de consulta. Hoy solo la tiene lo importado del Congreso, cuyo aviso legal pide mencionarla (D-28). En una cita del Diario de Sesiones hace ese papel la fecha del número, que va en el título de la fuente | `LastUpdatedOn` de una fuente |
| Referencia | Página, minuto o sección dentro de la fuente, cuando existe | «Página 12», «Minuto 01:23:45» |

La fuente es un registro propio (`sources`) que varias evidencias pueden compartir. La referencia va en cada evidencia, porque dos citas del mismo diario están en páginas distintas.

## Nombres de personas y partidos
El nombre de una persona, y el nombre y las siglas de un partido, también son datos publicados: llevan su fuente, y su referencia cuando existe, y sin fuente no se publican (D-24). Valen estas fuentes:

| Dato | Fuente |
| --- | --- |
| Nombre de una persona | La ficha oficial de su cargo en la institución (por ejemplo, la del diputado en congreso.es) o el BOE |
| Nombre y siglas de un partido | El Registro de Partidos Políticos del Ministerio del Interior o el BOE |
| Nombre de una institución y fechas de una legislatura | La web oficial de la cámara o su boletín. Las fechas se guardan con el rótulo que usa la fuente, sin interpretarlas, y el fin queda vacío si no lo da. El ámbito y el territorio son una clasificación del archivo. Desde CAN01 (D-31, `docs/instituciones.md`); el Congreso sigue sin fuente propia |
| Nombre y periodo de un grupo, y partido de su lista | El escrito de constitución publicado en el boletín de la cámara y el sumario de ese número. El partido es el de la lista que nombra la fuente, no una afiliación, y un partido nuevo queda en borrador hasta tener la fuente de su nombre. Desde CAN02 (D-32); los grupos del Congreso siguen sin fuente propia |

El nombre se escribe como figura en la fuente. La ficha pública lo muestra bajo el título: «Fuente del nombre» (o «del nombre y las siglas»), con la fuente enlazada, la referencia, la fecha de consulta y, si la fuente la tiene, la de actualización.

## Cargos y pertenencias
Los cargos y las pertenencias a un partido o grupo también guardan su fuente, obligatoria, y su referencia. Su fecha del hecho es su periodo (inicio y fin). Una fecha que no consta en la fuente queda vacía, no se deduce. La pertenencia a un partido es la que consta en la fuente oficial del cargo, no la afiliación privada de la persona.

Los diputados importados del Congreso citan su ficha en congreso.es como fuente de su nombre, su cargo y su grupo (D-26). La fuente lleva un título como el de la página y, como fecha de consulta, el día en que se descargó el lote: los datos salen de los ficheros abiertos, y la ficha no se abre al importar. Por eso la API no publica a una persona con un cargo importado hasta que alguien abre su ficha, la compara con lo importado y lo registra; esa fecha pasa a ser la de consulta de la fuente ([la importación](importacion.md#comprobar-la-ficha), D-27). La fuente guarda también, como fecha de actualización, la última actualización de los ficheros abiertos de los que sale, que el aviso legal del Congreso pide mencionar. La web la pone tras la fecha de consulta como fecha de los datos, no de la ficha: «consultada el 8 dic 2026 · datos actualizados el 8 dic 2026» (D-28). La formación electoral por la que obtuvieron el escaño se guarda tal cual en el cargo, no como pertenencia a un partido, así que hoy no consta el partido de ningún diputado importado. Cómo se importa: `docs/importacion.md`.

Los del Parlamento de Cantabria citan su ficha del directorio de la legislatura como fuente de su nombre y su cargo, con el título de su página y el día de la consulta (D-34). La web del Parlamento no da fecha de actualización, así que no se muestra ninguna. El cargo lleva una referencia que dice dónde lo da la ficha. Quien no tiene alta en el Pleno en su ficha sale sin periodo, con la referencia a lo que sí da la ficha: no se deduce si dejó el escaño ni cuándo.

## Tipos de evidencia
Son distintos y no se mezclan, ni en los datos ni en la pantalla:

| Evidencia | Quién la emite | Fuente típica | Llega en |
| --- | --- | --- | --- |
| Declaración (cita personal) | Una persona | Diario de Sesiones, intervención | T02, T03, T09, T12 |
| Voto | Una persona en una votación | Acta de votación nominal | T13 |
| Programa | Un partido | Programa electoral oficial | T14, T15 |
| Posición por tema | Resumen editorial, siempre enlazado a las evidencias anteriores | Las evidencias que lo respaldan | T14 |
| Concepto económico | Cargo o persona | Baremo oficial, declaración, pago documentado | T16 a T18 |
| Declaración de bienes | Una persona | Documento institucional fechado | T19, T20 |

Una posición por tema nunca es una evidencia por sí misma: es un resumen que enlaza una o varias evidencias con su fecha. Si no hay evidencias, se muestra «Sin posición documentada».

## Citas
- Literales: el texto tal como figura en la fuente, con sus acotaciones («(Aplausos)», «(Rumores)»). Si se recorta, el corte se marca con […] y no cambia el sentido.
- En castellano, también si se habló en otra lengua: de una intervención en catalán, euskera o gallego, se cita la traducción que publica el Diario de Sesiones, y la referencia lo dice («Traducción del Diario de Sesiones; original en gallego»). Antes de publicarla, se compara con el original de la misma página: si cambia el sentido, no se publica. Una traducción propia no es una cita (D-28).
- Breves y con contexto: lo justo para entender qué se dijo y en qué debate.
- Contrastadas con el texto original antes de publicar. Si la fuente solo da metadatos de una intervención, se abre el Diario de Sesiones para sacar la cita.
- Atribuidas a la persona que habla, con el grupo y el partido que le correspondían en esa fecha, no los actuales. El grupo y el partido llevan al lado el periodo y la fuente de la pertenencia que los acredita, distinta de la fuente de la cita. Si no consta ninguna pertenencia, se muestra «Sin dato publicado»; si constan varias a la vez que se contradicen, «Pendiente de revisar». La regla de qué pertenencia acredita una fecha está en D-18 (`docs/decisiones.md`).
- Pueden llevar temas (vivienda, sanidad…), que no son un dato de la fuente ni una posición (T14): no llevan fuente propia y la web los presenta como «Temas del archivo». El equipo editorial aplica el criterio de temas de este documento. En la búsqueda, el filtro por partido usa el partido de la fecha de la cita, no el actual, y una cita cuyo partido de ese día no consta no sale con ningún partido (D-20).

## Perfiles y citas del piloto
La beta empieza con 13 perfiles de la XV legislatura del Congreso y 26 citas suyas, elegidos con la misma regla para todos los grupos (T12, D-28):
- **Perfiles.** El portavoz titular de cada uno de los nueve grupos parlamentarios y, en los cuatro con más diputados al disolverse la Cámara, el primero de sus portavoces adjuntos en la lista de la Junta, que los ordena por apellido: Popular (137 de 350), Socialista (121), VOX (32) y Plurinacional SUMAR (26). Salen de la [Junta de Portavoces](https://www.congreso.es/es/junta-de-portavoces), consultada el 8 dic 2026, con quien ocupaba el puesto hasta la disolución del 6 oct 2026. En el Grupo Mixto, cuya portavocía rota, quien era titular ese día.
- **Sesiones.** De cada perfil, los dos últimos días de Pleno antes de la disolución en que intervino, según los diarios de esas sesiones.
- **Fragmento.** De cada día, su primera intervención, con lo que sigue tras una breve interrupción de la Presidencia. De ella, el primer párrafo que no es solo un saludo ni una frase cortada. Si pasa de 500 caracteres, se corta al final de la última frase completa dentro de ellos y se marca con […]; si la primera frase ya pasa de 500, va entera.
- **Fuente y referencia.** El texto íntegro del Diario de Sesiones en congreso.es, con su título, su fecha y la de consulta. La referencia da la página, lo que se debatía según el epígrafe del diario (a quién se dirige la pregunta, quién comparece y sobre qué, o la fase y la iniciativa) y el número de expediente: «Página 11 · Pregunta oral en Pleno al ministro de la Presidencia, Justicia y Relaciones con las Cortes, expediente 180/001177».
- **Sin temas.** Las citas del lote de T12 se conservan sin temas. El partido sale «Sin dato publicado», como el de cualquier diputado importado («Cargos y pertenencias»).

Cobertura: cuatro citas de cada uno de los cuatro grupos mayores (dos por perfil) y dos de cada uno de los otros cinco. Las citas, su comprobación y lo que queda por contrastar están en [datos/congreso/xv/citas-piloto](../datos/congreso/xv/citas-piloto/LEEME.md). Entran como borradores: cada una se contrasta con el diario antes de publicarla en el panel. La web enlazará este criterio desde el directorio con la metodología (T24).

### Parlamento de Cantabria

La [muestra de CAN06](../datos/cantabria/parlamento/xi/citas-piloto/LEEME.md) recoge una intervención por cada uno de los cuatro grupos de la XI legislatura en un mismo debate de vivienda. Se toma un fragmento del primer turno de cada grupo y se indica el contexto en la referencia. La Presidencia identifica el grupo al conceder la palabra. Esa atribución vale para el turno y no acredita una afiliación, un periodo de pertenencia ni un voto. Las cuatro citas quedan en borrador hasta que una persona revise el original.

## Estados de un dato
Valen para las declaraciones y, desde T08, para las personas y los partidos, salvo «Retirado», que por ahora solo tienen las citas (D-25). Lo que depende de algo sin publicar tampoco se ve: las citas de una persona en borrador, o su pertenencia a un partido en borrador. El partido en borrador de la lista de un grupo tampoco se nombra, pero la cámara dice que consta uno con «Pendiente de revisar» (D-33).

| Estado | Se ve en la web | Cuándo |
| --- | --- | --- |
| Borrador | No | Mientras se prepara o se revisa en el panel |
| Publicado | Sí | Revisado y con fuente. Lo que se cambia después es una corrección: se ve al guardarla y necesita un motivo |
| Retirado | No | Deja de mostrarse en la ficha, las listas y el buscador, con un motivo, y no tiene vuelta atrás. Se queda en el panel con su historial |

Cada cambio del panel queda en su historial (D-25): la cuenta que lo hizo, cuándo, qué campos cambiaron y cómo eran antes y, al corregir algo publicado o retirar una cita, el motivo. El historial solo se ve en el panel. En la web, una cita corregida después de publicarse lleva la fecha de su última corrección («Corregida en el archivo»), con el mismo criterio para todas: cuenta cualquier cambio guardado mientras está publicada (el texto, la fecha, la fuente o la referencia), también el que solo renueva la fecha de consulta de la fuente o el que se hizo con su persona en borrador. Si una cita se atribuyó a quien no la dijo, se crea otra con quien la dijo y se retira la primera, con el número de la nueva en el motivo (el panel lo muestra en su título: «Cita n.º 9»); la nueva no lleva marca de corrección. Cualquiera puede pedir la rectificación de un dato publicado con el enlace «Solicitar rectificación» que lleva al lado (T21, D-43). La solicitud no se publica, ni su texto ni su contacto, que se borra al resolverla. Si el equipo le da la razón, corrige o retira el dato con el mismo criterio y el mismo motivo que cualquier otra corrección, y la web lo muestra igual: una rectificación aceptada no lleva una marca distinta.

Hay una excepción: la comprobación de la ficha de un cargo importado (`importar-diputados comprobar`) renueva la fecha de consulta de su fuente sin pasar por el historial, también si la persona está publicada, y entonces se ve en la web en cuanto se registra. Queda en el registro de importaciones, sin cuenta ni motivo (D-27).

## Textos fijos para lo que falta
| Texto | Cuándo se usa |
| --- | --- |
| «Sin dato publicado» | La fuente oficial no publica ese dato (por ejemplo, un importe que no consta), o aún no está documentado en la web (por ejemplo, el grupo en la fecha de una cita cuando no consta ninguna pertenencia que la cubra) |
| «Pendiente de revisar» | Hay un dato, pero aún no se ha contrastado con su fuente, o hay varios que se contradicen (por ejemplo, dos grupos a la vez) |
| «Sin posición documentada» | No hay evidencias que respalden una posición sobre ese tema |
| «Desde el …, sin fecha de fin publicada» | Un periodo (un cargo, una pertenencia) cuya fuente da el inicio pero no el fin. No significa que siga |
| «Hasta el …, sin fecha de inicio publicada» | Un periodo cuya fuente da el fin pero no el inicio. Si no da ninguno, el periodo es «Sin dato publicado» |

Se usan siempre con estas mismas palabras.

## Referencias del círculo

La portada utiliza fechas, referencias y enlaces institucionales del inicio de la XI legislatura y de la constitución de grupos del Parlamento de Cantabria, el catálogo y recuento del INE y puntos votados por el Congreso. Las fuentes y sus fechas de consulta proceden de los lotes. La referencia a una votación documenta el punto y da acceso al acta. La muestra local no autoriza a presentar votos individuales o afiliaciones. Solo se enlazan fichas personales publicadas por la API. Una entrada de cobertura sin documento debe explicar el hueco y quedar fuera del filtro por año del hecho.

## Financiación y relaciones de interés público

Criterio para ampliar el portal. La [cobertura actual](../README.md) sigue siendo parcial. Solo se considera información pública de procedencia legítima, necesaria para entender una actividad o responsabilidad pública. Que un documento sea accesible no justifica reproducir datos privados ni perfilar relaciones familiares o personales. Minimiza también extractos, vínculos y metadatos que permitan deducir una identidad reservada.

| Si el documento recoge… | Se puede mostrar | Límite |
| --- | --- | --- |
| Ingresos de un partido | Origen expresamente identificado, partido receptor, ámbito de las cuentas, concepto, fecha o periodo, naturaleza, cuantía y moneda si constan | Un total sin desglose permanece agregado. Explica si la fuente no identifica al financiador. No atribuyas el dinero a miembros, grupos o sedes. |
| Dinero de una organización a un representante | Receptor directo identificado, origen, motivo, fecha, periodo, importe si consta y documento que lo acredita | Distingue declaración, concesión y pago efectivo. El nombre «donación» exige que la fuente lo respalde. |
| Cargo, encuentro o actividad compartida | Entidades y participantes pertinentes, función pública, objeto, fecha y referencia del acto o periodo | Una agenda puede documentar una convocatoria. Para afirmar asistencia hace falta constancia. Sin prueba de pago no hay operación económica. |
| Objetivo o compromiso | Responsable, finalidad, fecha, hitos y fuentes separadas para propuesta, decisión, voto, ejecución y resultado | Cumplimiento, causalidad, influencia o irregularidad no se deducen de coincidencias, vínculos ni secuencia temporal. |

En todos los casos conserva URL, fecha de consulta y localizador. Si falta respaldo para la afirmación, mantenla fuera de publicación. Si hay un agregado acreditado pero el origen no es público, muestra «Sin dato publicado» y explica el límite. Un conflicto queda «Pendiente de revisar». Sin desglose nominal, un resultado de cámara no acredita votos individuales. Ningún hueco equivale a cero ni prueba que el hecho no ocurriera.

## Datos económicos
- Cada importe muestra concepto, periodo y naturaleza de la cifra: **baremo** (lo que corresponde al cargo), **cifra declarada** (lo que declara la persona) o **pago documentado** (lo que consta pagado).
- Importes de distinto periodo (mensual, anual) o tipo no se suman ni se comparan como si fueran iguales.
- Si falta un importe, se conserva la ausencia: «Sin dato publicado», nunca 0.
- Un baremo se presenta como «lo que corresponde al cargo según la norma» y nunca como cobrado. Se muestra en la ficha de retribuciones de su institución (`/instituciones/{slug}/retribuciones`). Las cifras declaradas y los pagos documentados se muestran en la ficha de la persona, por el cargo al que se refieren, y la ficha enlaza a los baremos de sus instituciones (T17, D-39).
- Las dos fichas explican las tres categorías con el texto del [glosario](glosario.md). Solo se ve lo publicado; lo de una persona en borrador, no.
- Un tope de gasto, como el límite anual de una tarjeta de taxi, no es un baremo: no se registra como importe del cargo. Lo que recibe un grupo parlamentario tampoco se atribuye a sus miembros.
- La muestra del piloto (T18, D-40) contiene solo baremos del Congreso, porque el Congreso no publica pagos por persona. Su regla, su comprobación y lo que no está publicado figuran en [datos/congreso/xv/retribuciones-piloto](../datos/congreso/xv/retribuciones-piloto/LEEME.md).

### Declaraciones de bienes del Congreso
Revisado el 17 dic 2026, antes de cargar las primeras (T20, D-42):
- **Aviso legal** ([congreso.es/es/cem/aviso-legal](https://www.congreso.es/es/cem/aviso-legal), sin fecha). La información del sitio «es susceptible de reutilización» si no se altera su contenido, no se desnaturaliza su sentido, se cita la fuente y se menciona la fecha de la última actualización. No excluye los datos personales.
- **Por qué se publican.** El Acuerdo de las Mesas del Congreso y del Senado de 21 de diciembre de 2009 ([acucys21122009](https://www.congreso.es/es/cem/acucys21122009)), con la modificación de 19 de julio de 2011 ([290711resol19072011](https://www.congreso.es/es/cem/290711resol19072011)), ordena publicar las declaraciones de bienes y rentas en la sede electrónica, «en un formato que no sea susceptible de manipulación por terceros», y en el BOCG cuando la Mesa las califica. El propio formulario dice que la web y el Boletín las reproducen «sin corrección alguna».
- **Cuánto tiempo.** Según [Ética parlamentaria](https://www.congreso.es/es/cem/etica-parlamentaria), siguen en la web hasta el día de las elecciones generales; el BOCG conserva solo las definitivas. Los enlaces pueden romperse tras unas elecciones (pendiente en D-42).
- **Cómo se reutilizan.** Cada partida enlaza al PDF oficial, con la página y la fila, y no se copia el PDF al repositorio. Ninguna página da fecha de actualización: se muestran la fecha del registro y la de consulta. Se recogen solo los datos pertinentes para el cargo y se omite lo demás (ver «Datos personales»); omitir no cambia el sentido de lo que se muestra, y la web avisa de que el documento completo está en la fuente.
- **Muestra.** Cuatro declaraciones, en [datos/congreso/xv/bienes-piloto](../datos/congreso/xv/bienes-piloto/LEEME.md), con lo recogido y lo omitido de cada una.

## Datos personales
- Solo lo pertinente para el cargo público. Nada de direcciones exactas, documentos de identidad ni datos de terceros, tampoco en los motivos del historial del panel, que no se editan.
- Las declaraciones de bienes muestran fecha y alcance de lo declarado, y los valores solo cuando la fuente los indica. El esquema no guarda direcciones, situación, referencias catastrales, matrículas, números de cuenta ni identificadores personales (D-41). Tampoco se cargan las rentas, el estado civil, el régimen matrimonial, las entidades, los acreedores ni la marca de un vehículo, aunque el documento los traiga (D-42).
- Antes de cargar documentos institucionales se revisan sus condiciones de reutilización. Lo que no se pueda redistribuir no entra en Git.
- La biografía de los ficheros de diputados del Congreso no se importa ni entra en la muestra del repositorio (D-26).

## Datos de demostración
- Son ficticios y se nota: `IsDemo`, la palabra «demo» o «ficticio» en el propio texto y URL bajo `example.org`.
- Nunca imitan a una persona, un partido o un documento reales.
- Solo los carga `cargar-demo` (`api/AGENTS.md`). El panel puede corregir o retirar las citas de la demo, pero no crea otras ni les cambia la persona, y la siguiente carga las deja como estaban, también las retiradas, y borra su historial (D-25). Lo mismo con los conceptos económicos de la demo; el panel no puede publicar uno con fuente de demostración, así que el baremo en borrador de la demo se queda en borrador (D-39).

## Pendiente de decidir
Cuestiones que el calendario no fija y que decide la persona responsable antes de la tarea indicada:
- Si se admiten medios de comunicación como fuente secundaria, y cómo se distinguirían de las oficiales. El piloto solo cita el Diario de Sesiones (D-28). Antes de admitir una cita que no salga de una fuente oficial.
- Qué se hace con una cita que atribuye un delito o una situación penal a terceros identificables, aunque no los nombre («Datos personales»). En el piloto, la de Ester Muñoz de la Iglesia del 23 sep 2026 (`datos/congreso/xv/citas-piloto/LEEME.md`). Antes de publicarla.

## Posiciones y selección de temas

El equipo editorial elige un tema por afirmación y debe poder señalar el pasaje que lo justifica. Vivienda abarca compra, alquiler y acceso residencial. Sanidad cubre asistencia y servicios de salud. Impuestos requiere una medida tributaria concreta. Una mención incidental no basta. Antes de ampliar el catálogo, la persona responsable publica el alcance del nuevo tema. La etiqueta de la síntesis no cambia la clasificación original de una cita.

Una propuesta de programa se atribuye al partido editor y se fecha por la elección identificada como tal. Cada síntesis tiene un titular, un intervalo cerrado y una evidencia. Para documentar más de un hecho se añade otra síntesis. Una cita o un voto solo acreditan a la persona que los emitió. El partido de una persona exige una pertenencia documentada que cubra el día. Sin ella se mantiene «Sin dato publicado». Ni el grupo ni la lista electoral acreditan por sí mismos esa pertenencia.

Si se corrige o retira la cita, la síntesis anterior deja de aparecer. Para cambiar el soporte se retira la posición y se crea otra. Las correcciones del texto vuelven a borrador. Sin una síntesis publicada con respaldo válido se ofrece «Sin posición documentada».

### Muestra de vivienda

Los [dos borradores de julio de 2023](../datos/congreso/xv/posiciones.json) describen avales de acceso a la vivienda en los programas para las generales del 23 de julio. El periodo delimita la comparación electoral y no acredita vigencia posterior. La página impresa del programa del PSOE y la medida numerada del PP permiten verificar el contexto. La fecha de la elección no es la de publicación del PDF.

Desde el panel, consulta el nombre y las siglas de cada partido en el [BOE de 27 de junio de 2023](https://www.boe.es/buscar/doc.php?id=BOE-A-2023-15066), candidaturas al Senado por La Gomera, números 1 y 2. Usa la ficha publicada que corresponda. En Posiciones elige el partido y copia los campos de su borrador. Revisa la autoría, la propuesta y el intervalo en el original antes de publicar. El fichero nunca se publica automáticamente.

# Diseño

Cómo se ve y cómo habla Archivo Munin. Los valores viven en `web/app/tokens.css`; aquí se explica qué significa cada uno y cuándo se usa.

## El círculo de Munin

La [portada en React](../web/app/page.tsx) se recorre por niveles. La vista inicial separa **Dinero y vínculos**, personas, partidos y tres entradas institucionales y territoriales. Toca Parlamento, elige XI legislatura y abre la ficha oficial. Vuelve al mismo nivel, cambia a lista y revisa otra fuente. Prueba también Congreso y Municipios. En Dinero y vínculos debe quedar claro por qué faltan importes. La proximidad en el anillo solo indica opciones de navegación.

El centro lleva al inicio o abre la lista desde la portada. Las flechas recorren opciones, Intro abre una y Escape vuelve desde el contenido o cierra un diálogo. Los filtros y la selección se conservan en la dirección. Hay hasta seis entradas por página. En móvil el detalle ocupa el lugar del anillo con un botón de vuelta. La cabecera mantiene las rutas habituales. El pie permite comprobar el servicio.

Los tokens de la portada se limitan a la página y su cabecera. La tipografía de lectura usa el sistema, los titulares combinan serifas y cursiva y las marcas de nivel usan monoespaciada. La tinta y el pergamino cambian con el tema y el naranja identifica la selección. Los símbolos van acompañados de texto. Comprueba el tamaño táctil, los nombres largos y el contraste de la prueba en ambos temas.

### Casos ficticios para comparar diseños

[Explorar la segunda maqueta](circulo.html) · [Comparar con la primera](prototipo.html). Ambas son autónomas y usan los mismos cuatro casos ficticios. La segunda necesita JavaScript local para cambiar de vista. Ninguna altera la aplicación ni la base de datos.

El lector puede empezar por alguien que conoce sin saber qué documento buscar. Al elegir un nombre, ese sujeto ocupa el centro y el borde pasa a mostrar los documentos que lo mencionan en una función identificada. Se puede cambiar de sujeto desde el extracto. La lista ofrece otra entrada a las mismas pruebas.

El cuervo de Odín da al archivo una imagen de memoria y observación. Su ojo abre el índice. El anillo de signos angulares originales cambia con la profundidad de lectura. Son marcas de orientación sin interpretación histórica ni valor probatorio. La costa cántabra sitúa el punto de partida. La composición combina titulares de serifas y cursiva, etiquetas horizontales de lectura rápida y referencias monoespaciadas. El movimiento se puede reducir sin perder información.

**Qué debe poder comprobarse**

- Al entrar por Partido Demo se distinguen el pago y las cuotas anuales. El segundo documento no permite identificar aportantes.
- Al entrar por Representante Demo, la forma redonda identifica dinero acreditado y el rombo una reunión. El texto sigue indicando la diferencia sin color. Al abrir el acta se lee quién asistió y qué queda sin acreditar.
- La órbita inicial es un selector. Las posiciones no representan cercanía política ni conexiones personales. En una consulta más amplia habría que acotar la selección o paginar antes de amontonar nombres en el círculo.
- Prueba una búsqueda, entra y vuelve, cambia a lista y abre la misma fuente. Compara con la [primera composición](prototipo.html) por errores de atribución y facilidad para recuperar el contexto. Comprueba el recorrido en móvil, con teclado y con movimiento reducido.

Parte de la pregunta de cada pantalla. No traslades la rueda a formularios, tablas o comparaciones sin probar qué mejora aporta. Para evaluar identidad, legibilidad y utilidad sigue [el procedimiento visual](procedimientos/evaluar-consulta.md).

## Primera propuesta para la portada y la ficha

Abre [la maqueta local](prototipo.html) en un navegador. Los casos y documentos son ficticios. La propuesta no cambia la aplicación ni añade registros.

Antes del círculo la navegación se repartía entre siete enlaces de cabecera y cinco apartados. A 360 px se repetía la marca y la cámara autonómica quedaba al final del listado. El diagnóstico de desarrollo exponía el servicio técnico. [Buscar](../web/app/buscar/page.tsx) solo busca declaraciones. [Políticos](../web/app/politicos/page.tsx) filtra por cámara y fecha. Ninguna de esas rutas busca financiadores.

La propuesta sitúa Cantabria y el alcance de la muestra antes de los resultados. El lector elige ámbito, sujeto, año o tipo de registro. La búsqueda distingue a los participantes de una simple mención en el texto. La ficha distingue quién entrega dinero y quién lo recibe, muestra concepto, periodo y fuente y reserva otra composición para encuentros. La fuente se despliega junto al hecho sin perder los filtros. Los gobiernos tienen una entrada separada de las cámaras. El diagnóstico técnico queda para desarrollo. El cuervo orienta desde la cabecera y nunca califica a una persona.

**Prueba de aceptación de la propuesta**

1. En móvil, localiza la financiación del partido ficticio y abre su justificante. Vuelve al total sin desglose. Debe quedar claro qué origen se desconoce.
2. Encuentra el pago individual y después la reunión. Comprueba que se puede explicar quién recibe el pago, por qué y qué acredita el acta sin atribuir otro pago ni influencia.
3. Cambia a un ámbito sin registros, identifica la carencia y vuelve a la muestra con teclado. La ausencia no puede leerse como cero. Repite en oscuro y con zoom.

Antes de integrar un buscador general, define un contrato público para cada categoría y contrasta el primer caso con un documento real autorizado.

## Principios
1. **El dato y su fuente, juntos.** Cada dato publicado se ve con su fecha y un enlace a su fuente al lado, no en una nota aparte.
2. **Ilustrado y legible.** La portada tiene humor y personalidad; las fichas priorizan lectura, contraste y evidencia. La ilustración nunca es necesaria para entender un dato.
3. **Lo que falta, se ve.** «Sin dato publicado» o «Pendiente de revisar» tienen su propio estilo discreto; nunca un hueco vacío ni un cero (`docs/fuentes-y-evidencias.md`).
4. **Igual para todos.** Ningún partido ni persona tiene un color, un orden o un tamaño que lo destaque.
5. **Claro y oscuro, móvil y escritorio.** Todo funciona en los cuatro casos desde el primer día.

## Dirección visual: tebeo contemporáneo

La portada invita a curiosear; la ficha explica sin obligar a entender el dibujo. Usa tinta gruesa de forma puntual, figuras redondeadas, fondo crema, tinta azul oscuro y naranja como acento en la versión clara. Define valores solo en `web/app/tokens.css`, con su equivalente oscuro y contraste comprobado. Reserva la textura de impresión para ilustraciones, nunca detrás del texto. No imites personajes, marcas ni portadas existentes.

El cuervo con bufanda y el quiosco de barrio dan identidad sin banderas ni estética institucional. Utiliza pocos marcos ilustrados: que una composición remita a un tebeo no obliga a convertir cada bloque en una viñeta. Conserva etiquetas directas y fuentes junto a cada hecho. Si hay una viñeta, rotúlala «Sátira» y aplica el [criterio editorial](plan-cantabria-municipios.md#criterio-editorial-interno--quién-pone-las-opciones).

## Tokens
Todos los colores se escriben con un token. Los tamaños, espacios y radios también, salvo ajustes finos de una sola pieza (una altura de 0,625 rem en una barra, por ejemplo). `scripts/check-docs.mjs` rechaza colores escritos a mano fuera de `tokens.css`.

### Color
| Token | Uso |
| --- | --- |
| `--color-bg` | Fondo de la página |
| `--color-surface` | Tarjetas y paneles sobre el fondo |
| `--color-text` | Texto normal |
| `--color-text-strong` | Títulos principales |
| `--color-text-muted` | Texto secundario: fechas, etiquetas, ayudas, «Sin dato publicado» |
| `--color-border`, `--color-border-subtle` | Bordes de tarjetas y separadores entre filas |
| `--color-link`, `--color-focus` | Enlaces y contorno de foco |
| `--color-brand`, `--color-on-brand`, `--color-on-brand-muted` | El panel azul destacado (resumen del roadmap) y su texto. Iguales en claro y oscuro |
| `--color-ok`, `--color-error` | Resultado correcto o fallido (estado de la API) |
| `--color-progress`, `--color-progress-track` (y sus variantes `-on-brand`) | Barras de progreso |
| `--badge-pending-*`, `--badge-progress-*`, `--badge-done-*` | Insignias de estado: pendiente, en curso, terminada. En el panel, «Borrador» usa `pending` y «Publicado», `done` |

Cada color tiene versión clara y oscura con `light-dark()`. Al añadir uno, comprueba el contraste en los dos modos: al menos 4,5:1 para texto normal y 3:1 para texto grande y bordes que importan.

### Tipografía
- Fuente del sistema (`--font-sans`): rápida, legible y sin descargas.
- Escala: `--text-sm` (fechas, insignias), `--text-md` (texto), `--text-lg` (títulos de tarjeta), `--text-xl` (títulos de sección), `--text-2xl` (título de página), `--text-display` (una cifra destacada, como el porcentaje del roadmap).
- Pesos: `--weight-semibold` para etiquetas y `--weight-bold` para cifras y el nombre de la web.
- Cifras que se comparan en columna, con `font-variant-numeric: tabular-nums`.

### Espacio y forma
- Espacios: `--space-1` (0,25 rem) a `--space-8` (4 rem). Dentro de un componente, pasos pequeños; entre bloques, `--space-5` o más.
- Radios: `--radius-sm` (insignias), `--radius-md` (paneles pequeños), `--radius-lg` (tarjetas y paneles grandes).
- Anchos: `--width-text` (44 rem) para páginas de lectura, como una ficha, `--width-page` (70 rem) para rejillas, como el roadmap, y `--width-form` (26 rem) para un formulario corto de una columna, como el de entrar en el panel. Margen lateral con `--gutter`.
- Tamaños: `--size-touch` (2,75 rem, 44 px) es la altura mínima de lo que se toca, campos y botones (`.button`).
- Punto de corte: por debajo de 44 rem, las rejillas pasan a una columna.

## Componentes que ya existen
| Componente | Dónde | Notas |
| --- | --- | --- |
| Cabecera con navegación | `web/app/layout.tsx`, `web/app/_components/section-links.tsx` | Nombre de la web a la izquierda y enlaces a la derecha (Autonómicos, Políticos, Partidos, Votaciones, Temas, Comparar, Buscar citas y Roadmap), dentro de `nav aria-label="Principal"`. La sección actual lleva `aria-current` (`page` en su portada, `true` en una ficha), subrayado grueso y `--weight-semibold`, no solo otro color. Por debajo de 30 rem, el nombre va en su línea, sin ocupar más que su texto, y los enlaces debajo (`.site-sections`), que pasan a otra línea si no caben |
| Panel de estado | `web/app/page.tsx` | Lista de definición (`dl`) con resultado en `--color-ok` o `--color-error` |
| Resumen destacado | `web/app/roadmap/roadmap-view.tsx` | Fondo `--color-brand`, cifra en `--text-display` y barra de progreso |
| Tarjeta | `web/app/roadmap/roadmap.module.css` (`.week`) | `--color-surface`, borde y `--radius-lg` |
| Insignia de estado | `web/app/roadmap/roadmap.module.css` (`.badge`) | Texto siempre visible: el color acompaña, no sustituye |
| Selector de roadmaps | `web/app/roadmap/roadmap.module.css` (`.switch`) | Enlaces en un `nav` con forma de píldora. El actual lleva `aria-current`, borde doble y negrita, no solo otro color |
| Cita con su fuente | `web/app/_components/statement.tsx` (`StatementItem` y `StatementList`, con `statement.module.css`) | Tarjeta con la cita en `blockquote` (filete `--color-progress`) y debajo una `dl` con fecha, fuente enlazada, referencia (si existe), fecha de consulta, fecha de actualización de los datos («Datos actualizados», si la fuente la tiene, D-28) y, si se ha corregido después de publicarse, «Corregida en el archivo» con la fecha de la última corrección (D-25). Después, el grupo parlamentario y el partido de esa fecha y, si tiene, sus temas («Tema del archivo» o «Temas del archivo», para que no se lean como un dato de la fuente), cada uno enlazado a su búsqueda. En la búsqueda, encima de la cita, la persona enlazada a su ficha. La usan la ficha de persona y la búsqueda. Es el patrón para cualquier evidencia |
| Origen de un dato | `web/app/_components/source.tsx` (`Origin`, con `.detail` de `source.module.css`) | Línea en `--color-text-muted` bajo un dato, con lo que se le pase delante (un periodo), su fuente enlazada, su referencia, su fecha de consulta y, si la fuente la tiene, la de actualización de los datos: «· consultada el 8 dic 2026 · datos actualizados el 8 dic 2026» (D-28). Cada «·» va pegado a lo anterior con un espacio duro, para que cierre la línea y no abra la siguiente. Va bajo el grupo y el partido de una cita, porque no salen de la fuente de la cita, y bajo cada cargo y pertenencia |
| Periodo | `web/app/_components/source.tsx` (`Period`) | «Del 10 ene 2026 al 28 feb 2026». Si falta una fecha, lo dice: «Desde el 1 mar 2026, sin fecha de fin publicada» o «Hasta el 9 ene 2026, sin fecha de inicio publicada». Si faltan las dos, «Sin dato publicado». Las fechas no se parten entre líneas (`DateText`) |
| Dato que falta | `web/app/_components/source.tsx` (`FixedText`, con `.missing` de `source.module.css`) | El texto fijo («Sin dato publicado» o «Pendiente de revisar») en `--color-text-muted`, en el lugar del dato |
| Enlace a una fuente externa | `web/app/_components/source.tsx` (`SourceLink`) | Flecha «↗» oculta a lectores de pantalla y el texto «(web externa)» solo para ellos, con la clase global `visually-hidden`. La flecha va unida al texto con un espacio duro: no empieza una línea |
| Página pública de lectura | `web/app/_components/public-page.module.css` | El ancho `--width-text`, el título, la entradilla (`.lead`), las secciones separadas por `--space-7`, la frase bajo un título de sección que dice qué contiene (`.sectionIntro`) y los estados de vacío y error. La usan las fichas y los listados |
| Aviso de demostración | `web/app/_components/public-page.module.css` (`.notice`) | Caja discreta con `role="note"` bajo el título de una ficha ficticia, o sobre un listado que incluye fichas ficticias |
| Lista de registros | `web/app/_components/public-page.module.css` (`.records`) | Filas separadas por un filete `--color-border-subtle`. La primera línea, en `--weight-semibold` (`.recordTitle`): el cargo, el grupo, el partido o la persona. Debajo, dónde y el periodo (`.recordLine`), y el origen en `--text-sm`. Para cargos, pertenencias, las personas de un partido y los listados |
| Listado sin API | `web/app/_components/api-unavailable.tsx` | En lugar del listado (o de la búsqueda), una frase en `--color-error` que dice qué pasa y qué hacer |
| Formulario de búsqueda | `web/app/buscar/page.tsx`, con `search.module.css` y `web/app/_components/results-heading.tsx` | Tarjeta `--color-surface` con `role="search"`: dos columnas, una por debajo de 44 rem. Cada campo con su `label` y, si hace falta, una ayuda en `--text-sm` enlazada con `aria-describedby`. Los campos miden al menos `--size-touch` y llevan borde en `--color-text-muted` (3:1) y `box-sizing: border-box`, porque Chromium da `content-box` a los de fecha. Los desplegables empiezan por «Todas» o «Todos»; un valor de la URL que no está en la lista sale como «Valor no reconocido», sin copiar lo que trae la URL. «Desde» y «Hasta» van en un grupo, «Fecha de la cita», lado a lado si caben con 9,5 rem cada una y, si no, una debajo de otra. Un campo con un valor que no vale lleva `aria-invalid`, un borde de 2 px en `--color-error` y remite al aviso de los resultados. Al buscar sin recargar, la página no sube: la vista y el foco van al título «Resultados». Debajo, un único aviso con `role="status"`, siempre el mismo párrafo: el recuento, que no hay coincidencias o qué filtro no vale |
| Entrar en el panel | `web/app/panel/entrar/page.tsx` y `web/app/panel/page.tsx`, con `panel.module.css` | Tarjeta `--color-surface` de una columna, como mucho `--width-form`, con «Usuario» y «Contraseña» (campos como los de la búsqueda) y el botón «Entrar» (`.button`). El aviso va sobre el formulario con `role="alert"`, que se anuncia al aparecer tras la redirección, también «Has cerrado la sesión». Tras un error, el foco vuelve a «Usuario» y los campos remiten al aviso; llevan `aria-invalid` solo si el problema es lo escrito, no si la API no responde. El panel dice con qué cuenta se ha entrado y cuándo caduca la sesión («4 dic 2026 a las 20:25», en hora peninsular y sin partir entre líneas), y ofrece «Cerrar sesión», también si la API no responde. Sin enlace desde la navegación pública |
| Formulario del panel | `web/app/panel/_components/form.tsx`, `edit-form.tsx`, `statement-fields.tsx` y `reveal-focus.tsx`, con `panel.module.css` | La tarjeta de «Entrar», al ancho de la página (`.wide`). Cada campo con su `label` y, entre la etiqueta y el campo, su ayuda en `--text-sm` (`.hint`), enlazada con `aria-describedby`: de una línea (`Field`), de un párrafo, como el texto de una cita o un motivo (`TextAreaField`, que crece hacia abajo), o una lista nativa, como la persona de una cita (`SelectField`, que empieza por «Elige una persona»). La fuente va agrupada en un `fieldset` con su leyenda. Los botones, en fila (`.actions`): «Guardar borrador» y «Guardar y publicar», o, en algo publicado, «Motivo de la corrección» y «Guardar corrección», con su ayuda enlazada. Lleva oculta la versión que leyó (D-25). El aviso va sobre el formulario con `role="alert"`: los errores en `--color-error`, uno por campo, tras «No se ha guardado nada…» (en un alta, «No se ha creado el borrador.»; al retirar, «No se ha retirado.»), y lo guardado en `--color-ok`. Los campos llevan el límite de la API como `maxlength`, salvo el texto de una cita: el navegador cortaría en silencio una cita pegada, así que su límite lo dice la ayuda y, si se pasa, lo rechaza la API. La persona de una cita sale en la lista con su nombre, «· en borrador» si lo está y, solo si otra se llama igual, su enlace, para que quepa en un móvil. Cada campo con un problema repite su motivo debajo (`.fieldError`, en `--color-error` y `--text-sm`, enlazado con `aria-describedby`); si la API lo ha rechazado, lleva además `aria-invalid` y un borde de 2 px en `--color-error`. El foco va al primer campo que revisar y, con JavaScript, `RevealFocus` lo trae a la vista: Next.js deja la vista arriba tras la redirección. Los `id` llevan el prefijo del formulario («partido-5-nombre»). La pestaña lleva el nombre del registro. La ruta del panel tiene relleno vertical para tocarla mejor |
| Ruta del panel | `web/app/panel/_components/panel-page.tsx` (`Breadcrumbs`) | «Panel › Partidos» sobre el título, en `--text-sm`, dentro de `nav aria-label="Ruta del panel"` |
| Estado de un registro | `web/app/panel/_components/panel-page.tsx` (`StatusBadge`) | Píldora con «Borrador» o «Publicado» en la lista de partidos y personas; la de citas va agrupada por estado, con un título por grupo («Borradores (2)») y, si está vacío, una frase («No hay citas retiradas.»). Cada cita lleva su número en la lista y en el título («Cita n.º 9 de…»): es el que se escribe en el motivo cuando otra la sustituye. Bajo el título de la edición, el estado escrito y qué significa, concordando con el registro («publicado» un partido, «publicada» una persona o una cita): si se ve en la web, dónde, y si no, por qué (su persona en borrador, o retirada) |
| Retirar una cita | `web/app/panel/citas/[id]/page.tsx` (`RetireSection`) | Una sección con su título bajo el formulario de la cita, con lo que pasa al retirarla (deja de verse y no tiene vuelta atrás), el campo obligatorio «Motivo de la retirada» y su propio botón, en un formulario aparte: no se confunde con guardar. Una cita retirada muestra sus datos en una `dl`, sin formulario |
| Historial de cambios | `web/app/panel/_components/revision-history.tsx`, con `panel.module.css` | Bajo el formulario de una cita, una persona o un partido, con su título: los cambios del más reciente al más antiguo, entre filetes como la lista de registros. Cada uno con su acción y su fecha y hora (peninsular) como título, la cuenta en `--color-text-muted`, el motivo si lo hay y una `dl` en `--text-sm` con cada campo que cambió, con el nombre y en el orden del formulario, «Antes:» y «Después:» (en un alta, solo el valor). Lo vacío dice «(vacío)», y las fechas no se parten entre líneas. Solo en el panel |
| Fuente del nombre | `web/app/_components/source.tsx` (`NameOrigin`) | Bajo el título de una ficha: «Fuente del nombre» (o «del nombre y las siglas»), la fuente enlazada, la referencia, la fecha de consulta y, si la tiene, la de actualización, en `--text-sm`. Sin fuente, que la base no permite en algo publicado, «Pendiente de revisar» |
| Círculo de la portada | `web/app/page.tsx` y `web/app/_circle/` | [Navegación circular y lista](#el-círculo-de-munin) con la misma selección y cobertura |
| Filtro de un listado | `web/app/politicos/page.tsx`, con `people.module.css` | Como el formulario de la búsqueda, sin `role="search"`, en dos columnas y una por debajo de 44 rem: «Cámara» (empieza por «Todas»; un valor de la URL que no está, «Valor no reconocido») y «En una fecha», cada uno con su ayuda, y «Filtrar» y «Quitar filtros». Debajo, el título «Personas», al que van la vista y el foco al filtrar sin recargar (`ResultsHeading`), y el aviso con `role="status"`: el recuento con los filtros, que no hay nadie o qué filtro no vale, en `--color-error` (CAN03) |
| Cámara autonómica | `web/app/autonomicos/[slug]/page.tsx`, con `regional.module.css` | Sobre el título, el enlace a «Parlamentos autonómicos» en `--text-sm`, con la altura de `--size-touch`. Bajo él, el territorio y la fuente del nombre. «Diputados», como las personas de un partido, con cada cargo y su periodo. «Legislaturas y grupos»: un `h3` por legislatura con su periodo y su fuente, y sus grupos en una lista de registros con su periodo, su fuente y «Partido de su lista» enlazado al partido, «Pendiente de revisar» si su partido está en borrador o «Sin dato publicado» si no consta (CAN03) |
| Importe con su naturaleza | `web/app/_components/economic-concept.tsx` (`ConceptItem` y `NatureGlossary`, con `economic-concept.module.css`) | En la lista de registros: el concepto como lo nombra la fuente; el importe en `--text-lg` y `--weight-semibold` con cifras tabulares y su unidad en `--color-text-muted` («1000,00 € al mes»), o «Sin dato publicado» con la unidad entre paréntesis si la fuente la da; qué es la cifra («Baremo: lo que corresponde al cargo «…» según la norma. No acredita lo que cobra una persona concreta.», «Cifra declarada…», «Pago documentado…»); «Vigencia:» o «Periodo:» con `Period`, y el origen. Antes de la lista, las tres categorías en una `dl` con borde y `--radius-md`, con el texto del glosario. Agrupados por cargo con un `h3`. Nunca se suman (T17) |
| Declaración de bienes | `web/app/_components/asset-declaration.tsx` (`AssetDeclarationItem`, con `asset-declaration.module.css`) | En «Bienes declarados» de la ficha de la persona, tras una entradilla que dice que solo se recogen las líneas del documento, que no se suman ni se estima un patrimonio, qué no se recoge y que un documento puede remitir a otro. Cada documento con un `h3` «Declaración del 3 dic 2025», el motivo («otra causa o sin indicar en el documento» si no consta) y el origen. Sus partidas en una lista de registros: la categoría en negrita y una `dl` en línea con «Alcance» (derecho y porcentaje) y «Valor» («Saldo pendiente» en una deuda), con la cifra en `--weight-semibold` y cifras tabulares, o «Sin dato publicado»; debajo, la página y la fila del documento en `--color-text-muted`. La página del panel de una declaración usa la misma pieza para enseñar lo que se verá. Nunca se suman (T20) |
| Retribuciones de una institución | `web/app/instituciones/[slug]/retribuciones/page.tsx` | Ficha estática como la de una persona: «Retribuciones según la norma: …», una entradilla que dice que un baremo no es lo cobrado y los baremos por cargo. Una cámara autonómica enlaza a ella bajo la fuente de su nombre, y la ficha de la persona, desde «Retribuciones y pagos» (T17) |
| Página 404 | `web/app/not-found.tsx` | Etiqueta pequeña («Error 404»), título que dice qué pasa y una salida: «Volver a la portada» |
| Ficha que no carga | `web/app/_components/load-error.tsx`, usada por los `error.tsx` de las fichas | Título que dice qué pasa, qué hacer y el botón «Reintentar», con borde en `--color-text-muted` para llegar a 3:1. Al aparecer, también tras un reintento sin éxito, el foco va al título |
| Solicitar rectificación | `web/app/_components/rectify-link.tsx`, con `rectify-link.module.css`; formulario en `web/app/rectificar/page.tsx`, con `rectificar.module.css` | Enlace discreto en `--text-sm` y `--color-text-muted` al pie de cada dato publicado (cita, posición, importe, declaración de bienes) y bajo el título de una ficha de persona o partido. Su texto oculto dice de qué dato es («de la cita del 15 ene 2026»), para que los enlaces no se lean iguales. Sin precarga (D-42). El formulario repite el dato arriba, «El dato», y avisa de que nada de lo escrito se publica (D-43) |

Antes de crear un componente nuevo, mira si uno de estos sirve. Si se repite en dos páginas, pasa a un componente compartido.

## Textos de la interfaz
- **Tono:** claro, neutro y concreto. Frases cortas, en segunda persona solo para instrucciones («Abre la fuente»). Sin adjetivos que valoren a nadie.
- **Mayúsculas:** solo al principio de la frase y en nombres propios («Avance de la beta», no «Avance De La Beta»).
- **Formatos:** fechas con `Intl` en `es-ES` («15 ene 2026»), porcentajes con espacio («8 %»), importes con su moneda («1.234,56 €»). Detalle en `docs/convenciones.md`.
- **Estados vacíos y errores:** dicen qué pasa y, si se puede, qué hacer («La API no responde en http://localhost:5080/health.»). Una lista vacía lo dice con una frase completa («Aún no hay declaraciones publicadas de esta persona.»); no es lo mismo que un dato que falta.
- **Datos ficticios:** una ficha de demostración lo avisa bajo su título («Ficha de demostración: la persona y todos sus datos (cargos, grupos, partidos, citas y fuentes) son ficticios.», «Ficha de demostración: el partido y todos sus datos (personas, periodos y fuentes) son ficticios.»). Un listado con fichas ficticias, sobre la lista («El listado incluye fichas de demostración, con datos ficticios.»). Una búsqueda, sobre los resultados («El resultado incluye declaraciones de demostración, con datos ficticios.»).
- **Listados:** por orden alfabético español, igual para todos, y con una entradilla que dice qué contienen, en qué orden y que no son una lista completa.
- **Búsqueda:** la entradilla dice, como la de un listado, que no es una recopilación completa. El recuento dice cuántas coinciden y en qué orden se muestran. Sin coincidencias, «No hay declaraciones publicadas que coincidan con la búsqueda. Prueba a quitar algún filtro o a buscar otras palabras.» y, después, «Que no haya resultados no significa que nadie lo haya dicho: el archivo recoge solo una selección de declaraciones.», con el enlace «Quitar filtros». Un filtro mal escrito muestra su motivo en lugar de los resultados: el de las fechas lo da la web, con el nombre del campo («La fecha «Desde» es posterior a la fecha «Hasta»…»); el del texto, la API. Las ayudas de los campos dicen qué encuentra el texto (principios de palabra, sin palabras de menos de tres letras ni siglas de dos), qué partido cuenta (el del día de la cita) y qué citas deja fuera, que un tema es una clasificación del archivo y que las fechas son las de la cita, con los dos días incluidos.
- **Panel:** cada aviso dice qué ha pasado y qué hacer, con el nombre del campo y su regla («Revisa la URL de la fuente: una dirección completa…»). Si no se ha guardado nada, lo dice primero; si no había nada que cambiar, también («No había cambios que guardar…»). El estado de un registro se escribe («Estado: borrador. No se ve en la web hasta que se publique.»), y un registro de demostración lo avisa bajo su título. En algo publicado, la ayuda del nombre avisa de que solo se corrige: un cambio de denominación aún no se registra (D-24). Corregir algo publicado pide el motivo, y retirar una cita, el suyo: los dos quedan en el historial, que solo se ve en el panel (D-25).
- **Textos fijos:** «Sin dato publicado», «Pendiente de revisar» y «Sin posición documentada» se escriben siempre igual.

## Accesibilidad
- `lang="es"`, un `h1` por página y encabezados en orden.
- Todo se puede usar con teclado y el foco se ve (`--color-focus`).
- La información no depende solo del color: las insignias llevan texto y los estados, palabras.
- Las barras de progreso tienen nombre accesible (`aria-label` o `aria-labelledby`).
- Enlaces con texto que diga adónde llevan; los que abren una fuente externa lo indican.

## Cómo revisar un cambio visual
En el navegador: escritorio y móvil (desde 360 px), claro y oscuro, con datos y sin datos, con la API encendida y apagada. Sigue [evaluar la consulta](procedimientos/evaluar-consulta.md). El [equipo](equipo.md) distingue diseño de verificación independiente.

`npm run test:a11y` pasa axe en esos cuatro casos y comprueba que haya un solo `h1` y ningún desborde horizontal (D-21 en `docs/decisiones.md`). Encuentra el contraste insuficiente o un campo sin nombre, pero no sustituye a la revisión en el navegador: el teclado, el foco, los textos y la fuente junto al dato se miran a mano.

Las votaciones muestran el punto concreto junto al acta y al texto de la iniciativa. En cada ficha se rotula el sentido del voto con palabras y se indica el escaño.

Cada síntesis utiliza la lista compartida del directorio. La etiqueta «Síntesis editorial» separa el texto del archivo de la cita, el voto o el programa. Se incluyen el periodo, la autoría y el original.

## Comparador de partidos

Las dos columnas comparten anchura y tipografía. En móvil se apilan en el orden que eligió el lector. La cabecera fija tema, periodo y convocatoria. Cada columna muestra sus fuentes y distingue el número de documentos del número de síntesis. Las secciones de un mismo PDF cuentan como un documento. Cuando difieren los recuentos se avisa de la cobertura desigual. El volumen de evidencia no mide el apoyo a una propuesta.

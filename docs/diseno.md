# Diseño

Cómo se ve y cómo habla Archivo Munin. Los valores viven en `web/app/tokens.css`; aquí se explica qué significa cada uno y cuándo se usa.

## Principios
1. **El dato y su fuente, juntos.** Cada dato publicado se ve con su fecha y un enlace a su fuente al lado, no en una nota aparte.
2. **Sobrio y legible.** Fondos limpios, un solo color de marca, texto con buen contraste. La web informa; no adorna ni dramatiza.
3. **Lo que falta, se ve.** «Sin dato publicado» o «Pendiente de revisar» tienen su propio estilo discreto; nunca un hueco vacío ni un cero (`docs/fuentes-y-evidencias.md`).
4. **Igual para todos.** Ningún partido ni persona tiene un color, un orden o un tamaño que lo destaque.
5. **Claro y oscuro, móvil y escritorio.** Todo funciona en los cuatro casos desde el primer día.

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
| `--badge-pending-*`, `--badge-progress-*`, `--badge-done-*` | Insignias de estado: pendiente, en curso, terminada |

Cada color tiene versión clara y oscura con `light-dark()`. Al añadir uno, comprueba el contraste en los dos modos: al menos 4,5:1 para texto normal y 3:1 para texto grande y bordes que importan.

### Tipografía
- Fuente del sistema (`--font-sans`): rápida, legible y sin descargas.
- Escala: `--text-sm` (fechas, insignias), `--text-md` (texto), `--text-lg` (títulos de tarjeta), `--text-xl` (títulos de sección), `--text-2xl` (título de página), `--text-display` (una cifra destacada, como el porcentaje del roadmap).
- Pesos: `--weight-semibold` para etiquetas y `--weight-bold` para cifras y el nombre de la web.
- Cifras que se comparan en columna, con `font-variant-numeric: tabular-nums`.

### Espacio y forma
- Espacios: `--space-1` (0,25 rem) a `--space-8` (4 rem). Dentro de un componente, pasos pequeños; entre bloques, `--space-5` o más.
- Radios: `--radius-sm` (insignias), `--radius-md` (paneles pequeños), `--radius-lg` (tarjetas y paneles grandes).
- Anchos: `--width-text` (44 rem) para páginas de lectura, como la portada o una ficha, y `--width-page` (70 rem) para rejillas, como el roadmap. Margen lateral con `--gutter`.
- Punto de corte: por debajo de 44 rem, las rejillas pasan a una columna.

## Componentes que ya existen
| Componente | Dónde | Notas |
| --- | --- | --- |
| Cabecera con navegación | `web/app/layout.tsx`, `web/app/_components/section-links.tsx` | Nombre de la web a la izquierda y enlaces a la derecha (Políticos, Partidos, Roadmap), dentro de `nav aria-label="Principal"`. La sección actual lleva `aria-current` (`page` en su portada, `true` en una ficha), subrayado grueso y `--weight-semibold`, no solo otro color. Por debajo de 30 rem, el nombre va en su línea, sin ocupar más que su texto, y los enlaces debajo |
| Panel de estado | `web/app/page.tsx` | Lista de definición (`dl`) con resultado en `--color-ok` o `--color-error` |
| Resumen destacado | `web/app/roadmap/roadmap-view.tsx` | Fondo `--color-brand`, cifra en `--text-display` y barra de progreso |
| Tarjeta | `web/app/roadmap/roadmap.module.css` (`.week`) | `--color-surface`, borde y `--radius-lg` |
| Insignia de estado | `web/app/roadmap/roadmap.module.css` (`.badge`) | Texto siempre visible: el color acompaña, no sustituye |
| Selector de roadmaps | `web/app/roadmap/roadmap.module.css` (`.switch`) | Enlaces en un `nav` con forma de píldora. El actual lleva `aria-current`, borde doble y negrita, no solo otro color |
| Cita con su fuente | `web/app/politicos/[slug]/page.tsx` (`StatementItem`) | Tarjeta con la cita en `blockquote` (filete `--color-progress`) y debajo una `dl` con fecha, fuente enlazada, referencia (si existe) y fecha de consulta. Después, el grupo parlamentario y el partido de esa fecha. Es el patrón para cualquier evidencia |
| Origen de un dato | `web/app/_components/source.tsx` (`Origin`, con `.detail` de `source.module.css`) | Línea en `--color-text-muted` bajo un dato, con lo que se le pase delante (un periodo), su fuente enlazada, su referencia y su fecha de consulta. Va bajo el grupo y el partido de una cita, porque no salen de la fuente de la cita, y bajo cada cargo y pertenencia |
| Periodo | `web/app/_components/source.tsx` (`Period`) | «Del 10 ene 2026 al 28 feb 2026». Si falta una fecha, lo dice: «Desde el 1 mar 2026, sin fecha de fin publicada» o «Hasta el 9 ene 2026, sin fecha de inicio publicada». Si faltan las dos, «Sin dato publicado». Las fechas no se parten entre líneas (`DateText`) |
| Dato que falta | `web/app/_components/source.tsx` (`FixedText`, con `.missing` de `source.module.css`) | El texto fijo («Sin dato publicado» o «Pendiente de revisar») en `--color-text-muted`, en el lugar del dato |
| Enlace a una fuente externa | `web/app/_components/source.tsx` (`SourceLink`) | Flecha «↗» oculta a lectores de pantalla y el texto «(web externa)» solo para ellos, con la clase global `visually-hidden` |
| Página pública de lectura | `web/app/_components/public-page.module.css` | El ancho `--width-text`, el título, la entradilla (`.lead`), las secciones separadas por `--space-7`, la frase bajo un título de sección que dice qué contiene (`.sectionIntro`) y los estados de vacío y error. La usan las fichas y los listados |
| Aviso de demostración | `web/app/_components/public-page.module.css` (`.notice`) | Caja discreta con `role="note"` bajo el título de una ficha ficticia, o sobre un listado que incluye fichas ficticias |
| Lista de registros | `web/app/_components/public-page.module.css` (`.records`) | Filas separadas por un filete `--color-border-subtle`. La primera línea, en `--weight-semibold` (`.recordTitle`): el cargo, el grupo, el partido o la persona. Debajo, dónde y el periodo (`.recordLine`), y el origen en `--text-sm`. Para cargos, pertenencias, las personas de un partido y los listados |
| Listado sin API | `web/app/_components/api-unavailable.tsx` | En lugar del listado, una frase en `--color-error` que dice qué pasa y qué hacer |
| Página 404 | `web/app/not-found.tsx` | Etiqueta pequeña («Error 404»), título que dice qué pasa y una salida: «Volver a la portada» |
| Ficha que no carga | `web/app/_components/load-error.tsx`, usada por los `error.tsx` de las fichas | Título que dice qué pasa, qué hacer y el botón «Reintentar», con borde en `--color-text-muted` para llegar a 3:1. Al aparecer, también tras un reintento sin éxito, el foco va al título |

Antes de crear un componente nuevo, mira si uno de estos sirve. Si se repite en dos páginas, pasa a un componente compartido.

## Textos de la interfaz
- **Tono:** claro, neutro y concreto. Frases cortas, en segunda persona solo para instrucciones («Abre la fuente»). Sin adjetivos que valoren a nadie.
- **Mayúsculas:** solo al principio de la frase y en nombres propios («Avance de la beta», no «Avance De La Beta»).
- **Formatos:** fechas con `Intl` en `es-ES` («15 ene 2026»), porcentajes con espacio («8 %»), importes con su moneda («1.234,56 €»). Detalle en `docs/convenciones.md`.
- **Estados vacíos y errores:** dicen qué pasa y, si se puede, qué hacer («La API no responde en http://localhost:5080/health.»). Una lista vacía lo dice con una frase completa («Aún no hay declaraciones publicadas de esta persona.»); no es lo mismo que un dato que falta.
- **Datos ficticios:** una ficha de demostración lo avisa bajo su título («Ficha de demostración: la persona y todos sus datos (cargos, grupos, partidos, citas y fuentes) son ficticios.», «Ficha de demostración: el partido y todos sus datos (personas, periodos y fuentes) son ficticios.»). Un listado con fichas ficticias, sobre la lista («El listado incluye fichas de demostración, con datos ficticios.»).
- **Listados:** por orden alfabético español, igual para todos, y con una entradilla que dice qué contienen, en qué orden y que no son una lista completa.
- **Textos fijos:** «Sin dato publicado», «Pendiente de revisar» y «Sin posición documentada» se escriben siempre igual.

## Accesibilidad
- `lang="es"`, un `h1` por página y encabezados en orden.
- Todo se puede usar con teclado y el foco se ve (`--color-focus`).
- La información no depende solo del color: las insignias llevan texto y los estados, palabras.
- Las barras de progreso tienen nombre accesible (`aria-label` o `aria-labelledby`).
- Enlaces con texto que diga adónde llevan; los que abren una fuente externa lo indican.

## Cómo revisar un cambio visual
En el navegador: escritorio y móvil (desde 360 px), claro y oscuro, con datos y sin datos, con la API encendida y apagada. El agente `revisor-ui` (`.claude/agents/revisor-ui.md`) hace esta revisión.

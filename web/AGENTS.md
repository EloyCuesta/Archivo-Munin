<!-- BEGIN:nextjs-agent-rules -->

## This is NOT the Next.js you know

This version has breaking changes — APIs, conventions, and file structure may all differ from your training data. Read the relevant guide in `node_modules/next/dist/docs/` (resolved from this file's directory; in monorepos the `next` package may not be visible from the repo root) before writing any code. Heed deprecation notices.

This block is written and re-added by `next dev` — verify at `node_modules/next/dist/server/lib/generate-agent-files.js`. Removing it from a diff only re-creates the uncommitted change; committing it with your work keeps the tree clean.

<!-- END:nextjs-agent-rules -->

# web — Guía para agentes

El bloque de arriba lo mantiene `next dev`: no lo edites. Lo de abajo es del proyecto.

## Qué hace
La web pública (y, desde T07, el panel privado): Next.js 16 con App Router, TypeScript y Cache Components. Lee los datos de la API (`api/AGENTS.md`); no habla con MySQL.

## Estructura
| Archivo | Qué hace |
| --- | --- |
| `app/layout.tsx` | El documento (`lang="es"`) y la cabecera con la navegación principal |
| `app/tokens.css` | Los tokens de diseño: colores (claro y oscuro), tipografía, espacios, radios y anchos |
| `app/globals.css` | Estilos base y de la cabecera, siempre con tokens |
| `app/page.tsx` y `app/api-status.tsx` | La portada y el estado de la API y de MySQL, pedido en cada visita |
| `app/roadmap/` | Los roadmaps: la beta en `/roadmap` y el piloto de Cantabria en `/roadmap/cantabria` (`app/roadmap/cantabria/`), con la vista compartida `roadmap-view.tsx`. Sus JSON se cambian solo con `scripts/roadmap.mjs` |
| `app/_components/` | Lo que comparten las páginas públicas: el origen de un dato (`source.tsx`, con sus estilos en `source.module.css`: fuente enlazada, periodo, fechas y textos fijos), los estilos de las fichas y los listados (`public-page.module.css`), la tarjeta de una cita (`statement.tsx`, con `statement.module.css`), el aviso de un listado o una búsqueda sin API (`api-unavailable.tsx`), la pantalla de una ficha que no carga (`load-error.tsx`) y los enlaces de la navegación con la sección actual marcada (`section-links.tsx`). La carpeta con `_` no crea rutas |
| `app/politicos/page.tsx` | El listado de personas, pedido en cada visita |
| `app/politicos/[slug]/` | La ficha de una persona (`page.tsx`): cargos, grupos y partidos, y declaraciones, y su pantalla de error si la API falla (`error.tsx`) |
| `app/partidos/page.tsx` | El listado de partidos, pedido en cada visita |
| `app/partidos/[slug]/` | La ficha de un partido (`page.tsx`), con las personas cuya pertenencia consta, y su pantalla de error (`error.tsx`) |
| `app/buscar/` | La búsqueda de declaraciones (`page.tsx`, con `search.module.css`): el formulario GET y los resultados, pedidos en cada visita. `results-heading.tsx` lleva la vista y el foco a «Resultados» cuando cambia la búsqueda sin recargar |
| `app/not-found.tsx` | La página 404 de toda la web |
| `lib/api.ts` | `apiUrl()`: la URL de la API, configurable con `API_URL` |
| `lib/people.ts` | Los tipos de las personas, `listPeople()` (etiqueta `personas`) y `getPerson()` (etiqueta `persona:{slug}`), con caché |
| `lib/topics.ts` | El tipo de los temas y `listTopics()` (etiqueta `temas`), con caché |
| `lib/statements.ts` | `searchStatements()`: la búsqueda, sin caché. Devuelve el resultado o el motivo de un 400 |
| `lib/parties.ts` | Los tipos de los partidos, `listParties()` (etiqueta `partidos`) y `getParty()` (etiqueta `partido:{slug}`), con caché |
| `lib/format.ts` | `formatDate()`: fechas de la API en `es-ES` («15 ene 2026») |
| `playwright.config.ts` | Las pruebas contra la web compilada (`next start` en el 3100), en escritorio y móvil, claro y oscuro |
| `e2e/accesibilidad.spec.ts` | La prueba de accesibilidad: la lista de páginas y, en cada una, axe (WCAG 2.2 A y AA), un solo `h1` y ningún desborde horizontal (D-21) |

## Datos
- Los componentes de servidor piden los datos a la API con `apiUrl()`. Nada de URL de la API escritas a mano.
- Con Cache Components, un dato que cambia en cada petición va en un componente que llama a `connection()` y se envuelve en `<Suspense>` con un texto de espera; así no se pide durante la compilación. Para datos que se pueden cachear, `"use cache"`. Los listados (`app/politicos/page.tsx`) combinan los dos sin `<Suspense>`: llaman a `connection()` al principio de la página, exportan `instant = false` para que la página espere a tenerlo todo y piden los datos con una función con `"use cache"`. Así el listado llega en el HTML, también sin JavaScript (D-19 en `docs/decisiones.md`). La búsqueda (`app/buscar/page.tsx`) hace lo mismo, pero pide los resultados sin caché (D-20). Consulta `node_modules/next/dist/docs/01-app/01-getting-started/08-caching.md`.
- **Páginas que deben dar 404 de verdad** (como la ficha): con Cache Components, un `notFound()` dentro de `<Suspense>` llega cuando la respuesta ya empezó y sale con código 200. Para que sea un 404 real, la página lee `params` y sus datos fuera de `<Suspense>`, los datos van con `"use cache"` (vida de al menos cinco minutos, como el perfil `minutes`), exporta `generateStaticParams` con al menos un valor (un marcador que nunca es válido, para no llamar a la API al compilar), `ensureStatic = "navigation"` (la primera visita espera a la página completa) e `instant = false` (navegar a ella espera, en lugar de mostrar un esqueleto). Si los datos no existen, `notFound()` también en `generateMetadata`. Ejemplo: `app/politicos/[slug]/page.tsx`.
- Una petición fallida se muestra como un estado claro («La API no responde…»), nunca como una página rota. En las páginas con caché, el error se lanza (no se guarda en caché) y lo recoge su `error.tsx`, que en esta versión recibe `retry`. En un listado, el componente que lo pide lo captura y muestra `ApiUnavailable` en su lugar.
- Lo que no llega de la API no se inventa: se muestran «Sin dato publicado» o «Pendiente de revisar», según `docs/fuentes-y-evidencias.md`.

## Estilos
- Solo tokens de `app/tokens.css`: ningún color, tamaño ni radio escrito a mano en un módulo CSS. Si falta un token, se añade allí y en `docs/diseno.md`.
- Un CSS Module por ruta o componente (`page.module.css`, `roadmap.module.css`). Lo global va en `globals.css`.
- Todo se ve bien en claro y en oscuro, y en móvil (desde 360 px) y escritorio.

## Textos y accesibilidad
- Textos en español, con el tono de `docs/diseno.md`. Fechas e importes con `Intl` en `es-ES`.
- Un `h1` por página y encabezados en orden; `nav` con `aria-label`; foco visible; nada que se entienda solo por el color.
- Cada dato publicado muestra su fuente al lado, enlazada.

## Pruebas
```bash
npm run lint
npm run typecheck   # genera los tipos de las rutas (next typegen) y pasa tsc
npm run build
npm run test:a11y   # accesibilidad con axe sobre la compilación de arriba
```
`npm run test:a11y` arranca `next start` en el puerto 3100 y abre cada página de `e2e/accesibilidad.spec.ts` en escritorio y móvil (360 px), en claro y en oscuro. Falla si axe encuentra una infracción de WCAG 2.2 A o AA, si no hay exactamente un `h1` o si la página desborda en horizontal. El mensaje lista cada regla y los elementos afectados. Sin la API, prueba los estados de error; con ella, también los datos (D-21 en `docs/decisiones.md`). Una página nueva se añade a su lista.

La primera vez, instala el navegador de Playwright con `npx playwright install chromium`. En un entorno que ya tenga un Chromium de otra versión (por ejemplo, una sesión en la nube), usa ese: `CHROMIUM_PATH=/ruta/al/chrome npm run test:a11y`.

Además, revisa en el navegador lo que cambie: escritorio y móvil, claro y oscuro, con la API encendida y apagada. Los códigos HTTP de las páginas dinámicas se comprueban también en producción (`npm run build` y `npx next start -p 3100`): en desarrollo, Next.js no sirve la estructura previa y un 404 puede parecer correcto aunque en producción no lo sea.

## Trampas
- Next.js conserva ocultas en el DOM las páginas por las que ya se ha pasado. En una prueba con Playwright, busca por rol (`getByRole('main')`), que solo ve lo visible, y no con un selector como `main`.
- En producción, Next.js prerenderiza también las páginas dinámicas con la URL ya conocida. Un `fetch` sin caché que se alcance en esa pasada no termina nunca y se rechaza al acabarla. Si un `try`/`catch` lo captura, sale un falso «La API no responde» en el registro. Por eso las páginas que piden datos sin caché llaman a `connection()` antes que nada (`app/buscar/page.tsx`).
- Chromium da `box-sizing: content-box` a los campos de fecha: con `width: 100%` y relleno, desbordan. Los campos de un formulario llevan `box-sizing: border-box`.
- El componente Form de Next.js sube al principio de la página en cada envío (`scroll` vale `true` por defecto). En la búsqueda va con `scroll={false}`.
- Con Cache Components, un `redirect()` en una página como `/buscar` no sale como 307: la respuesta ya ha empezado, llega con código 200 y la redirección la hace el JavaScript del navegador. Sin JavaScript, la página queda vacía. Si una redirección tiene que funcionar sin JavaScript, no va en la página.
- Un aviso con `role="status"` solo se anuncia bien si es el mismo nodo y cambia su texto. Un componente de servidor que unas veces devuelve un elemento suelto y otras un fragmento cambia la estructura y React lo vuelve a crear: el aviso va fuera de esas ramas, siempre en el mismo sitio (`app/buscar/page.tsx`).
- Tipos como `LayoutProps` o `PageProps` los genera Next.js en la carpeta .next/types, que no está en Git. Por eso la comprobación de tipos es `npm run typecheck` y no `tsc` a secas: en un clon limpio, `tsc` solo falla.
- `web/.gitignore` ignora `.env*`: la configuración local de la web va en `web/.env.local`, que no se sube.
- `/roadmap` y `/roadmap/cantabria` se generan al compilar: en producción muestran el JSON del commit desplegado.
- `npm run test:a11y` prueba la última compilación: tras un cambio, `npm run build` antes. En local reutiliza un servidor que ya esté en el puerto 3100, aunque sea de una compilación anterior; páralo si no es el tuyo.
- Si `next dev` dice «Another next dev server is already running», hay otro servidor de esta carpeta en marcha (quizá de otra sesión): úsalo o páralo, pero no lances un segundo.

## Si cambias esta zona
- Un color, tamaño o componente visible: `app/tokens.css` y `docs/diseno.md`.
- Un texto visible: revisa que siga el tono de `docs/diseno.md` y que no rompa los textos fijados en `docs/fuentes-y-evidencias.md`.
- Una ruta nueva: el mapa de `AGENTS.md` de la raíz si cambia la estructura, y la lista de páginas de `e2e/accesibilidad.spec.ts`.

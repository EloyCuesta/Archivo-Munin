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
| `app/_components/` | Lo que comparten las páginas públicas: el origen de un dato (`source.tsx`, con sus estilos en `source.module.css`: fuente enlazada, fuente del nombre bajo el título de una ficha, periodo, fechas y textos fijos), los estilos de las fichas y los listados (`public-page.module.css`), la tarjeta de una cita (`statement.tsx`, con `statement.module.css`), el aviso de un listado o una búsqueda sin API (`api-unavailable.tsx`), la pantalla de una ficha que no carga (`load-error.tsx`) y los enlaces de la navegación con la sección actual marcada (`section-links.tsx`). La carpeta con `_` no crea rutas |
| `app/politicos/page.tsx` | El listado de personas, pedido en cada visita |
| `app/politicos/[slug]/` | La ficha de una persona (`page.tsx`): cargos, grupos y partidos, y declaraciones, y su pantalla de error si la API falla (`error.tsx`) |
| `app/partidos/page.tsx` | El listado de partidos, pedido en cada visita |
| `app/partidos/[slug]/` | La ficha de un partido (`page.tsx`), con las personas cuya pertenencia consta, y su pantalla de error (`error.tsx`) |
| `app/buscar/` | La búsqueda de declaraciones (`page.tsx`, con `search.module.css`): el formulario GET y los resultados, pedidos en cada visita. `results-heading.tsx` lleva la vista y el foco a «Resultados» cuando cambia la búsqueda sin recargar |
| `app/panel/` | El panel privado (D-21): `app/panel/entrar/page.tsx` con su Server Action (`app/panel/entrar/actions.ts`), `page.tsx` con la sesión, las secciones y «Cerrar sesión» (`actions.ts`), `layout.tsx` (sin indexar) y `panel.module.css`. No se enlaza desde la navegación pública |
| `app/panel/partidos/` y `app/panel/personas/` | Desde T08 (D-22): la lista (`page.tsx`), el alta (`app/panel/partidos/nuevo/`, `app/panel/personas/nueva/`), la edición (`[id]/page.tsx`) y sus Server Actions (`actions.ts`) |
| `app/panel/_components/` y `app/panel/_lib/` | Lo que comparten esos formularios: los campos y el aviso (`form.tsx`), el formulario de edición (`edit-form.tsx`), el único componente de cliente, que trae a la vista el campo con el foco (`reveal-focus.tsx`), la ruta, el estado y la pantalla de lo que no carga (`panel-page.tsx`); los nombres y límites de los campos (`fields.ts`), los textos de los avisos (`notices.ts`) y la salida de una acción según la API (`actions.ts`) |
| `proxy.ts` | Lleva a `/panel/entrar`, con un 307, a quien abre el panel sin la cookie de sesión. Solo mira la cookie: si la sesión vale lo decide la API |
| `app/not-found.tsx` | La página 404 de toda la web |
| `lib/api.ts` | `apiUrl()`: la URL de la API, configurable con `API_URL` |
| `lib/people.ts` | Los tipos de las personas, `listPeople()` (etiqueta `personas`) y `getPerson()` (etiqueta `persona:{slug}`), con caché y, además, la etiqueta `directorio` |
| `lib/topics.ts` | El tipo de los temas y `listTopics()` (etiqueta `temas`), con caché |
| `lib/statements.ts` | `searchStatements()`: la búsqueda, sin caché. Devuelve el resultado o el motivo de un 400 |
| `lib/parties.ts` | Los tipos de los partidos, `listParties()` (etiqueta `partidos`) y `getParty()` (etiqueta `partido:{slug}`), con caché y la etiqueta `directorio` |
| `lib/directory-cache.ts` | La etiqueta `directorio`, que el panel invalida al guardar o publicar algo que se ve en la web (D-22) |
| `lib/panel-api.ts` | Las llamadas del panel a `/panel/*`, solo en el servidor: sin caché, con el token, y el resultado o su motivo (`invalid`, `not-found`, `conflict`, `unauthorized`, `unavailable`) |
| `lib/format.ts` | `formatDate()`: fechas de la API en `es-ES` («15 ene 2026»); `formatDateTime()`: un instante en hora peninsular («4 dic 2026 a las 20:25») |
| `lib/session.ts` | La sesión del panel, solo en el servidor (`server-only`): `readSession()`, `logIn()`, `logOut()` y `readSessionToken()` (el token para `lib/panel-api.ts`). Llama a `/auth` sin caché con `Authorization: Bearer` y guarda el token en la cookie |
| `lib/session-cookie.ts` | El nombre de la cookie, aparte para que `proxy.ts` no cargue `lib/session.ts` |

## Datos
- Los componentes de servidor piden los datos a la API con `apiUrl()`. Nada de URL de la API escritas a mano.
- Con Cache Components, un dato que cambia en cada petición va en un componente que llama a `connection()` y se envuelve en `<Suspense>` con un texto de espera; así no se pide durante la compilación. Para datos que se pueden cachear, `"use cache"`. Los listados (`app/politicos/page.tsx`) combinan los dos sin `<Suspense>`: llaman a `connection()` al principio de la página, exportan `instant = false` para que la página espere a tenerlo todo y piden los datos con una función con `"use cache"`. Así el listado llega en el HTML, también sin JavaScript (D-19 en `docs/decisiones.md`). La búsqueda (`app/buscar/page.tsx`) hace lo mismo, pero pide los resultados sin caché (D-20). Consulta `node_modules/next/dist/docs/01-app/01-getting-started/08-caching.md`.
- **Páginas que deben dar 404 de verdad** (como la ficha): con Cache Components, un `notFound()` dentro de `<Suspense>` llega cuando la respuesta ya empezó y sale con código 200. Para que sea un 404 real, la página lee `params` y sus datos fuera de `<Suspense>`, los datos van con `"use cache"` (vida de al menos cinco minutos, como el perfil `minutes`), exporta `generateStaticParams` con al menos un valor (un marcador que nunca es válido, para no llamar a la API al compilar), `ensureStatic = "navigation"` (la primera visita espera a la página completa) e `instant = false` (navegar a ella espera, en lugar de mostrar un esqueleto). Si los datos no existen, `notFound()` también en `generateMetadata`. Ejemplo: `app/politicos/[slug]/page.tsx`.
- Una petición fallida se muestra como un estado claro («La API no responde…»), nunca como una página rota. En las páginas con caché, el error se lanza (no se guarda en caché) y lo recoge su `error.tsx`, que en esta versión recibe `retry`. En un listado, el componente que lo pide lo captura y muestra `ApiUnavailable` en su lugar.
- Lo que no llega de la API no se inventa: se muestran «Sin dato publicado» o «Pendiente de revisar», según `docs/fuentes-y-evidencias.md`.

## Panel
- La sesión se comprueba con la API en cada visita, sin caché (`readSession()`), en una página que llama a `connection()` e `instant = false`, como los listados. Nada que dependa de la sesión va con `"use cache"`: una sesión cerrada tiene que dejar de valer en la petición siguiente.
- El token solo lo leen y escriben `lib/session.ts` (en el servidor) y el navegador como cookie `httpOnly`. Nunca va a un componente de cliente, a la URL ni al registro. `lib/panel-api.ts` lo pide a `readSessionToken()`.
- Lo que escribe (entrar, salir y los formularios) es una Server Action que lleva el token a la API en cada llamada: no se fía de lo que haya comprobado la página. Si la API dice que la sesión ya no vale, la acción lleva a «Entrar» con `?sesion=caducada` (D-21).
- Los formularios de partidos y personas siguen el patrón de «Entrar»: la acción redirige con un código (`?error=nombre,fuente-url`, `?guardado=publicado`) y la página busca su texto en `app/panel/_lib/notices.ts`. Cada clave de error de la API tiene su campo en `app/panel/_lib/fields.ts`: una clave nueva va en las dos listas.
- Las páginas del panel pintan ellas mismas la sesión caducada, la API caída y el registro que no existe, sin `redirect()` ni `notFound()` (ver «Trampas»).
- Si la API responde 409 (otra petición ha cambiado el registro mientras se guardaba), la acción vuelve con `?error=conflicto`. En «Guardar y publicar», lo que falla al publicar ya tiene los cambios guardados, y su aviso lo dice (`api-publicar`, `publicar-conflicto` y, en «Entrar», `sesion=caducada-sin-publicar`).
- La acción que guarda o publica algo que se ve en la web llama a `updateTag(directoryCacheTag)`: el directorio lo muestra en la siguiente visita (D-22). `updateTag` solo funciona en una Server Action.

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
```
Además, revisa en el navegador lo que cambie: escritorio y móvil, claro y oscuro, con la API encendida y apagada. Los códigos HTTP de las páginas dinámicas se comprueban también en producción (`npm run build` y `npx next start -p 3100`): en desarrollo, Next.js no sirve la estructura previa y un 404 puede parecer correcto aunque en producción no lo sea.

## Trampas
- Next.js conserva ocultas en el DOM las páginas por las que ya se ha pasado. En una prueba con Playwright, busca por rol (`getByRole('main')`), que solo ve lo visible, y no con un selector como `main`.
- En producción, Next.js prerenderiza también las páginas dinámicas con la URL ya conocida. Un `fetch` sin caché que se alcance en esa pasada no termina nunca y se rechaza al acabarla. Si un `try`/`catch` lo captura, sale un falso «La API no responde» en el registro. Por eso las páginas que piden datos sin caché llaman a `connection()` antes que nada (`app/buscar/page.tsx`).
- Chromium da `box-sizing: content-box` a los campos de fecha: con `width: 100%` y relleno, desbordan. Los campos de un formulario llevan `box-sizing: border-box`.
- El componente Form de Next.js sube al principio de la página en cada envío (`scroll` vale `true` por defecto). En la búsqueda va con `scroll={false}`.
- Con Cache Components, un `redirect()` en una página como `/buscar` no sale como 307: la respuesta ya ha empezado, llega con código 200 y la redirección la hace el JavaScript del navegador. Sin JavaScript, la página queda vacía. Si una redirección tiene que funcionar sin JavaScript, no va en la página.
- Con Cache Components, `useActionState` no sirve sin JavaScript: tras el envío, la página que llega no trae el estado de la acción (solo va en los datos de React) y el aviso no se ve. Una Server Action que tiene que avisar redirige a la página con el motivo en la URL, y la página lo pinta con un texto fijo de una lista, sin copiar lo que trae la URL (`app/panel/entrar/`). Un `redirect()` dentro de una Server Action sí funciona sin JavaScript (303).
- Tras una redirección, Next.js vuelve a crear la página: un aviso que llega así va con `role="alert"`, que se anuncia al aparecer, aunque no sea un error (`app/panel/entrar/page.tsx`).
- Tras la redirección de una Server Action, Next.js deja la vista arriba aunque `autoFocus` haya puesto el foco en un campo más abajo: en móvil, el campo queda fuera de la pantalla. `RevealFocus` (`app/panel/_components/reveal-focus.tsx`) lo trae a la vista un fotograma después. Sin JavaScript no hace falta: el navegador ya lleva la vista al campo con `autofocus`.
- Next.js conserva ocultas en el DOM las páginas ya visitadas, con sus `id`. Si dos formularios comparten uno (`nombre` en «Nuevo partido» y en la edición), la etiqueta de la página visible puede apuntar al campo oculto. Los `id` de los formularios del panel llevan el prefijo del formulario (`partido-5-nombre`); el `name` no cambia.
- `next start` aparece en la lista de procesos como `next-server`: búscalo por ese nombre para pararlo. Si el puerto sigue ocupado, el servidor nuevo falla al arrancar y sigue respondiendo el viejo, con la compilación anterior.
- Los avisos que elige un parámetro de la URL se buscan en un `Map`, no en un objeto: con un objeto, `?error=constructor` encuentra una propiedad heredada (`app/panel/entrar/page.tsx`).
- Un aviso con `role="status"` solo se anuncia bien si es el mismo nodo y cambia su texto. Un componente de servidor que unas veces devuelve un elemento suelto y otras un fragmento cambia la estructura y React lo vuelve a crear: el aviso va fuera de esas ramas, siempre en el mismo sitio (`app/buscar/page.tsx`).
- Tipos como `LayoutProps` o `PageProps` los genera Next.js en la carpeta .next/types, que no está en Git. Por eso la comprobación de tipos es `npm run typecheck` y no `tsc` a secas: en un clon limpio, `tsc` solo falla.
- En producción (`npm run build` y `next start`), la cookie del panel es `Secure`: el navegador la acepta por HTTPS y en `http://localhost`, pero no por HTTP desde otra dirección (una IP de la red, un nombre de Docker). Ahí, entrar vuelve a «Entrar» sin aviso. Prueba el panel en `localhost` o con HTTPS.
- `web/.gitignore` ignora `.env*`: la configuración local de la web va en `web/.env.local`, que no se sube.
- `/roadmap` y `/roadmap/cantabria` se generan al compilar: en producción muestran el JSON del commit desplegado.
- Si `next dev` dice «Another next dev server is already running», hay otro servidor de esta carpeta en marcha (quizá de otra sesión): úsalo o páralo, pero no lances un segundo.

## Si cambias esta zona
- Un color, tamaño o componente visible: `app/tokens.css` y `docs/diseno.md`.
- Un texto visible: revisa que siga el tono de `docs/diseno.md` y que no rompa los textos fijados en `docs/fuentes-y-evidencias.md`.
- Una ruta nueva: el mapa de `AGENTS.md` de la raíz si cambia la estructura.

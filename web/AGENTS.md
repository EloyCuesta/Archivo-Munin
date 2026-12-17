<!-- BEGIN:nextjs-agent-rules -->

## This is NOT the Next.js you know

This version has breaking changes — APIs, conventions, and file structure may all differ from your training data. Read the relevant guide in `node_modules/next/dist/docs/` (resolved from this file's directory; in monorepos the `next` package may not be visible from the repo root) before writing any code. Heed deprecation notices.

This block is written and re-added by `next dev` — verify at `node_modules/next/dist/server/lib/generate-agent-files.js`. Removing it from a diff only re-creates the uncommitted change; committing it with your work keeps the tree clean.

<!-- END:nextjs-agent-rules -->

# web — Guía para agentes

El bloque de arriba lo mantiene `next dev`: no lo edites. Lo de abajo es del proyecto.

## Qué hace
La web pública y el panel privado (D-23) usan Next.js 16 con App Router, TypeScript y Cache Components. Acceden a MySQL a través de la API.

## Estructura

- `app/page.tsx` monta el círculo de portada. `app/_circle/` separa la selección institucional del servidor, los clientes públicos de la API y la navegación React. Conserva lista, URL, vuelta y el aviso de cobertura. Revisa [la arquitectura](../docs/arquitectura.md#portada-y-fuentes-institucionales) y prueba `e2e/circulo.spec.ts`. Los ejemplos ficticios de las maquetas se quedan en la documentación.

- `app/` contiene las rutas, la navegación en `app/layout.tsx` y los componentes compartidos en `app/_components/`. Busca los patrones de citas, fuentes y estados en [Componentes que ya existen](../docs/diseno.md#componentes-que-ya-existen).
- `lib/` contiene el cliente, los tipos de respuesta y los formatos. `lib/api.ts` resuelve `API_URL` con `apiUrl()`. La configuración local va en `web/.env.local`.
- `app/autonomicos/` es el apartado regional (CAN03, D-33): el listado de cámaras autonómicas y la ficha de cada una (`app/autonomicos/[slug]/`), con sus diputados y sus grupos por legislatura. Se llega desde la portada. El filtro por cámara y fecha está en el listado de `app/politicos/`.
- `app/instituciones/[slug]/retribuciones/` es la ficha de baremos de una institución, estatal o autonómica (T17, D-39). La ficha de la persona muestra lo declarado y lo pagado con `app/_components/economic-concept.tsx` y enlaza aquí. Los datos llegan de `lib/economic-concepts.ts`. Sus declaraciones de bienes (T20) se muestran con `app/_components/asset-declaration.tsx`, con datos de `lib/asset-declarations.ts`.
- `app/rectificar/` es el formulario público de solicitud de rectificación (T21, D-43), sin indexar. Se llega desde el enlace «Solicitar rectificación» (`app/_components/rectify-link.tsx`) de cada cita, posición, importe, declaración de bienes y ficha de persona o partido, con `?tipo=…&ref=…`. Su Server Action envía a la API desde el servidor con `lib/rectifications.ts` y redirige con `?enviada=1` o `?error=…`, nunca con lo escrito. El panel las gestiona en `app/panel/rectificaciones/`.
- `app/roadmap/` sirve ambos planes con la vista compartida `roadmap-view.tsx`. Sus páginas se generan al compilar con el JSON del commit desplegado. Actualiza el estado desde la raíz con `scripts/roadmap.mjs`.
- `app/panel/` es el panel privado (D-23), sin indexar y sin enlace desde la navegación pública: «Entrar» en `app/panel/entrar/`, la portada con la sesión y «Cerrar sesión», desde T08 (D-24) `app/panel/partidos/` y `app/panel/personas/` (lista, alta, edición y sus Server Actions) y desde T09 (D-25) `app/panel/citas/` (lista por estado, alta, edición, retirada y sus Server Actions). Desde T17 (D-39), `app/panel/conceptos/` edita los conceptos económicos igual, con la versión entera de la API en lugar de `updatedAt`. Desde T20 (D-42), `app/panel/bienes/` lista las declaraciones de bienes y, en cada una, muestra cómo se verá y permite publicarla o retirarla con motivo; sus partidas no se editan. Desde T21 (D-43), `app/panel/rectificaciones/` lista las solicitudes de rectificación y, en cada una, muestra lo enviado y su rastro y permite pasarla a revisión, aceptarla eligiendo la corrección o retirada ya hecha del dato, o rechazarla. Sus acciones no llaman a `updateTag`: el dato cambia con la acción de su propia página. Sus formularios comparten `app/panel/_components/` (campos, avisos, el formulario de edición de partidos y personas, los campos de una cita, el historial de cambios y `reveal-focus.tsx`, el único componente de cliente) y `app/panel/_lib/` (nombres y límites de los campos en `fields.ts`, textos de los avisos en `notices.ts` y la salida de una acción según la API en `actions.ts`).
- `proxy.ts` lleva a `/panel/entrar` (307) a quien abre el panel sin la cookie de sesión. Si la sesión vale lo decide la API.
- `lib/session.ts` (solo en el servidor) lee la sesión, entra, sale y da el token a `lib/panel-api.ts`, que llama a `/panel/*` sin caché y devuelve el resultado o su motivo (`invalid`, `not-found`, `conflict`, `unauthorized`, `unavailable`). `lib/session-cookie.ts` guarda el nombre de la cookie aparte, para que `proxy.ts` no cargue `lib/session.ts`. `lib/directory-cache.ts` es la etiqueta `directorio`, que llevan las funciones con caché de `lib/people.ts`, `lib/parties.ts` y `lib/institutions.ts`.

## Datos

- Los componentes de servidor hacen las peticiones con `apiUrl()`.
- Los datos por petición van en un componente que llama primero a `connection()`, bajo `<Suspense>` con texto de espera. Consulta la guía de caché en `node_modules/next/dist/docs/01-app/01-getting-started/08-caching.md`.
- Los listados y la búsqueda entregan los resultados en el HTML incluso sin JavaScript. Llaman a `connection()` al principio de la página y exportan `instant = false`, sin un `<Suspense>` alrededor del contenido. El listado pide los datos con `"use cache"` (`app/politicos/page.tsx`, D-19). Los resultados de la búsqueda se piden sin caché (`app/buscar/page.tsx`, D-20).
- Para un HTTP 404 real, la ficha lee `params` y los datos fuera de `<Suspense>`, donde la respuesta aún puede fijar el código. Usa `"use cache"` con una vida de al menos cinco minutos, `generateStaticParams` con un marcador no válido que evita pedir datos al compilar, `ensureStatic = "navigation"` e `instant = false`. Si el dato no existe, llama a `notFound()` también en `generateMetadata`. Sigue `app/politicos/[slug]/page.tsx`.
- En una ficha, lanza los errores de petición para que los recoja `error.tsx` con `retry` y queden fuera de la caché. En un listado o búsqueda, captura el fallo y muestra `ApiUnavailable`. Para datos ausentes o en conflicto, aplica los textos fijos de [Fuentes y evidencias](../docs/fuentes-y-evidencias.md#textos-fijos-para-lo-que-falta).

## Panel
- La sesión se comprueba con la API en cada visita, sin caché (`readSession()`), en una página que llama a `connection()` e `instant = false`, como los listados. Nada que dependa de la sesión va con `"use cache"`: una sesión cerrada tiene que dejar de valer en la petición siguiente.
- El token solo lo leen y escriben `lib/session.ts` (en el servidor) y el navegador como cookie `httpOnly`. Nunca va a un componente de cliente, a la URL ni al registro. `lib/panel-api.ts` lo pide a `readSessionToken()`.
- Lo que escribe (entrar, salir y los formularios) es una Server Action que lleva el token a la API en cada llamada: no se fía de lo que haya comprobado la página. Si la API dice que la sesión ya no vale, la acción lleva a «Entrar» con `?sesion=caducada` (D-23).
- Los formularios del panel siguen el patrón de «Entrar»: la acción redirige con un código (`?error=nombre,fuente-url`, `?guardado=publicado`) y la página busca su texto en `app/panel/_lib/notices.ts`. Cada clave de error de la API tiene su campo en `app/panel/_lib/fields.ts`: una clave nueva va en las dos listas. Dos formularios de la misma página no comparten nombre de campo: el motivo de «Retirar» es `motivo-retirada`, no `motivo`.
- Las páginas del panel pintan ellas mismas la sesión caducada, la API caída y el registro que no existe, sin `redirect()` ni `notFound()` (ver «Trampas»).
- Cada formulario de edición lleva oculta la versión que leyó (`version`, el `updatedAt` de la API). Si la API responde 409 (otra petición ha cambiado el registro desde entonces o mientras se guardaba), la acción vuelve con `?error=conflicto`. Si el guardado no cambia nada, la API devuelve la misma versión y la acción vuelve con `?guardado=sin-cambios`. En «Guardar y publicar», lo que falla al publicar ya tiene los cambios guardados, y su aviso lo dice (`api-publicar`, `publicar-conflicto` y, en «Entrar», `sesion=caducada-sin-publicar`); se publica con la versión que devuelve el guardado (D-25).
- La acción que guarda, publica o retira algo que se ve en la web llama a `updateTag(directoryCacheTag)`: el directorio y las fichas lo muestran en la siguiente visita (D-24). `updateTag` solo funciona en una Server Action.

## Estilos

- Usa `app/tokens.css` para colores, tamaños y radios. Añade los tokens que falten allí y en `docs/diseno.md`.
- Usa un CSS Module por ruta o componente. Los estilos globales van en `app/globals.css`.

## Textos y accesibilidad

- Sigue el tono de `docs/diseno.md`, formatea con `Intl` en `es-ES` y enlaza la fuente junto al dato.
- Usa un `h1` por página, encabezados en orden y `nav` con `aria-label`. El foco debe verse y la información debe entenderse sin depender del color.

## Pruebas

Ejecuta el bloque web de [Verificación local](../docs/verificacion.md#al-cerrar). Añade las páginas nuevas a `e2e/accesibilidad.spec.ts`. La prueba usa axe (WCAG 2.2 A y AA) y comprueba el `h1` único y que la página no desborde. Sin la API cubre los estados de error y con ella cubre también los datos (D-21).

Revisa los cambios visibles en escritorio y móvil (desde 360 px), claro y oscuro, con y sin API. Comprueba los códigos HTTP de las páginas dinámicas con la compilación de producción servida por `next start`. En desarrollo, un 404 puede parecer correcto aunque en producción llegue un 200.

## Trampas

- Una página que lee `searchParams` es dinámica y la cabecera, con su `<Suspense>`, ya envía el 200: ahí `notFound()` no da un 404. Por eso la cámara autonómica es una ficha estática y su filtro por fecha está en el listado de políticos (D-33).
- Next.js conserva páginas visitadas ocultas en el DOM. En Playwright usa selectores por rol, como `getByRole("main")`, para seleccionar la página visible.
- En el prerenderizado de rutas conocidas, un `fetch` sin caché se rechaza al acabar la pasada. Si el `catch` lo captura aparece un falso «La API no responde». Llama a `connection()` antes del `fetch`.
- Si la respuesta de una página ya empezó, `redirect()` puede llegar como 200 y depender del JavaScript del navegador. Si debe funcionar sin JavaScript, redirige antes de servir la página.
- En formularios, `box-sizing: border-box` evita que los campos de fecha desborden en Chromium. Usa `scroll={false}` en el Form de la búsqueda para conservar el desplazamiento.
- Mantén el aviso con `role="status"` en el mismo nodo y actualiza su texto. React lo recrea si cambia la estructura entre ramas.
- `npm run typecheck` genera `LayoutProps` y `PageProps` antes de pasar `tsc`. En un clon limpio los tipos generados aún no existen.
- Comprueba si hay un servidor activo de otra sesión antes de arrancar otro. Playwright puede reutilizar en el puerto 3100 una compilación anterior. `next start` aparece en la lista de procesos como `next-server`.
- Con Cache Components, `useActionState` no sirve sin JavaScript: la página que llega tras el envío no trae el estado de la acción. Una Server Action que tiene que avisar redirige con el motivo en la URL, y la página pinta un texto fijo de una lista (`app/panel/entrar/`). Un `redirect()` dentro de una Server Action sí funciona sin JavaScript (303).
- Tras esa redirección, Next.js vuelve a crear la página: el aviso va con `role="alert"`, que se anuncia al aparecer, aunque no sea un error. Busca el texto en un `Map`, no en un objeto: con un objeto, `?error=constructor` encuentra una propiedad heredada.
- Tras la redirección de una Server Action, Next.js deja la vista arriba aunque `autoFocus` haya puesto el foco más abajo: en móvil, el campo queda fuera de la pantalla. `RevealFocus` lo trae a la vista un fotograma después.
- Si dos formularios visitados comparten un `id`, la etiqueta de la página visible puede apuntar al campo de la oculta. Los `id` del panel llevan el prefijo del formulario (`partido-5-nombre`); el `name` no cambia.
- Un enlace del panel a una ficha pública va con `prefetch={false}`: la precarga genera la ficha antes de publicar y puede guardarla en caché después de que la acción la invalide, así que la ficha seguiría unos minutos sin el cambio (D-42). También los enlaces «Solicitar rectificación», que salen en cada dato de una ficha.
- En producción, la cookie del panel es `Secure`: el navegador la acepta por HTTPS y en `http://localhost`, no por HTTP desde otra dirección (una IP de la red, un nombre de Docker). Ahí, entrar vuelve a «Entrar» sin aviso.

## Si cambias esta zona

Si una ruta cambia la estructura del repositorio, actualiza el mapa del [README](../README.md). Para cambios de estilos, textos o contratos de la API, consulta la [tabla de mantenimiento](../AGENTS.md#mantener-la-documentación).

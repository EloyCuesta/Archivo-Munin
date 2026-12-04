<!-- BEGIN:nextjs-agent-rules -->

## This is NOT the Next.js you know

This version has breaking changes — APIs, conventions, and file structure may all differ from your training data. Read the relevant guide in `node_modules/next/dist/docs/` (resolved from this file's directory; in monorepos the `next` package may not be visible from the repo root) before writing any code. Heed deprecation notices.

This block is written and re-added by `next dev` — verify at `node_modules/next/dist/server/lib/generate-agent-files.js`. Removing it from a diff only re-creates the uncommitted change; committing it with your work keeps the tree clean.

<!-- END:nextjs-agent-rules -->

# web — Guía para agentes

El bloque de arriba lo mantiene `next dev`: no lo edites. Lo de abajo es del proyecto.

## Qué hace
La web pública y el futuro panel privado (T07) usan Next.js 16 con App Router, TypeScript y Cache Components. Acceden a MySQL a través de la API.

## Estructura

- `app/` contiene las rutas, la navegación en `app/layout.tsx` y los componentes compartidos en `app/_components/`. Busca los patrones de citas, fuentes y estados en [Componentes que ya existen](../docs/diseno.md#componentes-que-ya-existen).
- `lib/` contiene el cliente, los tipos de respuesta y los formatos. `lib/api.ts` resuelve `API_URL` con `apiUrl()`. La configuración local va en `web/.env.local`.
- `app/roadmap/` sirve ambos planes con la vista compartida `roadmap-view.tsx`. Sus páginas se generan al compilar con el JSON del commit desplegado. Actualiza el estado desde la raíz con `scripts/roadmap.mjs`.

## Datos

- Los componentes de servidor hacen las peticiones con `apiUrl()`.
- Los datos por petición van en un componente que llama primero a `connection()`, bajo `<Suspense>` con texto de espera. Consulta la guía de caché en `node_modules/next/dist/docs/01-app/01-getting-started/08-caching.md`.
- Los listados y la búsqueda entregan los resultados en el HTML incluso sin JavaScript. Llaman a `connection()` al principio de la página y exportan `instant = false`, sin un `<Suspense>` alrededor del contenido. El listado pide los datos con `"use cache"` (`app/politicos/page.tsx`, D-19). Los resultados de la búsqueda se piden sin caché (`app/buscar/page.tsx`, D-20).
- Para un HTTP 404 real, la ficha lee `params` y los datos fuera de `<Suspense>`, donde la respuesta aún puede fijar el código. Usa `"use cache"` con una vida de al menos cinco minutos, `generateStaticParams` con un marcador no válido que evita pedir datos al compilar, `ensureStatic = "navigation"` e `instant = false`. Si el dato no existe, llama a `notFound()` también en `generateMetadata`. Sigue `app/politicos/[slug]/page.tsx`.
- En una ficha, lanza los errores de petición para que los recoja `error.tsx` con `retry` y queden fuera de la caché. En un listado o búsqueda, captura el fallo y muestra `ApiUnavailable`. Para datos ausentes o en conflicto, aplica los textos fijos de [Fuentes y evidencias](../docs/fuentes-y-evidencias.md#textos-fijos-para-lo-que-falta).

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

- Next.js conserva páginas visitadas ocultas en el DOM. En Playwright usa selectores por rol, como `getByRole("main")`, para seleccionar la página visible.
- En el prerenderizado de rutas conocidas, un `fetch` sin caché se rechaza al acabar la pasada. Si el `catch` lo captura aparece un falso «La API no responde». Llama a `connection()` antes del `fetch`.
- Si la respuesta de una página ya empezó, `redirect()` puede llegar como 200 y depender del JavaScript del navegador. Si debe funcionar sin JavaScript, redirige antes de servir la página.
- En formularios, `box-sizing: border-box` evita que los campos de fecha desborden en Chromium. Usa `scroll={false}` en el Form de la búsqueda para conservar el desplazamiento.
- Mantén el aviso con `role="status"` en el mismo nodo y actualiza su texto. React lo recrea si cambia la estructura entre ramas.
- `npm run typecheck` genera `LayoutProps` y `PageProps` antes de pasar `tsc`. En un clon limpio los tipos generados aún no existen.
- Comprueba si hay un servidor activo de otra sesión antes de arrancar otro. Playwright puede reutilizar en el puerto 3100 una compilación anterior.

## Si cambias esta zona

Si una ruta cambia la estructura del repositorio, actualiza el mapa del [README](../README.md). Para cambios de estilos, textos o contratos de la API, consulta la [tabla de mantenimiento](../AGENTS.md#mantener-la-documentación).

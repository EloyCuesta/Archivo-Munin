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
| `lib/api.ts` | `apiUrl()`: la URL de la API, configurable con `API_URL` |

## Datos
- Los componentes de servidor piden los datos a la API con `apiUrl()`. Nada de URL de la API escritas a mano.
- Con Cache Components, un dato que cambia en cada petición va en un componente que llama a `connection()` y se envuelve en `<Suspense>` con un texto de espera; así no se pide durante la compilación. Para datos que se pueden cachear, `"use cache"`. Consulta `node_modules/next/dist/docs/01-app/01-getting-started/08-caching.md`.
- Una petición fallida se muestra como un estado claro («La API no responde…»), nunca como una página rota.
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
```
Además, revisa en el navegador lo que cambie: escritorio y móvil, claro y oscuro, con la API encendida y apagada.

## Trampas
- Tipos como `LayoutProps` o `PageProps` los genera Next.js en la carpeta .next/types, que no está en Git. Por eso la comprobación de tipos es `npm run typecheck` y no `tsc` a secas: en un clon limpio, `tsc` solo falla.
- `web/.gitignore` ignora `.env*`: la configuración local de la web va en `web/.env.local`, que no se sube.
- `/roadmap` y `/roadmap/cantabria` se generan al compilar: en producción muestran el JSON del commit desplegado.
- Si `next dev` dice «Another next dev server is already running», hay otro servidor de esta carpeta en marcha (quizá de otra sesión): úsalo o páralo, pero no lances un segundo.

## Si cambias esta zona
- Un color, tamaño o componente visible: `app/tokens.css` y `docs/diseno.md`.
- Un texto visible: revisa que siga el tono de `docs/diseno.md` y que no rompa los textos fijados en `docs/fuentes-y-evidencias.md`.
- Una ruta nueva: el mapa de `AGENTS.md` de la raíz si cambia la estructura.

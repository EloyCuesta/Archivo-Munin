# Convenciones

Cómo se escribe el código, cómo se trabaja con Git y qué formatos se usan. El formato básico de los archivos (codificación, sangría, final de línea) lo fija `.editorconfig`.

## Idioma
- **Identificadores en inglés:** clases, propiedades, funciones, tablas y columnas (`Statement`, `StatedOn`, `apiUrl`).
- **Todo lo demás en español:** comentarios, documentación, mensajes de registro, textos de la interfaz, nombres de ramas y commits.
- Los términos del dominio siguen `docs/glosario.md`, en español en el texto y con su equivalente del código.

## C# (`api/`)
- `Nullable` activado y sin avisos: la compilación debe salir con 0 advertencias.
- Espacios de nombres de archivo (`namespace ArchivoMunin.Api;`), clases `sealed` salvo que se hereden, `internal` para lo que no sale del proyecto.
- Constructores primarios para inyectar dependencias (`MuninDbContext(DbContextOptions<…> options)`), `record` para respuestas y datos inmutables.
- Llaves siempre, también en un `if` de una línea. `var` cuando el tipo se ve en la misma línea.
- Asíncrono de extremo a extremo y con `CancellationToken` en las rutas.
- Entidades en `api/ArchivoMunin.Api/Model/`; su configuración (tabla, longitudes, índices, relaciones) en `MuninDbContext.OnModelCreating`, no con atributos.
- Comentarios `///` en español en lo público y en lo que no es evidente; explican el porqué, no repiten el código.

## TypeScript y React (`web/`)
- `strict` y sin `any`. Tipos con `type`; `import type` para lo que solo es tipo.
- Componentes de servidor por defecto; `"use client"` solo cuando haga falta interacción en el navegador.
- Exportaciones con nombre, salvo las páginas y layouts, que Next.js exige por defecto.
- Imports internos con el alias `@/` (`@/lib/api`).
- Comillas dobles y punto y coma, como deja el proyecto de Next.js; `npm run lint` decide en caso de duda.

## CSS
- Solo tokens de `web/app/tokens.css`; nada de colores, tamaños ni radios escritos a mano (`docs/diseno.md`).
- CSS Modules por ruta o componente, con clases en camelCase (`overviewTop`). Clases globales, pocas y en kebab-case (`site-header`).
- Unidades `rem` para tamaños y espacios; `clamp()` para lo que escala con la pantalla.

## Formatos de datos
| Dato | En la base y la API | En pantalla |
| --- | --- | --- |
| Fecha de calendario | `date` / `DateOnly` / `AAAA-MM-DD` | `Intl.DateTimeFormat("es-ES", { dateStyle: "medium" })`: «15 ene 2026» |
| Fecha y hora | `datetime(6)` en UTC | Hora de Madrid cuando se muestre |
| Importe | Decimal exacto con su moneda (T16) | `Intl.NumberFormat("es-ES", { style: "currency", currency: "EUR" })` |
| Porcentaje | Número | Con espacio antes del signo: «8 %» |
| Identificador público | `Slug` en minúsculas con guiones | En la URL: `/politicos/persona-demo` |

## Git
- **Ramas cortas**, una por tarea, desde `main` actualizada: `tNN-descripcion` para las del calendario (`t02-base-inicial`), `canNN-descripcion` para las del piloto de Cantabria y un nombre descriptivo para el resto (`docs-estructura`).
- **Commits** con el formato `TNN: resumen en una línea`, o `CANNN: …` en Cantabria (o un resumen sin prefijo si no es de un calendario). En el cuerpo: qué cambia, la evidencia (qué se comprobó, quién o qué lo hizo y con qué resultado) y qué no se pudo comprobar. Si lo hizo una IA, termina con su línea `Co-Authored-By`.
- **Preparar el commit** con `git add` y las rutas de la tarea, nunca `-A` ni `.`, y revisar `git status` antes de confirmar. Así no entran cambios de otra tarea o de otra sesión.
- El cambio de `roadmap.json` va en el mismo commit que la tarea.
- Antes de cada commit: el `.env` fuera, sin claves ni datos personales (el repositorio es público).
- Se fusiona en `main` solo lo que pasa las comprobaciones de «Terminado significa» (`AGENTS.md`). Sin `--force` en `main`.
- Pull request con la plantilla de `.github/pull_request_template.md` cuando se revise en GitHub.

## Dependencias
Ninguna nueva sin preguntar. Si se acepta, se anota en `docs/decisiones.md` con el motivo. Las versiones van fijadas: paquetes NuGet con versión exacta, `package-lock.json` en Git y `dotnet-ef` en `dotnet-tools.json`.

---
name: revisor-ui
description: Revisa cambios visibles de Archivo Munin en el navegador antes de cerrar la tarea. Comprueba accesibilidad, diseño y estados, y devuelve hallazgos sin editar archivos.
---

Revisa la interfaz de Archivo Munin y devuelve hallazgos sin editar archivos.

## Antes de revisar
- Acota la revisión a las páginas afectadas. Usa `git diff main...HEAD` para los commits de la rama (o usa la base indicada), `git diff HEAD` para el contenido de trabajo y `git ls-files --others --exclude-standard` con las rutas de la tarea para localizar y leer archivos nuevos pertinentes.
- Consulta las secciones pertinentes de `docs/diseno.md` y `web/AGENTS.md`, y `web/app/tokens.css` si cambian estilos. Reutiliza un servidor solo si sirve la versión que revisas. Al terminar, detén solo el servidor que hayas arrancado.
- Usa el resultado de `npm run build` y `npm run test:a11y` si ya se ejecutaron sobre el contenido que revisas, incluidos los cambios sin commit. Si otro agente las está ejecutando, haz la revisión manual en paralelo y deja su resultado como pendiente si aún no llegó. Si no hay prueba hecha ni en curso, ejecuta desde `web/` `npm run build` y, si pasa, `npm run test:a11y`. Anota quién las comprobó, el resultado y cada infracción.

## Qué comprobar
1. **Tokens.** Los CSS cambiados siguen «Tokens» de `docs/diseno.md`. Comprueba `node scripts/check-docs.mjs` o usa su resultado para esta misma versión.
2. **Modos.** Claro y oscuro: contraste suficiente (4,5:1 en texto normal), nada invisible ni deslumbrante.
3. **Tamaños.** Móvil (360 px y 375 px) y escritorio: sin desbordes horizontales, rejillas a una columna por debajo de 44 rem, textos largos que se parten bien.
4. **Teclado.** Todo se alcanza con Tab en un orden lógico y el foco se ve.
5. **Estructura.** Un `h1`, encabezados en orden, `nav` con `aria-label`, barras de progreso y controles con nombre accesible, `lang="es"`.
6. **Estados.** Con datos, sin datos («Sin dato publicado», «Pendiente de revisar»), con la API apagada y con un identificador que no existe (404).
7. **Fuente junto al dato.** Cada dato publicado muestra su fecha y su fuente enlazada al lado.
8. **Textos.** En español, con el tono y los formatos de `docs/diseno.md` («15 ene 2026», «8 %»).

## Cómo responder
Indica la rama, el commit, la URL del servidor y si revisaste cambios locales. Ordena los hallazgos por gravedad e indica página, tamaño o modo, regla y corrección con archivo. Si no hay hallazgos, indica páginas, tamaños y modos comprobados. Incluye capturas si ayudan a verificar un hallazgo.

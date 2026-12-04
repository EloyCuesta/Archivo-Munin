---
paths:
  - "web/app/**/*.tsx"
  - "web/app/**/*.ts"
  - "web/lib/**"
---
# Código de la web
- Antes de usar una API de Next.js, consulta su guía en `web/node_modules/next/dist/docs/`: esta versión cambia cosas respecto a las anteriores.
- Datos de la API con `apiUrl()` desde componentes de servidor. Lo que cambia en cada petición, tras `connection()` y dentro de `<Suspense>` con un texto de espera.
- Cada dato publicado se muestra con su fecha y su fuente enlazada al lado.
- Lo que falta se dice con los textos fijos: «Sin dato publicado», «Pendiente de revisar» o «Sin posición documentada». Nunca un hueco, un cero ni un dato inventado.
- Textos en español con el tono de `docs/diseno.md`; fechas e importes con `Intl` en `es-ES`.
- Un `h1` por página, encabezados en orden, `nav` con `aria-label` y nada que dependa solo del color.
- Estilos en CSS Modules con tokens (`.claude/rules/estilos.md`).
- Comprueba con `npm run lint`, `npm run typecheck`, `npm run build` y `npm run test:a11y`, y revisa en el navegador: móvil y escritorio, claro y oscuro.
- Detalle: `web/AGENTS.md` y `docs/diseno.md`.

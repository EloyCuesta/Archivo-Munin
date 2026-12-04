---
paths:
  - "web/app/**/*.{ts,tsx}"
  - "web/lib/**"
---
# Código de la web
- Antes de usar una API de Next.js, consulta su guía en `web/node_modules/next/dist/docs/`: esta versión cambia cosas respecto a las anteriores.
- Elige el patrón de «Datos» en `web/AGENTS.md`. Los listados y la búsqueda esperan a los datos antes de servir el HTML. Las fichas que deben devolver HTTP 404 resuelven el dato fuera de `<Suspense>`.
- Para cambios visibles, consulta `docs/diseno.md` y «Textos fijos para lo que falta» en `docs/fuentes-y-evidencias.md` cuando corresponda.

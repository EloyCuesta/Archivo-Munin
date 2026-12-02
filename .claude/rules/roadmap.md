---
paths:
  - "web/app/roadmap/roadmap.json"
  - "scripts/roadmap.mjs"
---
# Roadmap
- `roadmap.json` no se edita a mano: se cambia con `node scripts/roadmap.mjs start|complete|reopen TXX`, que valida el formato y pone la fecha.
- `complete` solo cuando el criterio de aceptación de la tarea se ha comprobado de verdad. Si falta algo, la tarea se queda en curso.
- El cambio del JSON va en el mismo commit que la tarea.
- Se mantienen las 25 tareas de la beta: no se añaden, quitan ni renombran. El trabajo que no es del calendario no toca el roadmap.
- Para probar porcentajes con otros estados, copia el JSON, prueba y restáuralo después comprobando que queda idéntico.
- Detalle: sección «Roadmap» de `AGENTS.md`.

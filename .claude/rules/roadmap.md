---
paths:
  - "web/app/roadmap/roadmap.json"
  - "web/app/roadmap/cantabria/roadmap.json"
  - "scripts/roadmap.mjs"
---
# Roadmap
- Los `roadmap.json` no se editan a mano: se cambian con `node scripts/roadmap.mjs start|complete|reopen ID`, que valida el formato y pone la fecha. El prefijo decide el roadmap: TXX es la beta y CANXX, el piloto de Cantabria.
- `complete` solo cuando el criterio de aceptación de la tarea se ha comprobado de verdad. Si falta algo, la tarea se queda en curso.
- El cambio del JSON va en el mismo commit que la tarea.
- Se mantienen las 25 tareas de la beta: no se añaden, quitan ni renombran. Las ampliaciones van en su propio roadmap, como el de Cantabria (`Calendario_Cantabria.md`). El trabajo que no es de un calendario no cambia el estado de ningún roadmap.
- Para probar porcentajes con otros estados, copia el JSON, prueba y restáuralo después comprobando que queda idéntico.
- Detalle: sección «Roadmap» de `AGENTS.md`.

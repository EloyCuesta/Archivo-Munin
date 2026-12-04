---
paths:
  - "web/app/roadmap/roadmap.json"
  - "web/app/roadmap/cantabria/roadmap.json"
  - "scripts/roadmap.mjs"
  - "scripts/roadmap.test.mjs"
  - "Calendario_Claude_Code_Transparencia.md"
  - "Calendario_Cantabria.md"
---
# Roadmap
- Usa `node scripts/roadmap.mjs next` para consultar qué retomar o planificar y `node scripts/roadmap.mjs show ID` para leer solo la tarea elegida. Ambos son de solo lectura.
- Los `roadmap.json` no se editan a mano: se cambian con `node scripts/roadmap.mjs start|complete|reopen ID`, que valida los dos planes y pone la fecha. El prefijo decide el roadmap: TXX es la beta y CANXX, el piloto de Cantabria.
- Las dependencias y el criterio de aceptación se editan en la fila de la tarea en su calendario: columnas «Depende de» (`—` o `T03 (lo que aporta), T04 (…)`) y «Se puede cerrar cuando». No se copian en el JSON.
- `show ID` antes de planificar. `start` y `complete` se niegan si falta una dependencia. `complete` se niega si la tarea está pendiente y no cambia nada si ya está terminada.
- `complete` solo cuando el criterio de aceptación de la tarea se ha comprobado de verdad. Si falta algo, la tarea se queda en curso.
- El cambio del JSON va en el mismo commit que la tarea.
- Se mantienen las 25 tareas de la beta: no se añaden, quitan ni renombran. Las ampliaciones van en su propio roadmap, como el de Cantabria (`Calendario_Cantabria.md`). El trabajo que no es de un calendario no cambia el estado de ningún roadmap.
- Las pruebas de `scripts/roadmap.test.mjs` trabajan en copias temporales (el script, los dos calendarios y los dos JSON) con un estado fijado por cada prueba. Si cambias una orden del script, añade o ajusta su caso. Para probar a mano, haz lo mismo: el script busca los archivos junto a sí mismo.
- Tras cambiar un calendario o el script: `node scripts/roadmap.mjs check` y `node --test scripts/roadmap.test.mjs`.
- Detalle: sección «Roadmap» de `AGENTS.md`.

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
- Usa `node scripts/roadmap.mjs next` para proponer qué retomar o planificar y `node scripts/roadmap.mjs show ID` para leer la ficha elegida. Ambos son de solo lectura.
- Cambia los estados con `node scripts/roadmap.mjs start|complete|reopen ID`. Sigue «Roadmap» en `AGENTS.md`.
- Edita «Entregable», «Depende de» (`—` o `T03 (lo que aporta), T04 (…)`), «Se puede cerrar cuando» y «Fuera de alcance» en el calendario. Conserva los 25 IDs de la beta.
- Si cambia una orden, ajusta su prueba en `scripts/roadmap.test.mjs`. Para probar mutaciones a mano, copia el script, los calendarios y los JSON a una carpeta temporal con la misma estructura.
- Tras cambiar un calendario o el script, ejecuta `node scripts/roadmap.mjs check` y `node --test scripts/roadmap.test.mjs`.
- Para otra comunidad, añade un plan con las mismas columnas, una página y su JSON en `web/app/roadmap/`, su registro en `scripts/roadmap.mjs` y su enlace en el selector de `web/app/roadmap/roadmap-view.tsx`.

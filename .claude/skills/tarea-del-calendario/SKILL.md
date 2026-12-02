---
name: tarea-del-calendario
description: Flujo completo para hacer una tarea del calendario de Archivo Munin (T01 a T24 de la beta y CAN01 a CAN12 del piloto de Cantabria) con calidad y siempre de la misma forma, desde la rama hasta la fusión. Úsala cuando la persona pida empezar, continuar o cerrar una tarea TXX o CANXX.
---

# Tarea del calendario

Sigue estos pasos en orden. Si uno falla, para, explica qué falla y no avances a un paso que dependa de él.

## 1. Situarte
- Lee la fila de la tarea en su calendario (`Calendario_Claude_Code_Transparencia.md` para las TXX, `Calendario_Cantabria.md` para las CANXX): qué pide («Qué pedir a Claude») y cuándo se puede cerrar («Se puede cerrar cuando»). Ese criterio de aceptación es lo que vas a comprobar al final.
- Comprueba en el roadmap (`node scripts/roadmap.mjs check` y `web/app/roadmap/roadmap.json`) que las tareas anteriores de las que depende están terminadas. Una CANXX depende de las tareas de su columna «Depende de», casi siempre de la beta. Si no lo están, díselo a la persona antes de seguir.
- Lee `AGENTS.md`, el AGENTS.md de cada zona que vas a tocar y los documentos de `docs/` que indique su tabla «Si vas a tocar… lee…». Si la tarea publica datos, lee siempre `docs/fuentes-y-evidencias.md`.
- Mira el estado de Git: sin cambios pendientes y `main` al día con la de GitHub (origin/main). Si hay cambios de otra persona o de otra sesión, no los toques: pregunta.

## 2. Empezar
```bash
git switch main && git pull --ff-only
git switch -c tNN-descripcion-corta      # canNN-descripcion-corta en Cantabria
node scripts/roadmap.mjs start TXX          # o CANXX
```

## 3. Plan
Describe el cambio en tres pasos como máximo y qué vas a comprobar. Haz el cambio más pequeño que cumpla el criterio de aceptación. Si la tarea pide una decisión que el calendario no fija (por ejemplo, una dependencia nueva o un criterio editorial), pregunta antes de implementarla.

## 4. Implementar
- Sigue las reglas de `AGENTS.md` y las de `.claude/rules/` que se cargan con cada archivo.
- Si cambias el modelo, usa la skill `nueva-migracion`.
- Datos de ejemplo: ficticios, con `IsDemo` y la palabra «demo» en el texto. Si faltan datos reales, muestra «Sin dato publicado» o «Pendiente de revisar».
- Actualiza la documentación que toque según la tabla «Mantener la documentación» de `AGENTS.md`, en el mismo cambio.

## 5. Comprobar
- **El criterio de aceptación, de verdad.** En el navegador, con la API o contra la base, según la tarea. Si pide probar estados (por ejemplo, un 404 o un borrador oculto), pruébalos todos.
- **Lo de «Terminado significa»:**
  ```bash
  dotnet build api/ArchivoMunin.slnx
  dotnet ef migrations has-pending-model-changes --project api/ArchivoMunin.Api
  cd web && npm run lint && npm run typecheck && npm run build && cd ..
  node scripts/roadmap.mjs check
  node scripts/check-docs.mjs
  ```
- **Si cambia algo visible:** escritorio y móvil, claro y oscuro. Puedes pedir la revisión al agente `revisor-ui`.
- **Si publica o muestra datos:** pide la revisión al agente `revisor-editorial`.
- **Revisión del código:** `/code-review` sobre el cambio. En T07 y en todo lo que toque permisos, también `/security-review`.
- Para los servidores, mira antes si ya hay uno en marcha (otra sesión puede tenerlo); al terminar, para los tuyos.

## 6. Cerrar
- Solo si todo lo anterior pasa: `node scripts/roadmap.mjs complete TXX` (o `CANXX`). Si falta una comprobación, la tarea se queda en curso y lo dices.
- Revisa lo que entra en el commit: sin `.env`, sin claves y sin datos personales (el repositorio es público).
- Resume a la persona qué cambió, qué comprobaste y cómo, qué fallos encontraste y qué no pudiste comprobar. Pregunta si hace el commit, lo fusiona en `main` y lo sube.

## 7. Commit y fusión (cuando la persona lo autorice)
```bash
git add -A
git commit        # "TXX: resumen"; cuerpo con qué cambia y qué se comprobó; línea Co-Authored-By
git switch main && git merge --ff-only tNN-descripcion-corta
git push origin main && git push -u origin tNN-descripcion-corta
```
Si `main` avanzó entretanto y no se puede fusionar con `--ff-only`, trae primero los cambios a la rama de la tarea y vuelve a comprobar.

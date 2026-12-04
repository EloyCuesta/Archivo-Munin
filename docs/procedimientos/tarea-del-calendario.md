# Tarea del calendario

El procedimiento común, para Claude Code y para Codex, de una tarea del calendario: TXX de la beta (`Calendario_Claude_Code_Transparencia.md`) o CANXX del piloto de Cantabria (`Calendario_Cantabria.md`). Lo cargan las skills `tarea-del-calendario` de `.claude/skills/` y `.agents/skills/`. Las órdenes («Planifica ID», «Implementa ID», «Continúa ID») y las reglas permanentes están en `AGENTS.md`. Si la persona da una orden de trabajo propia, esa orden define el encargo.

Sigue los pasos en orden. Si uno falla, para, explica qué falla y no avances a un paso que dependa de él.

| Orden | Pasos |
| --- | --- |
| Planifica ID | 1 y 2. No cambia archivos ni estados |
| Implementa ID | 1 a 6, y el 7 cuando la persona lo autorice |
| Continúa ID | 1 (con «Retomar») y desde la primera comprobación pendiente |

## 1. Situarte (solo lectura)
- Si la persona no indica ID, usa `node scripts/roadmap.mjs next` o añade el plan (`beta` o `cantabria`). Retoma antes de abrir otra tarea y no conviertas una recomendación en una orden de ejecución.
- `node scripts/roadmap.mjs show ID`: estado, dependencias con su estado, entregable, exclusiones y criterio de aceptación («Se puede cerrar cuando»). Ese criterio es lo que comprobarás al final. La fuente es la fila de la tarea en su calendario.
- Git: rama, `git status`, `git log --oneline -5` y el diff que afecte a la tarea. No toques los cambios de otra persona o de otra sesión. Si la copia tiene cambios de otra tarea, trabaja en un directorio aislado con `git worktree add`.
- Lee `AGENTS.md`, el AGENTS.md de cada zona que vas a tocar y lo que indique su tabla «Si vas a tocar… lee…». Lee las decisiones de `docs/decisiones.md` pertinentes, incluida D-01 si la tarea afecta a MySQL. Si la tarea publica datos, lee `docs/fuentes-y-evidencias.md`.
- **Retomar («Continúa ID»).** La tarea debe estar en curso. En su rama, revisa `git log main..HEAD`, `git status` y `git diff`. Mira también la evidencia ya registrada (commits, PR o el último resumen) y compárala con el plan y el criterio. Sigue desde la primera comprobación pendiente del paso 5 y rehaz las que dependan de código cambiado después.

## 2. Plan
Antes de abrir una rama o ejecutar `start`, presenta:
- **Tarea y alcance:** el ID, lo que entra y lo que queda fuera.
- **Dependencias:** las de `show`, con su estado. Si falta alguna, la tarea está bloqueada. Di qué falta y sigue solo con lo que no cambia estados ni archivos, como revisar el diseño o el código existente.
- **Pasos:** tres como máximo. Haz el cambio más pequeño que cumpla el criterio. Si no cabe en una sesión, conserva el ID y divide por entregas que se puedan probar; deja para la siguiente sesión las verificaciones pendientes, no otra tarea.
- **Prueba de aceptación:** concreta. Indica qué harás (navegador, API o base) y qué deberías ver.
- **Pruebas y recorrido:** incluye al menos el caso feliz y los casos negativos que diga la ficha. Para ahorrar contexto, comparte solo el ID, la ficha, los archivos concretos y las pruebas con cualquier revisor. No le pidas que explore todo el repositorio.
- **Decisiones:** resuelve las rutinarias con lo que ya hace el código. Pregunta antes si el cambio amplía el alcance, añade una dependencia o fija un criterio editorial que el calendario no fija.

«Planifica ID» termina aquí.

## 3. Empezar
```bash
git switch main && git pull --ff-only
git switch -c tNN-descripcion-corta      # canNN-descripcion-corta en Cantabria
node scripts/roadmap.mjs start ID        # se niega si falta una dependencia
```
Si `start` se niega, no edites el JSON: vuelve al plan con lo que falta.

## 4. Implementar
- Sigue las reglas de `AGENTS.md`, las del AGENTS.md de cada zona y, en Claude Code, las de `.claude/rules/`.
- Si cambias el modelo, sigue la skill `nueva-migracion` (`docs/procedimientos/nueva-migracion.md`) y prueba el esquema en el MySQL de desarrollo.
- Prueba con los datos de demo (`cargar-demo`). Los ejemplos nuevos son ficticios, llevan `IsDemo` y dicen «demo» en el texto. Si faltan datos reales, muestra «Sin dato publicado» o «Pendiente de revisar».
- Configuración: `.env.example` dice qué variables existen. El `.env` no se lee ni se muestra.
- Actualiza en el mismo cambio la documentación que indica la tabla «Mantener la documentación» de `AGENTS.md`.

## 5. Comprobar
Anota cada comprobación con quién o qué la hizo y su resultado (paso 6).
- **El criterio de aceptación, de verdad:** la prueba del plan, en el navegador, con la API o contra la base. Si pide probar estados, como un 404 o un borrador oculto, pruébalos todos.
- **«Terminado significa» y la integración continua:**
  ```bash
  dotnet build api/ArchivoMunin.slnx
  dotnet ef migrations has-pending-model-changes --project api/ArchivoMunin.Api
  cd web && npm run lint && npm run typecheck && npm run build && npm run test:a11y && cd ..
  node scripts/roadmap.mjs check
  node --test scripts/roadmap.test.mjs
  node scripts/check-docs.mjs
  ```
- **Si cambia algo visible:** aplica la lista «Qué comprobar» de `.claude/agents/revisor-ui.md`. En Claude Code, pide la revisión al agente `revisor-ui`. En Codex, recórrela tú.
- **Si publica o muestra datos:** aplica la lista de `.claude/agents/revisor-editorial.md`. En Claude Code, pide la revisión al agente `revisor-editorial`. En Codex, recórrela tú.
- **Revisión del código:** `/code-review` en Claude Code o `/review` en Codex. En T07 y en todo lo que toque permisos, añade una revisión de seguridad (`/security-review` en Claude Code).
- Antes de arrancar un servidor, mira si ya hay uno en marcha, porque otra sesión puede tenerlo. Al terminar, para los tuyos.

## 6. Cerrar
- Si todo pasa, ejecuta `node scripts/roadmap.mjs complete ID`. Se niega si la tarea no está en curso o le falta una dependencia. Si falta una comprobación, la tarea se queda en curso y dices cuál.
- **Evidencia.** Va en el cuerpo del commit y en la PR, con este formato:

  | Comprobación | Quién o qué | Resultado |
  | --- | --- | --- |
  | Criterio: un identificador inexistente da 404 | Claude Code, con `curl` contra `next start` | 404 |
  | `npm run build` | Codex en local, y la CI en la PR | Pasa |
  | Revisión editorial | Agente `revisor-editorial` | Sin hallazgos |

  «Quién o qué» puede ser la persona, el agente (Claude Code o Codex), un revisor, la CI o un comando concreto. Lo que no se pudo comprobar va aparte, con el motivo.
- Revisa lo que entra en el commit. No puede llevar el `.env`, claves, datos personales ni documentos que no se puedan redistribuir: el repositorio es público.
- Resume a la persona qué cambió, la evidencia, los fallos encontrados y lo pendiente. Pregunta si hace el commit, abre la PR, fusiona y sube los cambios.

## 7. Commit y fusión (cuando la persona lo autorice)
```bash
git add ruta/del/cambio otra/ruta web/app/roadmap/roadmap.json   # rutas explícitas; nunca -A ni .
git status                                                        # solo lo de la tarea
git commit        # "ID: resumen"; cuerpo con qué cambia y la evidencia; línea Co-Authored-By
git switch main && git merge --ff-only tNN-descripcion-corta
git push origin main && git push -u origin tNN-descripcion-corta
```
En Cantabria, el JSON es `web/app/roadmap/cantabria/roadmap.json`. Si se revisa en GitHub, la PR sigue `.github/pull_request_template.md`. Si `main` avanzó y no se puede fusionar con `--ff-only`, trae primero los cambios a la rama de la tarea y vuelve a comprobar.

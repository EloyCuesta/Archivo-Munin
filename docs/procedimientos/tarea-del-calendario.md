# Tarea del calendario

| Orden | Pasos |
| --- | --- |
| Planifica ID | 1 y 2, en solo lectura |
| Implementa ID | 1 a 6, y el 7 cuando la persona lo autorice |
| Continúa ID | 1 en la copia de la tarea y desde el primer paso pendiente |

La orden de la persona define el encargo. Si un paso falla, identifica el bloqueo y sigue con las comprobaciones independientes.

## 1. Situarte
- Si te preguntan qué sigue sin indicar un ID, usa `node scripts/roadmap.mjs next`, con `beta` o `cantabria` si la pregunta se limita a ese plan. Prioriza retomar una tarea en curso. Para empezar, espera una orden de implementación.
- Para «Continúa ID», localiza primero la rama y su copia de trabajo con `git worktree list` y `git branch --list`. Si la rama no está activa, recupérala en una copia limpia o aislada.
- Ejecuta `node scripts/roadmap.mjs show ID` y `git status --short --branch` en paralelo, desde la copia de la tarea al retomar. La ficha reúne estado, dependencias, entregable, exclusiones y aceptación. Consulta la fila del calendario solo si necesitas más contexto.
- Usa las lecturas por zona de `AGENTS.md` y las decisiones aplicables en `docs/decisiones.md`. Conserva los cambios ajenos.
- Para retomar, comprueba que la tarea esté en curso y sus dependencias terminadas. Revisa `git log main..HEAD` y los cambios locales. Contrasta el plan con la evidencia de commits, PR o último resumen. Retoma el primer paso pendiente y repite las verificaciones afectadas por cambios posteriores.

## 2. Plan
Antes de abrir la rama o ejecutar `start`, presenta el ID, el entregable y las exclusiones, las dependencias con su estado, hasta tres pasos y la prueba de aceptación con su resultado esperado. Si una dependencia sigue pendiente o en curso, explica cuál y limita el trabajo a solo lectura.

Si la tarea requiere varias sesiones, conserva el ID y divide el trabajo en entregas que se puedan probar. Registra las verificaciones pendientes al terminar cada sesión.

Aplica las convenciones del código. Pregunta si hay que ampliar el alcance, añadir una dependencia o fijar un criterio editorial que el calendario deja abierto.

«Planifica ID» termina aquí. Para «Implementa ID», pasa al paso 3 si la tarea está pendiente y puede empezar. Si ya está en curso, recupera su rama con el flujo de «Continúa ID». Si ya terminó, informa del estado.

## 3. Empezar

Usa estos comandos desde una copia limpia donde puedas cambiar a `main`.

```bash
git switch main && git pull --ff-only
git switch -c tNN-descripcion-corta      # canNN-descripcion-corta en Cantabria
node scripts/roadmap.mjs start ID        # se niega si falta una dependencia
```

Si la copia tiene cambios ajenos o `main` está en otro worktree, prepara la rama en una carpeta libre con `git fetch origin main` y `git worktree add -b tNN-descripcion-corta RUTA_AISLADA FETCH_HEAD`. Ejecuta `start ID` desde la raíz de esa carpeta. Usa el prefijo `canNN` para Cantabria.

En Claude Code, abre la sesión en ese worktree o mueve la sesión con `/cd` para cargar sus reglas por ruta. [Documentación de Claude Code](https://code.claude.com/docs/en/memory#path-specific-rules)

Si `start` se niega, vuelve al plan con lo que falta. El estado lo cambia el script.

## 4. Implementar
- Para cambios de esquema sigue `nueva-migracion` (`docs/procedimientos/nueva-migracion.md`). En pruebas con datos usa `cargar-demo` y aplica `docs/fuentes-y-evidencias.md` a los ejemplos y a los datos que faltan.
- Consulta las variables en `.env.example`. Actualiza en el mismo cambio la documentación que indica `AGENTS.md`.

## 5. Comprobar
- Ejecuta la prueba de aceptación en navegador, API o base. Incluye el caso esperado y los negativos de la ficha. Antes de arrancar un servidor, comprueba si otra sesión ya lo usa. Al terminar, para los servidores que hayas iniciado.
- Ejecuta las comprobaciones de cierre de `docs/verificacion.md`. Reutiliza el resultado de cada prueba sobre la misma revisión si los archivos de los que depende siguen iguales.
- Pasa a cada revisor el ID, la ficha, los archivos concretos y las pruebas del cambio.
- Si cambia algo visible, aplica `.claude/agents/revisor-ui.md`. En Claude Code, pide la revisión a `revisor-ui` y pásale el resultado y quién ejecutó el build web y axe, o indica que ya los estás ejecutando.
- Si publica o muestra datos, o cambia textos visibles, aplica `.claude/agents/revisor-editorial.md`. En Claude Code, pide la revisión a `revisor-editorial`. En Codex, aplica directamente las listas de los revisores que correspondan.
- Revisa el código antes de cerrar. En T07 y en cualquier cambio de permisos, añade la revisión de seguridad. En Claude Code, usa `/code-review` y `/security-review` respectivamente. En Codex, usa `/review` para la revisión de código.

## 6. Cerrar
- Ejecuta `node scripts/roadmap.mjs complete ID` cuando hayan pasado la aceptación y las comprobaciones de cierre, y estén resueltos los hallazgos de las revisiones aplicables. Si queda algo pendiente, deja la tarea en curso e indica qué falta.
- Para el resumen, el commit y la PR, registra cada comprobación, quién o qué la hizo y su resultado. Usa una tabla si hay varias:

  | Comprobación | Quién o qué | Resultado |
  | --- | --- | --- |
  | Criterio: un identificador inexistente da 404 | Claude Code, con `curl` contra `next start` | 404 |
  | `npm run build` | Codex en local | Pasa |

- Resume los cambios, la evidencia, los fallos y lo pendiente con su motivo. Pasa al paso 7 con la autorización que corresponda.

## 7. Commit y fusión (cuando la persona lo autorice)
```bash
git add ruta/del/cambio otra/ruta web/app/roadmap/roadmap.json   # rutas explícitas; nunca -A ni .
git status                                                        # solo lo de la tarea
git commit        # "ID: resumen"; cuerpo con qué cambia y la evidencia; línea Co-Authored-By
```
Para una tarea de Cantabria, sustituye la ruta del JSON del ejemplo por `web/app/roadmap/cantabria/roadmap.json`. Antes del commit, revisa que el diff preparado cumpla las reglas del repositorio público de `AGENTS.md`.

La PR sigue `.github/pull_request_template.md`. Para una fusión local autorizada, usa `git merge --ff-only` desde `main`. Si `main` avanzó, actualiza la rama de la tarea y vuelve a comprobar. Sube únicamente las ramas autorizadas.

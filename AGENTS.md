# Archivo Munin — Guía para agentes

## Qué es
Una web pública de transparencia política: declaraciones, votos, retribuciones y bienes declarados de cargos públicos, cada dato enlazado a su fuente oficial. La beta cubre una legislatura del Congreso con una muestra revisada de perfiles. El plan está en `Calendario_Claude_Code_Transparencia.md` y el avance, en `/roadmap`. La ampliación a Cantabria tiene su plan en `Calendario_Cantabria.md` y su avance en `/roadmap/cantabria`. Lo que hace la web para las personas, y cómo arrancarla, está en `README.md`.

## Antes de tocar nada
1. Este archivo.
2. `docs/convenciones.md`: cómo se escribe el código, las ramas y los commits.
3. `docs/fuentes-y-evidencias.md`: qué se publica y cómo. Es el núcleo del proyecto.
4. El AGENTS.md de la zona que vas a tocar y lo que indica la tabla de abajo.
5. Si no te han dado un ID, usa `node scripts/roadmap.mjs next` para proponer uno, no para empezarlo. Luego revisa el estado de Git y el de la tarea (`node scripts/roadmap.mjs show ID`, o `check` para los dos planes).

Para una tarea del calendario (TXX de la beta o CANXX de Cantabria), sigue la skill `tarea-del-calendario`. Su procedimiento, común para Claude Code y Codex, está en `docs/procedimientos/tarea-del-calendario.md`.

## Órdenes de trabajo
| La persona dice | Qué se hace |
| --- | --- |
| «Planifica ID» | Una revisión de solo lectura. Devuelve el plan: alcance, dependencias con su estado, hasta tres pasos y la prueba de aceptación. No cambia archivos ni estados. |
| «Implementa ID» | Primero el plan. Con las dependencias terminadas, solo esa tarea: `start ID` al empezar y `complete ID` cuando la aceptación está comprobada. Si falta una verificación, la tarea sigue en curso y se dice cuál falta. |
| «Continúa ID» | Recupera lo hecho en la rama de la tarea y retoma desde la primera verificación pendiente. |

Una orden de trabajo de la persona define el encargo de la sesión. Si hay un bloqueo, se dice qué requisito falta y se siguen las comprobaciones que se puedan hacer. Las decisiones rutinarias se resuelven con lo que ya hace el código. Se pregunta cuando el cambio amplía el alcance o requiere una dependencia nueva.

## Mapa del repositorio
```
api/                 la API: ASP.NET Core 10 + EF Core sobre MySQL (api/AGENTS.md)
  ArchivoMunin.Api/
    Model/           las entidades
    Migrations/      el esquema, solo con migraciones de EF Core
web/                 la web: Next.js 16 (App Router) + TypeScript (web/AGENTS.md)
  app/               rutas, estilos y tokens de diseño
  app/roadmap/       los roadmaps: la vista compartida y un JSON por plan (cantabria/)
  lib/               código compartido de la web
  e2e/               las pruebas de accesibilidad con Playwright y axe
scripts/             roadmap.mjs, check-docs.mjs y el SQL para crear la base local
docs/                lo transversal: arquitectura, datos, fuentes, diseño, convenciones, glosario y decisiones
  procedimientos/    los pasos de cada skill, comunes para Claude Code y Codex
.claude/             Claude Code: permisos, reglas por tipo de archivo, skills y agentes revisores
.agents/skills/      Codex: las mismas skills que .claude/skills/
.github/             integración continua y plantilla de pull request
```

## Si vas a tocar… lee…
| Si vas a tocar… | Lee |
| --- | --- |
| `api/` | `api/AGENTS.md` y `docs/arquitectura.md` |
| el modelo o las migraciones | `api/AGENTS.md`, `docs/modelo-de-datos.md` y la skill `nueva-migracion` |
| datos que se publican (citas, votos, importes, bienes) | `docs/fuentes-y-evidencias.md` y `docs/glosario.md` |
| `web/` | `web/AGENTS.md` y la documentación de Next.js que indica |
| estilos o componentes visibles | `docs/diseno.md` y `web/app/tokens.css` |
| `web/app/roadmap/`, `scripts/roadmap.mjs` o las columnas de tareas de un calendario | la sección «Roadmap» de este archivo |
| `docs/`, un AGENTS.md, `.claude/` o `.agents/` | la sección «Mantener la documentación» de este archivo |

## Reglas que no se rompen
Estas aplican a ambos calendarios:

- Trabaja en una tarea del calendario cada vez. Respeta los cambios previos del repositorio y ejecuta una comprobación al terminar.
- Si ya existe el roadmap, marca la tarea en curso al empezarla. Márcala como terminada con `node scripts/roadmap.mjs complete TXX` después de que supere su criterio de aceptación. Guarda el JSON en el mismo cambio.
- La API conserva el origen de cada dato publicado. Guarda URL, fecha del hecho, fecha de consulta y referencia a página, minuto o sección cuando exista.
- Distingue partido, coalición, grupo parlamentario, persona y cargo. Respeta los periodos en fichas y filtros.
- Trata el programa de un partido, una cita personal y un voto como evidencias distintas. Vincula los resúmenes a sus fuentes.
- Los datos económicos muestran concepto, periodo y naturaleza de la cifra. Cuando falta un importe, conserva la ausencia del dato.
- El panel trabaja con borradores revisables y registra correcciones. Toda modificación exige autorización de la API.
- Usa ejemplos identificados como ficticios. Mantén fuera de Git las credenciales y los documentos que no deban redistribuirse.

Y las de este repositorio:

- **Base de datos.** Usa MySQL como en los calendarios y el README. El esquema cambia solo con migraciones nuevas; una migración que ya está en `main` no se edita (`docs/decisiones.md`).
- **Credenciales.** El `.env` de la raíz no se lee, no se muestra y no se sube (`.claude/settings.json` lo bloquea). Para saber qué carga la API, mira su registro de arranque: lista los nombres de las variables, nunca sus valores.
- **Repositorio público.** Antes de cada commit, revisa que no haya claves, datos personales ni documentos que no se puedan redistribuir.
- **Datos de demostración.** Son ficticios, llevan `IsDemo` y lo dicen en su texto. Se cargan con `cargar-demo`, nunca desde una migración.
- **Dependencias.** Ninguna nueva sin preguntar. Si se acepta, anótala en `docs/decisiones.md`.
- **Orden de las tareas.** Una tarea se empieza y se cierra solo con sus dependencias terminadas. `start` y `complete` lo comprueban y no se fuerzan editando el JSON.
- **Evidencia.** Cada comprobación se registra con quién o qué la hizo (la persona, Claude Code, Codex, un revisor, la CI) y su resultado, en el commit y en la PR.
- **Git.** Los cambios se preparan con `git add` y rutas explícitas, nunca `-A` ni `.`. El commit, la PR, la fusión y la subida se hacen solo cuando la persona lo autoriza.
- **Mismo criterio para todos.** Los criterios de selección, revisión y presentación son los mismos para todos los partidos y grupos.

## Comandos
```bash
dotnet tool restore                                  # una vez: instala dotnet-ef
dotnet build api/ArchivoMunin.slnx                   # compila la API
dotnet run --project api/ArchivoMunin.Api            # API en http://localhost:5080
dotnet run --project api/ArchivoMunin.Api -- cargar-demo   # migraciones + datos de demo (repetible)
dotnet ef migrations has-pending-model-changes --project api/ArchivoMunin.Api   # ¿falta una migración?
cd web && npm run dev                                # web en http://localhost:3000
cd web && npm run lint && npm run typecheck && npm run build
cd web && npm run test:a11y                         # accesibilidad con axe, tras el build (D-21)
node scripts/roadmap.mjs next beta                    # recomienda una tarea sin cambiar nada
node scripts/roadmap.mjs show T04                    # ficha de la tarea: alcance, bloqueos y cierre
node scripts/roadmap.mjs check                       # valida los dos planes y sus JSON
node --test scripts/roadmap.test.mjs                 # pruebas del script del roadmap, en copias temporales
node scripts/check-docs.mjs                          # valida la documentación para agentes
```

## Roadmap
Hay un roadmap por plan, cada uno con su JSON y su vista:

| Roadmap | Plan | Estado | Vista |
| --- | --- | --- | --- |
| Beta del Congreso: 25 tareas TXX | `Calendario_Claude_Code_Transparencia.md` | `web/app/roadmap/roadmap.json` | `/roadmap` |
| Piloto de Cantabria: 12 tareas CANXX | `Calendario_Cantabria.md` | `web/app/roadmap/cantabria/roadmap.json` | `/roadmap/cantabria` |

Cada dato tiene una sola fuente:

| Dato | Dónde | Cómo cambia |
| --- | --- | --- |
| Estado y fecha de cierre | el JSON del roadmap | solo con el script |
| Dependencias | la columna «Depende de» de la fila de la tarea en su calendario | a mano. Cada dependencia lleva entre paréntesis lo que aporta; una CANXX puede depender de una TXX |
| Entregable, criterio de aceptación y exclusiones | columnas «Entregable», «Se puede cerrar cuando» y «Fuera de alcance» | a mano |

El script se usa desde la raíz. El prefijo del identificador decide qué JSON cambia:

```bash
node scripts/roadmap.mjs next           # recomendación y tareas disponibles en cada plan, solo lectura
node scripts/roadmap.mjs next cantabria # limita la consulta a un plan (beta o cantabria)
node scripts/roadmap.mjs show TXX       # estado, entregable, dependencias, exclusiones y criterio de aceptación
node scripts/roadmap.mjs start TXX      # al empezar; se niega si falta una dependencia
node scripts/roadmap.mjs complete TXX   # con el criterio comprobado; se niega si no está en curso o falta una dependencia
node scripts/roadmap.mjs reopen TXX     # si deja de cumplirlo; avisa de las tareas que dependen de ella
node scripts/roadmap.mjs check          # avance, mismos IDs y semanas en calendario y JSON, dependencias que existen y sin ciclos
```

`complete` sobre una tarea ya terminada no cambia nada. `check` avisa, sin fallar, de una tarea empezada o terminada con una dependencia sin terminar, lo que pasa tras un `reopen`. Si falta alguna comprobación, la tarea se queda en curso y se dice qué falta.

Las 25 tareas miden esta beta; las ampliaciones van en su propio roadmap, como el de Cantabria. Otra comunidad necesitaría:
- su plan, con las mismas columnas;
- su carpeta en `web/app/roadmap/`, con el JSON y la página;
- su entrada, con su calendario, en `scripts/roadmap.mjs`;
- su enlace en el selector de `web/app/roadmap/roadmap-view.tsx`.

El trabajo que no es una tarea de un calendario (como esta estructura de documentación) va en su propia rama y no cambia el estado de ningún roadmap.

## Terminado significa
- El criterio de aceptación de la tarea se ha comprobado de verdad (navegador, API o base), no solo compilado.
- Pasan `dotnet build`, `npm run lint`, `npm run typecheck`, `npm run build`, `npm run test:a11y`, `node scripts/roadmap.mjs check`, `node --test scripts/roadmap.test.mjs` y `node scripts/check-docs.mjs`. Es lo mismo que comprueba la integración continua (`.github/workflows/ci.yml`).
- `dotnet ef migrations has-pending-model-changes` no encuentra cambios sin migración.
- La documentación afectada está al día (tabla de abajo).
- Un resumen de lo que ha cambiado, lo comprobado (con quién o qué lo hizo), los fallos encontrados y lo que no se ha podido comprobar.

## Mantener la documentación
- Cada explicación vive en un solo sitio; los demás enlazan.
- Las rutas entre comillas invertidas deben existir: `scripts/check-docs.mjs` lo comprueba. Si citas algo que aún no existe, escríbelo sin comillas invertidas.
- Junto a cada AGENTS.md va un CLAUDE.md que solo contiene `@AGENTS.md`, para que Claude Code lo cargue. No lo borres por parecer duplicado.
- Cada skill tiene su procedimiento en `docs/procedimientos/` y dos SKILL.md breves e iguales que lo enlazan: uno en `.claude/skills/` para Claude Code y otro en `.agents/skills/` para Codex. Los pasos se cambian en el procedimiento. `scripts/check-docs.mjs` comprueba que estén los dos y que sean iguales.
- Las listas de los revisores (`.claude/agents/`) también sirven en Codex: el procedimiento indica cuándo aplicarlas.

| Si cambias… | Actualiza |
| --- | --- |
| una ruta de la API, un cuerpo o un error | `docs/api.md`, la tabla «Rutas» de `api/AGENTS.md` y el cliente en `web/lib/` |
| una tabla, una columna o una migración | `docs/modelo-de-datos.md` |
| qué se publica o cómo se cita | `docs/fuentes-y-evidencias.md` |
| un término | `docs/glosario.md` |
| colores, tipografía, espacios o componentes | `web/app/tokens.css` y `docs/diseno.md` |
| una decisión de diseño o una dependencia | `docs/decisiones.md` |
| las capas o la comunicación entre web y API | `docs/arquitectura.md` |
| cómo se arranca o qué ve la persona | `README.md` |
| las dependencias o el criterio de una tarea | la fila de la tarea en su calendario, y `node scripts/roadmap.mjs check` |
| una orden o una opción de `scripts/roadmap.mjs` | su caso en `scripts/roadmap.test.mjs`, la sección «Roadmap» de este archivo, `README.md`, `.claude/rules/roadmap.md` y el procedimiento `tarea-del-calendario` |
| los pasos de una skill | su procedimiento en `docs/procedimientos/` |
| una zona nueva | su AGENTS.md y su CLAUDE.md, el mapa y la tabla «Si vas a tocar… lee…» |

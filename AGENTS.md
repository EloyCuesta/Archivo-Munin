# Archivo Munin — Guía para agentes

Munin empieza en Cantabria para que cualquiera pueda seguir el dinero y comprobar vínculos y actividad pública. Distingue financiación de partidos, pagos personales y relaciones sin pago acreditado. Lee [propósito y cobertura](README.md) antes de prometer datos o funciones.

Elige solo la ayuda necesaria del [equipo de cinco agentes](docs/equipo.md). Una revisión o un plan no autorizan cambios. Para una consulta sencilla basta responder directamente.

## Antes de cambiar archivos

Comprueba `git status --short --branch` y respeta los cambios previos. Consulta la guía de la zona y los apartados de [convenciones](docs/convenciones.md) que afecten al encargo. Busca en los directorios pertinentes con `rg` o usa `git grep` para limitarte a archivos versionados.

| Si vas a tocar… | Lee |
| --- | --- |
| `api/` | [Guía de la API](api/AGENTS.md). Para cambios entre capas, [arquitectura](docs/arquitectura.md). |
| Modelo o migraciones | Skill `integrar-datos` y [modelo de datos](docs/modelo-de-datos.md). |
| `web/` | [Guía web](web/AGENTS.md) y la guía de Next.js pertinente que indica. |
| Estilos o componentes visibles | Skill `evaluar-consulta`, [Diseño](docs/diseno.md) y `web/app/tokens.css`. |
| Datos publicables o su presentación | Skill `documentar-actividad`, [Fuentes y evidencias](docs/fuentes-y-evidencias.md) y [glosario](docs/glosario.md). |
| `datos/`, el importador o un lote oficial | [Importación de diputados](docs/importacion.md), [catálogo de municipios](docs/municipios.md), [instituciones](docs/instituciones.md) y [fuentes y evidencias](docs/fuentes-y-evidencias.md). |
| Roadmap, script o calendarios | [Roadmap](#roadmap). |
| Documentación o configuración de agentes | [Mantener la documentación](#mantener-la-documentación). |

## Órdenes de trabajo

Para TXX o CANXX, usa `acotar-entrega` y lee la ficha con `node scripts/roadmap.mjs show ID`. Si te preguntan qué sigue en el calendario, usa `node scripts/roadmap.mjs next` para proponer qué retomar o planificar. Empezar requiere una orden de trabajo.

- **«Planifica ID».** Solo lectura. Devuelve alcance, dependencias con su estado, hasta tres pasos y prueba de aceptación.
- **«Implementa ID».** Presenta el plan antes de abrir la rama o ejecutar `start`. Con las dependencias terminadas, trabaja solo en esa tarea.
- **«Continúa ID».** Recupera el trabajo en la rama de la tarea y retoma desde la primera verificación pendiente.

Resuelve las decisiones rutinarias con lo que ya hace el código. Pregunta si hay que ampliar el alcance o añadir una dependencia. Si hay un bloqueo, indica el requisito que falta y avanza con lo que puedas comprobar.

## Reglas que no se rompen

- **Credenciales.** Mantén el `.env` de la raíz fuera de lecturas, salidas y Git. Para diagnosticar la configuración, usa el registro de arranque de la API, que enumera nombres de variables. Antes de cada commit, revisa claves, datos personales y permisos de redistribución.
- **Git.** Prepara cambios con `git add` y rutas explícitas. Commit, PR, fusión y subida requieren autorización.
- **MySQL.** Usa MySQL como en los calendarios y el README. Cambia el esquema con migraciones nuevas y conserva las ya fusionadas en `main`.
- **Datos.** Conserva URL oficial, fecha del hecho, fecha de consulta y referencia cuando exista. Distingue partido, coalición, grupo, persona y cargo por periodo. Programa, cita y voto son evidencias distintas. Vincula cada resumen a sus evidencias y aplica el mismo criterio a todos los partidos y grupos.
- **Importes.** Muestra concepto, periodo y naturaleza de la cifra. Conserva los importes ausentes.
- **Panel.** Usa borradores revisables, registra correcciones y exige autorización en la API para cada escritura.
- **Demo.** Usa datos ficticios identificados en el texto y con `IsDemo`. Cárgalos mediante `cargar-demo`.
- **Dependencias.** Reutiliza las existentes. Si se autoriza una nueva, deja el motivo en [decisiones](docs/decisiones.md).

## Roadmap

La beta tiene 25 tareas en [el calendario del Congreso](Calendario_Claude_Code_Transparencia.md), con avance en `/roadmap`. El piloto tiene 12 tareas en [el calendario de Cantabria](Calendario_Cantabria.md), con avance en `/roadmap/cantabria`. Cada calendario define el entregable, las exclusiones, las dependencias y la aceptación. Los JSON en `web/app/roadmap/` guardan estado y fecha de cierre.

Actualiza los JSON solo con `scripts/roadmap.mjs`. Usa `start ID` al empezar y `complete ID` al cerrar, ambos con las dependencias terminadas. Guarda el JSON en el mismo cambio y deja la tarea en curso si falta alguna comprobación. El trabajo fuera del calendario va en su propia rama y conserva el estado de ambos planes. Usa `node scripts/roadmap.mjs check` para validar los dos planes y consulta la [regla del roadmap](.claude/rules/roadmap.md) para cambios en el script, las columnas o la estructura de los planes.

## Terminado significa

Si cambia la experiencia, aplica `evaluar-consulta`. Si cambia lo que se afirma, contrasta cada dato con `documentar-actividad`. Comprueba la aceptación en el navegador, la API o la base, según corresponda. Ejecuta las [comprobaciones de cierre](docs/verificacion.md#al-cerrar), actualiza la documentación afectada y resume cambios, resultados y comprobaciones pendientes. Indica quién o qué hizo cada comprobación y deja la evidencia en el commit y en la PR.

## Mantener la documentación

- Cada explicación vive en un sitio y los demás enlazan. Respeta las rutas que valida `scripts/check-docs.mjs`. Escribe las rutas futuras sin comillas invertidas.
- Cada AGENTS.md lleva un CLAUDE.md con solo `@AGENTS.md`. Cada skill lleva dos SKILL.md breves e iguales en `.claude/skills/` y `.agents/skills/`, con un procedimiento común en `docs/procedimientos/`.
- Mantén los cinco agentes y las skills según [el equipo](docs/equipo.md#mantener-la-paridad). Revisa los originales y ejecuta `node scripts/check-docs.mjs --sync` para regenerar sus copias.

| Si cambias… | Actualiza |
| --- | --- |
| Ruta, cuerpo o error de la API | `docs/api.md`, rutas de `api/AGENTS.md` y cliente en `web/lib/` |
| Tabla, columna o migración | `docs/modelo-de-datos.md` |
| Qué se publica, cómo se cita o un término | `docs/fuentes-y-evidencias.md` o `docs/glosario.md`, según el cambio |
| Formato de un lote, columnas leídas o comando de importación | `docs/importacion.md` y, si cambia la muestra, `datos/congreso/xv/muestra/LEEME.md` |
| Colores, tipografía, espacios o componentes | `web/app/tokens.css` y `docs/diseno.md` |
| Decisión o dependencia | `docs/decisiones.md` |
| Capas o comunicación web y API | `docs/arquitectura.md` |
| Arranque o experiencia pública | `README.md` |
| Dependencias o aceptación de una tarea | Fila del calendario y comprobación con `node scripts/roadmap.mjs check` |
| Orden u opción del script del roadmap | `scripts/roadmap.test.mjs`, «Roadmap» de este archivo, `README.md`, `.claude/rules/roadmap.md` y procedimiento `acotar-entrega` |
| Pasos de una skill | Su procedimiento en `docs/procedimientos/` |
| Una zona nueva | Sus guías, el mapa del `README.md` y la tabla de lecturas |

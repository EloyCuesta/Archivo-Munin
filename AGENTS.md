# Archivo Munin — Guía para agentes

## Qué es
Una web pública de transparencia política: declaraciones, votos, retribuciones y bienes declarados de cargos públicos, cada dato enlazado a su fuente oficial. La beta cubre una legislatura del Congreso con una muestra revisada de perfiles. El plan está en `Calendario_Claude_Code_Transparencia.md` y el avance, en `/roadmap`. La ampliación a Cantabria tiene su plan en `Calendario_Cantabria.md` y su avance en `/roadmap/cantabria`. Lo que hace la web para las personas, y cómo arrancarla, está en `README.md`.

## Antes de tocar nada
1. Este archivo.
2. `docs/convenciones.md`: cómo se escribe el código, las ramas y los commits.
3. `docs/fuentes-y-evidencias.md`: qué se publica y cómo. Es el núcleo del proyecto.
4. El AGENTS.md de la zona que vas a tocar y lo que indica la tabla de abajo.
5. El estado de Git y del roadmap (`node scripts/roadmap.mjs check`).

Para una tarea del calendario (TXX de la beta o CANXX de Cantabria), sigue la skill `tarea-del-calendario` (`.claude/skills/tarea-del-calendario/SKILL.md`).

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
scripts/             roadmap.mjs, check-docs.mjs y el SQL para crear la base local
docs/                lo transversal: arquitectura, datos, fuentes, diseño, convenciones, glosario y decisiones
.claude/             permisos, reglas por tipo de archivo, skills y agentes revisores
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
| `web/app/roadmap/` o `scripts/roadmap.mjs` | la sección «Roadmap» de este archivo |
| `docs/`, un AGENTS.md o `.claude/` | la sección «Mantener la documentación» de este archivo |

## Reglas que no se rompen
Estas son las del calendario, tal cual:

- Trabaja en una tarea del calendario cada vez. Respeta los cambios previos del repositorio y ejecuta una comprobación al terminar.
- Si ya existe el roadmap, marca la tarea en curso al empezarla. Márcala como terminada con `node scripts/roadmap.mjs complete TXX` después de que supere su criterio de aceptación. Guarda el JSON en el mismo cambio.
- La API conserva el origen de cada dato publicado. Guarda URL, fecha del hecho, fecha de consulta y referencia a página, minuto o sección cuando exista.
- Distingue partido, coalición, grupo parlamentario, persona y cargo. Respeta los periodos en fichas y filtros.
- Trata el programa de un partido, una cita personal y un voto como evidencias distintas. Vincula los resúmenes a sus fuentes.
- Los datos económicos muestran concepto, periodo y naturaleza de la cifra. Cuando falta un importe, conserva la ausencia del dato.
- El panel trabaja con borradores revisables y registra correcciones. Toda modificación exige autorización de la API.
- Usa ejemplos identificados como ficticios. Mantén fuera de Git las credenciales y los documentos que no deban redistribuirse.

Y las de este repositorio:

- **Base de datos.** Es MySQL, no PostgreSQL como propone el calendario: donde diga PostgreSQL (por ejemplo, la búsqueda de T06), aplícalo a MySQL. El esquema cambia solo con migraciones nuevas; una migración que ya está en `main` no se edita (`docs/decisiones.md`).
- **Credenciales.** El `.env` de la raíz no se lee, no se muestra y no se sube (`.claude/settings.json` lo bloquea). Para saber qué carga la API, mira su registro de arranque: lista los nombres de las variables, nunca sus valores.
- **Repositorio público.** Antes de cada commit, revisa que no haya claves, datos personales ni documentos que no se puedan redistribuir.
- **Datos de demostración.** Son ficticios, llevan `IsDemo` y lo dicen en su texto. Se cargan con `cargar-demo`, nunca desde una migración.
- **Dependencias.** Ninguna nueva sin preguntar. Si se acepta, anótala en `docs/decisiones.md`.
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
node scripts/roadmap.mjs check                       # valida el roadmap
node scripts/check-docs.mjs                          # valida la documentación para agentes
```

## Roadmap
Hay un roadmap por plan, cada uno con su JSON y su vista:

| Roadmap | Plan | Estado | Vista |
| --- | --- | --- | --- |
| Beta del Congreso: 25 tareas TXX | `Calendario_Claude_Code_Transparencia.md` | `web/app/roadmap/roadmap.json` | `/roadmap` |
| Piloto de Cantabria: 12 tareas CANXX | `Calendario_Cantabria.md` | `web/app/roadmap/cantabria/roadmap.json` | `/roadmap/cantabria` |

Se cambian solo con el script, desde la raíz. El prefijo del identificador decide qué JSON cambia:

```bash
node scripts/roadmap.mjs start TXX      # al empezar una tarea
node scripts/roadmap.mjs complete TXX   # cuando supera su criterio de aceptación
node scripts/roadmap.mjs reopen TXX     # si deja de cumplirlo
```

Si falta alguna comprobación, la tarea se queda en curso y se dice qué falta. Las 25 tareas miden esta beta; las ampliaciones van en su propio roadmap, como el de Cantabria. Otra comunidad necesitaría su plan, su carpeta en `web/app/roadmap/` con el JSON y la página, su entrada en `scripts/roadmap.mjs` y su enlace en el selector de `web/app/roadmap/roadmap-view.tsx`. El trabajo que no es una tarea de un calendario (como esta estructura de documentación) va en su propia rama y no cambia el estado de ningún roadmap.

## Terminado significa
- El criterio de aceptación de la tarea se ha comprobado de verdad (navegador, API o base), no solo compilado.
- Pasan `dotnet build`, `npm run lint`, `npm run typecheck`, `npm run build`, `node scripts/roadmap.mjs check` y `node scripts/check-docs.mjs`. Es lo mismo que comprueba la integración continua (`.github/workflows/ci.yml`).
- `dotnet ef migrations has-pending-model-changes` no encuentra cambios sin migración.
- La documentación afectada está al día (tabla de abajo).
- Un resumen de lo que ha cambiado, lo comprobado, los fallos encontrados y lo que no se ha podido comprobar.

## Mantener la documentación
- Cada explicación vive en un solo sitio; los demás enlazan.
- Las rutas entre comillas invertidas deben existir: `scripts/check-docs.mjs` lo comprueba. Si citas algo que aún no existe, escríbelo sin comillas invertidas.
- Junto a cada AGENTS.md va un CLAUDE.md que solo contiene `@AGENTS.md`, para que Claude Code lo cargue. No lo borres por parecer duplicado.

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
| una zona nueva | su AGENTS.md y su CLAUDE.md, el mapa y la tabla «Si vas a tocar… lee…» |

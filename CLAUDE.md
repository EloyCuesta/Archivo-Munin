# Web de transparencia política

- Trabaja en una tarea del calendario cada vez. Respeta los cambios previos
  del repositorio y ejecuta una comprobación al terminar.
- Si ya existe el roadmap, marca la tarea en curso al empezarla. Márcala
  como terminada con `node scripts/roadmap.mjs complete TXX` después de que
  supere su criterio de aceptación. Guarda el JSON en el mismo cambio.
- La API conserva el origen de cada dato publicado. Guarda URL, fecha del
  hecho, fecha de consulta y referencia a página, minuto o sección cuando exista.
- Distingue partido, coalición, grupo parlamentario, persona y cargo.
  Respeta los periodos en fichas y filtros.
- Trata el programa de un partido, una cita personal y un voto como
  evidencias distintas. Vincula los resúmenes a sus fuentes.
- Los datos económicos muestran concepto, periodo y naturaleza de la cifra.
  Cuando falta un importe, conserva la ausencia del dato.
- El panel trabaja con borradores revisables y registra correcciones.
  Toda modificación exige autorización de la API.
- Usa ejemplos identificados como ficticios. Mantén fuera de Git las
  credenciales y los documentos que no deban redistribuirse.

## Este repositorio

- El plan de la beta está en `Calendario_Claude_Code_Transparencia.md`. El arranque,
  la configuración y las comprobaciones están en `README.md`.
- La base de datos es **MySQL**, no PostgreSQL como propone el calendario. Donde el
  calendario diga PostgreSQL (por ejemplo, la búsqueda de T06), aplícalo a MySQL. La
  API usa EF Core con `MySql.EntityFrameworkCore`.
- `web/` es Next.js 16 con Cache Components: antes de escribir código de la web, sigue
  `web/AGENTS.md` y consulta la documentación incluida en `web/node_modules/next/dist/docs/`.
- El `.env` de la raíz tiene las credenciales locales: no lo leas, no lo muestres y no
  lo subas. Para saber qué configuración carga la API, mira su registro de arranque, que
  lista los nombres de las variables sin sus valores.
- El repositorio es público: revisa que no haya claves ni datos personales antes de
  cada commit.
- El esquema cambia solo con migraciones de EF Core (`api/ArchivoMunin.Api/Migrations/`).
  Una migración que ya está en `main` no se edita: el cambio va en una nueva. Las
  tablas van en minúsculas (`ToTable`). Las fechas `DateOnly` pasan por el conversor de
  `MuninDbContext`, porque el proveedor de MySQL no sabe leerlas.
- Los datos de demostración se cargan con `cargar-demo` (README, «Base de datos») y
  llevan `IsDemo`.

## Roadmap

El estado de las 25 tareas vive en `web/app/roadmap/roadmap.json` y se ve en `/roadmap`.
Cámbialo solo con el script, desde la raíz:

```bash
node scripts/roadmap.mjs start TXX      # al empezar una tarea
node scripts/roadmap.mjs complete TXX   # cuando supera su criterio de aceptación
node scripts/roadmap.mjs reopen TXX     # si deja de cumplirlo
node scripts/roadmap.mjs check          # valida el JSON; forma parte de las comprobaciones
```

Si falta alguna comprobación de la tarea, déjala en curso e indica qué falta. Mantén las
25 tareas para medir esta beta; las ampliaciones van en otro roadmap.

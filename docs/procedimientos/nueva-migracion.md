# Nueva migración

El procedimiento común, para Claude Code y para Codex, de un cambio en el esquema de MySQL: una entidad, una columna, un índice o una relación en `api/ArchivoMunin.Api`. Lo cargan las skills `nueva-migracion` de `.claude/skills/` y `.agents/skills/`. Las reglas permanentes están en `api/AGENTS.md`; el esquema actual, en `docs/modelo-de-datos.md`.

## 1. Cambiar el modelo
- Pon la entidad en `api/ArchivoMunin.Api/Model/Entities.cs`, o en un archivo nuevo de `api/ArchivoMunin.Api/Model/` si crece. Añade comentarios `///` en español sobre lo que no es evidente.
- Configúrala en `MuninDbContext.OnModelCreating`:
  - `ToTable` en minúsculas.
  - `HasMaxLength` en los textos.
  - Índices.
  - Relaciones con `DeleteBehavior.Restrict`.
  - Restricciones `CHECK` si una regla esencial debe cumplirse siempre.
- Si es un dato publicable, guarda su origen (`docs/fuentes-y-evidencias.md`).

## 2. Generar
```bash
dotnet ef migrations add NombreDelCambio --project api/ArchivoMunin.Api --output-dir Migrations
```
Usa un nombre en PascalCase que diga qué cambia (`Cargos`, `TemasDeDeclaraciones`).

## 3. Revisar el SQL
```bash
dotnet ef migrations script UltimaMigracionAnterior --project api/ArchivoMunin.Api
```
No uses `--no-build` justo después de añadir la migración: compilaría la versión anterior y no la vería. Comprueba:
- Nombres de tabla en minúsculas, longitudes y tipos: `date` para `DateOnly`, `datetime(6)` para fechas y horas.
- Que no haya un `DROP` o un cambio de tipo que pierda datos sin que lo hayas decidido.
- Que los índices sobre texto no pasen de 768 caracteres.

## 4. Probar contra la base de desarrollo
```bash
dotnet ef database update --project api/ArchivoMunin.Api
dotnet run --project api/ArchivoMunin.Api -- cargar-demo
dotnet ef database update UltimaMigracionAnterior --project api/ArchivoMunin.Api   # la deshace
dotnet ef database update --project api/ArchivoMunin.Api                           # y la rehace
dotnet ef migrations has-pending-model-changes --project api/ArchivoMunin.Api
```
- Deshacerla y rehacerla prueba también el `Down`.
- Si la demo necesita los datos nuevos, amplía `DemoData.cs` y comprueba que repetir `cargar-demo` deja el mismo número de filas.
- La conexión sale del `.env`, que no se lee ni se muestra: las variables están en `.env.example`. Si falla, mira el registro de arranque de la API.
- Anota cada prueba con quién o qué la hizo y su resultado, como en el paso 6 de `docs/procedimientos/tarea-del-calendario.md`.

## 5. Documentar
- En `docs/modelo-de-datos.md`, añade la tabla o las columnas nuevas, con sus índices, restricciones y relaciones. Quita de «Lo que llega después» lo que ya llegó.
- En `docs/glosario.md`, cualquier término nuevo.
- En `docs/decisiones.md`, cualquier decisión que no sea obvia.

## Si algo sale mal
- **La migración aún no está en `main`:** ejecuta `dotnet ef database update UltimaMigracionAnterior` y después `dotnet ef migrations remove`. Corrige el modelo y vuelve al paso 2.
- **Ya está en `main`:** no se toca. Se corrige con otra migración.
- **Falla a medias:** MySQL no hace transaccional el DDL. Mira qué quedó creado antes de reintentar.

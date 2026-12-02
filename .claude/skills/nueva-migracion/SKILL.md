---
name: nueva-migracion
description: Cambiar el esquema de MySQL de Archivo Munin con una migración de EF Core revisada y probada. Úsala al añadir o cambiar una entidad, una columna, un índice o una relación en api/ArchivoMunin.Api.
---

# Nueva migración

## 1. Cambiar el modelo
- Entidad en `api/ArchivoMunin.Api/Model/Entities.cs` (o un archivo nuevo en `api/ArchivoMunin.Api/Model/` si crece), con comentarios `///` en español sobre lo que no es evidente.
- Configuración en `MuninDbContext.OnModelCreating`: `ToTable` en minúsculas, `HasMaxLength` en los textos, índices, relaciones con `DeleteBehavior.Restrict` y restricciones `CHECK` si una regla esencial debe cumplirse siempre.
- Si es un dato publicable, que guarde su origen (`docs/fuentes-y-evidencias.md`).

## 2. Generar
```bash
dotnet ef migrations add NombreDelCambio --project api/ArchivoMunin.Api --output-dir Migrations
```
Nombre en PascalCase que diga qué cambia (`Cargos`, `TemasDeDeclaraciones`).

## 3. Revisar el SQL
```bash
dotnet ef migrations script UltimaMigracionAnterior --project api/ArchivoMunin.Api
```
Sin `--no-build` justo después de añadir la migración: compilaría la versión anterior y no la vería. Comprueba:
- Nombres de tabla en minúsculas, longitudes y tipos (`date` para `DateOnly`, `datetime(6)` para fechas y horas).
- Que no haya un `DROP` o un cambio de tipo que pierda datos sin que lo hayas decidido.
- Que los índices sobre texto no pasen de 768 caracteres.

## 4. Probar contra la base local
```bash
dotnet ef database update --project api/ArchivoMunin.Api
dotnet run --project api/ArchivoMunin.Api -- cargar-demo
dotnet ef database update UltimaMigracionAnterior --project api/ArchivoMunin.Api   # la deshace
dotnet ef database update --project api/ArchivoMunin.Api                           # y la rehace
dotnet ef migrations has-pending-model-changes --project api/ArchivoMunin.Api
```
Deshacerla y rehacerla prueba también el `Down`. Si la demo necesita los datos nuevos, amplía `DemoData.cs` y comprueba que repetir `cargar-demo` deja el mismo número de filas.

## 5. Documentar
- `docs/modelo-de-datos.md`: la tabla o columnas nuevas, índices, restricciones y relaciones. Quita de «Lo que llega después» lo que ya llegó.
- `docs/glosario.md` si aparece un término nuevo.
- `docs/decisiones.md` si has tomado una decisión que no es obvia.

## Si algo sale mal
- La migración aún no está en `main`: `dotnet ef database update UltimaMigracionAnterior`, después `dotnet ef migrations remove`, corrige el modelo y vuelve al paso 2.
- Ya está en `main`: no se toca. Se corrige con otra migración.
- MySQL no hace transaccional el DDL: si falla a medias, mira qué quedó creado antes de reintentar.

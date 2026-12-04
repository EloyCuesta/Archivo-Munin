# Nueva migración

Consulta `api/AGENTS.md` y las tablas afectadas en `docs/modelo-de-datos.md`. Una migración que ya está en `main` se corrige mediante otra migración.

## 1. Cambiar el modelo
- Coloca la entidad en `api/ArchivoMunin.Api/Model/` según las convenciones del código. Configura en `MuninDbContext.OnModelCreating` la tabla en minúsculas (`ToTable`), longitudes (`HasMaxLength`), índices, relaciones con `DeleteBehavior.Restrict` y restricciones `CHECK` para invariantes del esquema.
- Si es un dato publicable, guarda su origen (`docs/fuentes-y-evidencias.md`).

## 2. Generar

Desde la raíz, usa un nombre PascalCase que describa el cambio.

```bash
dotnet ef migrations add NombreDelCambio --project api/ArchivoMunin.Api --output-dir Migrations
```

## 3. Revisar el SQL

Compila después de generar la migración. Los pasos 3 y 4 usan esa misma compilación del proyecto en `Debug`. Si cambias el código o la configuración, recompila antes de usar `--no-build`.

```bash
dotnet build api/ArchivoMunin.slnx -warnaserror
dotnet ef migrations script UltimaMigracionAnterior NombreDelCambio --project api/ArchivoMunin.Api --no-build
```

Revisa tablas en minúsculas, tipos (`date` para `DateOnly`, `datetime(6)` para fechas y horas), longitudes e índices de texto de hasta 768 caracteres. Comprueba que cada `DROP` o conversión que pueda perder datos corresponda a una decisión explícita.

## 4. Probar contra la base de desarrollo

Comprueba el destino con el registro de arranque y usa solo la base de desarrollo. Después de cada comando verifica el resultado en el esquema y los datos afectados antes de seguir.

```bash
dotnet ef database update NombreDelCambio --project api/ArchivoMunin.Api --no-build
dotnet run --project api/ArchivoMunin.Api --no-build -- cargar-demo
dotnet ef database update UltimaMigracionAnterior --project api/ArchivoMunin.Api --no-build
dotnet ef database update NombreDelCambio --project api/ArchivoMunin.Api --no-build
dotnet ef migrations has-pending-model-changes --project api/ArchivoMunin.Api --no-build
```

Volver a la migración anterior prueba `Down`. Si cambias la demo en `api/ArchivoMunin.Api/DemoData.cs`, comprueba que dos cargas dejan el mismo número de filas. Consulta las variables en `.env.example` y, si falla la conexión, mira el registro de arranque. Anota quién o qué hizo cada prueba y su resultado según `docs/procedimientos/tarea-del-calendario.md`.

## 5. Documentar
- En `docs/modelo-de-datos.md`, añade la tabla o las columnas nuevas, con sus índices, restricciones y relaciones. Quita de «Lo que llega después» lo que ya llegó.
- En `docs/glosario.md`, cualquier término nuevo.
- En `docs/decisiones.md`, cualquier decisión que no sea obvia.

## Si algo sale mal
- **Fallo parcial:** MySQL no hace transaccional el DDL. Inspecciona qué quedó aplicado antes de reintentar.
- **Migración aún en tu rama:** vuelve a la migración anterior en la base de desarrollo. Ejecuta `dotnet ef migrations remove --project api/ArchivoMunin.Api`, corrige el modelo y vuelve al paso 2.

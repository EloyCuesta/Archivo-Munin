---
paths:
  - "api/ArchivoMunin.Api/Model/**"
  - "api/ArchivoMunin.Api/Migrations/**"
  - "api/ArchivoMunin.Api/MuninDbContext.cs"
---
# Modelo y migraciones
- Todo cambio de esquema sigue la skill `nueva-migracion`: entidad, configuración en `MuninDbContext`, `dotnet ef migrations add`, revisión del SQL y prueba contra la base.
- Una migración que ya está en `main` no se edita ni se borra: el cambio va en una nueva. Las de la rama actual, sin fusionar, se pueden quitar con `dotnet ef migrations remove` y regenerar.
- Las migraciones las genera `dotnet ef`: no se escriben ni se retocan a mano, salvo SQL que EF no sepa expresar, y entonces con un comentario que explique por qué.
- Tablas en minúsculas y en plural con `ToTable`. Configuración con la API fluida en `OnModelCreating`, no con atributos.
- Todo texto con `HasMaxLength`, salvo los largos de verdad (`text`). Un índice sobre texto no pasa de 768 caracteres.
- Fechas de calendario en `DateOnly` (las convierte `ConfigureConventions`); altas y cambios en `DateTime` UTC, que pone `MuninDbContext`.
- Foráneas con `DeleteBehavior.Restrict`. Retirar un dato es cambiar su estado, no borrarlo.
- Los datos publicables guardan su origen: fuente, fecha del hecho, fecha de consulta y referencia.
- Nada de datos de demostración en las migraciones: la demo va en `DemoData.cs` (D-08). Un catálogo propio del archivo puede llegar con `HasData` solo si lo recoge una decisión (los temas, D-20).
- Detalle: `docs/modelo-de-datos.md`, `api/AGENTS.md` y `docs/decisiones.md` (D-03, D-07, D-08, D-09 y D-20).

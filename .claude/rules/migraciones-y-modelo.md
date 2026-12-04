---
paths:
  - "api/ArchivoMunin.Api/Model/**"
  - "api/ArchivoMunin.Api/Migrations/**"
  - "api/ArchivoMunin.Api/MuninDbContext.cs"
---
# Modelo y migraciones
- Para cambiar el esquema, usa la skill `nueva-migracion` y consulta «Reglas del esquema» en `docs/modelo-de-datos.md`.
- Configura las entidades en `MuninDbContext.OnModelCreating` con la API fluida. Genera las migraciones con `dotnet ef` y añade SQL a mano solo cuando EF no pueda expresarlo, con un comentario que explique el motivo.
- Carga la demo con `cargar-demo`. Un catálogo propio del archivo puede llegar con `HasData` si lo recoge una decisión (D-20 en `docs/decisiones.md`).

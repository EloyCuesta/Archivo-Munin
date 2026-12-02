---
paths:
  - "api/**/*.cs"
---
# Código de la API
- Ninguna ruta pública devuelve borradores, datos retirados ni campos internos. Filtra en la consulta, no después.
- Lo que se publica viaja con su origen: URL de la fuente, fecha del hecho, fecha de consulta y referencia.
- El registro nunca incluye valores de variables de entorno, contraseñas ni la cadena de conexión: solo nombres y `DatabaseConnection.Describe`.
- Rutas asíncronas con `CancellationToken`. Respuestas con `record` y errores con código HTTP coherente (404 si no existe, 503 si falta la base).
- Desde T07, toda escritura comprueba la autorización en la propia ruta, también para peticiones directas.
- Ninguna dependencia NuGet nueva sin preguntar; si se acepta, va a `docs/decisiones.md`.
- 0 advertencias al compilar (`dotnet build api/ArchivoMunin.slnx`).
- Una ruta nueva se documenta en la tabla «Rutas» de `api/AGENTS.md`.
- Detalle: `api/AGENTS.md`, `docs/arquitectura.md` y `docs/fuentes-y-evidencias.md`.

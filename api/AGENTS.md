# api — Guía para agentes

ASP.NET Core 10 con minimal APIs y EF Core 10 sobre `MySql.EntityFrameworkCore` (Oracle). En desarrollo escucha en `http://localhost:5080`.

## Puntos de entrada

- `ArchivoMunin.Api/Program.cs` arranca el servicio, registra las rutas y atiende `cargar-demo`.
- `ArchivoMunin.Api/Public/` reúne las rutas y sus respuestas. `StatementsEndpoints.cs` comparte con la ficha la consulta de declaraciones publicadas. `Affiliations.cs` resuelve grupo y partido por fecha (D-18).
- `ArchivoMunin.Api/MuninDbContext.cs` configura las entidades de `ArchivoMunin.Api/Model/`. La demo vive en `ArchivoMunin.Api/DemoData.cs`.

## Configuración

`DotEnv.cs` busca el `.env` más cercano hasta la raíz y rellena solo las variables que no existen. `DatabaseConnection.cs` usa las variables de [la plantilla](../.env.example). `ConnectionStrings__Default` tiene prioridad sobre `MYSQL_*`. El arranque, incluido `dotnet ef`, registra los nombres de las variables y un resumen de destino con `DatabaseConnection.Describe`. Mantén los valores y la cadena de conexión fuera del registro.

## Rutas
| Método y ruta | Respuesta |
| --- | --- |
| `GET /health` | Estado de la API y MySQL. Si falta MySQL, devuelve 503 y registra el motivo. |
| `GET /people` | Personas por nombre. |
| `GET /people/{slug}` | Cargos y pertenencias con periodos y fuentes, y declaraciones publicadas con la adscripción de su fecha. 404 si el slug no existe o no es válido. |
| `GET /parties` | Partidos por nombre. |
| `GET /parties/{slug}` | Partido y pertenencias documentadas, con periodos y fuentes. 404 si el slug no existe o no es válido. |
| `GET /topics` | Temas por nombre. |
| `GET /statements` | Declaraciones publicadas que cumplen los filtros, hasta 100 y su total. 400 si un filtro no es válido. |

Consulta el [contrato](../docs/api.md) para cuerpos, filtros y códigos. Usa una clase estática por recurso con su método `Map…`, proyecciones `Select` a los `record` de respuesta y errores `Results.Problem` en español.

## Reglas que no se rompen

- Filtra en la consulta los borradores y datos retirados. Conserva la trazabilidad de [fuentes y evidencias](../docs/fuentes-y-evidencias.md) y la restricción `ck_statements_published_has_source`. T09 añade la comprobación en la API.
- Desde T07, comprueba la autorización de cada escritura, incluidas las peticiones directas.
- Configura las tablas en minúsculas con `ToTable` y da longitudes explícitas a los textos indexados. Usa `DateOnly` para fechas de calendario y `DateTime` en UTC para altas y cambios. El contexto asigna estas últimas al guardar.
- Mantén repetible `cargar-demo` sin duplicar filas.

## Trampas y decisiones
- `MySql.EntityFrameworkCore` escribe `DateOnly` pero no sabe leerlo (devuelve `DateTime`): por eso el conversor de `MuninDbContext`. Pomelo, el otro proveedor, no tiene versión para EF Core 10 (`docs/decisiones.md`).
- El proveedor usa `UseMySQL` (con «SQL» en mayúsculas).
- Una clave única sobre `varchar(2048)` no cabe en un índice de MySQL con utf8mb4: las URL de las fuentes no son únicas en la base, y la carga de demo las busca en código.
- MySQL no hace transaccional el DDL: si una migración falla a medias, revisa la base antes de reintentar.
- El proveedor no sabe crear un índice `FULLTEXT` (genera un índice normal, que MySQL rechaza sobre `text`) ni traducir `EF.Functions.Match` con EF Core 10. El índice se crea con SQL en la migración y la búsqueda usa `FromSql` con `MATCH … AGAINST` y el patrón como parámetro (D-20).
- Al cambiar una columna existente, la migración que genera el proveedor no escribe su intercalación (`UseCollation`): sale un `MODIFY` sin `COLLATE` y la columna no cambia. Revisa el SQL y, si hace falta, escribe el `ALTER TABLE … MODIFY … COLLATE` a mano, en `Up` y en `Down` (`TemasYBusqueda`).
- `cargar-demo` corta los argumentos antes de pasarlos al host: añade otros comandos de la misma forma, no como `--opciones`.

## Pruebas

Sigue la [verificación local](../docs/verificacion.md) y comprueba la aceptación contra la base local. Los [comandos de base de datos](../README.md#base-de-datos) y la skill `nueva-migracion` cubren la preparación y las migraciones.

## Si cambias esta zona

Aplica la [tabla de documentación](../AGENTS.md#mantener-la-documentación). Si cambia la configuración, actualiza también `.env.example`, el arranque en `README.md` y «Configuración» en esta guía.

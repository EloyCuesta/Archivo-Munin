# api — Guía para agentes

## Qué hace
La API que lee y escribe los datos en MySQL y los sirve a la web. ASP.NET Core 10 con minimal APIs y Entity Framework Core 10 con el proveedor `MySql.EntityFrameworkCore` (Oracle). Escucha en `http://localhost:5080` en desarrollo.

## Estructura
| Archivo | Qué hace |
| --- | --- |
| `ArchivoMunin.Api/Program.cs` | Arranque: carga el `.env`, registra el contexto, deja en el registro la configuración usada, declara las rutas y atiende el comando `cargar-demo` |
| `ArchivoMunin.Api/DotEnv.cs` | Lee el `.env` más cercano (sin pasar de la raíz del repositorio) y rellena solo las variables que no existen |
| `ArchivoMunin.Api/DatabaseConnection.cs` | Compone la conexión desde `MYSQL_*` o usa `ConnectionStrings__Default`; `Describe` la resume sin la contraseña |
| `ArchivoMunin.Api/MuninDbContext.cs` | El contexto: tablas, índices, restricciones, fechas de alta y cambio, y el conversor de `DateOnly` |
| `ArchivoMunin.Api/Model/Entities.cs` | Las entidades: `Party`, `Person`, `Source`, `Statement`, `Topic` |
| `ArchivoMunin.Api/Model/Cargos.cs` | Cargos y pertenencias: `Institution`, `Legislature`, `ParliamentaryGroup`, `Position`, `Membership` |
| `ArchivoMunin.Api/Migrations/` | El esquema, generado por `dotnet ef` |
| `ArchivoMunin.Api/DemoData.cs` | Los datos ficticios de `cargar-demo` y el recuento de filas |
| `ArchivoMunin.Api/Public/` | Las rutas públicas y sus respuestas: `PeopleEndpoints.cs` (personas), `PartiesEndpoints.cs` (partidos), `TopicsEndpoints.cs` (temas), `StatementsEndpoints.cs` (la búsqueda de declaraciones y la lectura de las publicadas, que comparte con la ficha), `Affiliations.cs` (el grupo y el partido de una fecha, D-18), `Slugs.cs` (el formato válido de un identificador) y `Ordering.cs` (el orden alfabético español de los listados) |

## Configuración
- Variables: `MYSQL_HOST`, `MYSQL_PORT`, `MYSQL_DATABASE`, `MYSQL_USER`, `MYSQL_PASSWORD` (plantilla en `.env.example`). `ConnectionStrings__Default`, si existe, tiene prioridad.
- Las variables de entorno reales tienen prioridad sobre el `.env`.
- Al arrancar, la API registra qué `.env` cargó, los nombres de las variables aplicadas, ya definidas o vacías, y el destino de la conexión («usuario munin, con contraseña»). Nunca registres un valor de una variable ni la cadena de conexión.

## Rutas
| Método y ruta | Respuesta |
| --- | --- |
| `GET /health` | `200 {"status":"ok","database":"ok"}` si llega a MySQL; `503 {"status":"degraded","database":"unreachable"}` si no. El motivo del fallo va al registro, no a la respuesta |
| `GET /people` | `200` con todas las personas (`slug`, nombre e `isDemo`), por nombre |
| `GET /people/{slug}` | `200` con la ficha: cargos y pertenencias con sus periodos y fuentes, y solo las declaraciones publicadas, cada una con su fuente, el grupo y el partido de esa fecha y sus temas. `404` (Problem Details) si no existe o el slug no es válido |
| `GET /parties` | `200` con todos los partidos (`slug`, nombre, siglas e `isDemo`), por nombre |
| `GET /parties/{slug}` | `200` con el partido y las personas cuya pertenencia a él consta, cada una con sus periodos y sus fuentes. `404` (Problem Details) si no existe o el slug no es válido |
| `GET /topics` | `200` con el catálogo de temas (`slug` y nombre), por nombre |
| `GET /statements` | `200` con las declaraciones publicadas que cumplen todos los filtros (`q`, `person`, `party` de la fecha, `topic`, `from`, `to`), de la más reciente a la más antigua, hasta 100, y su `total`. `400` (Problem Details) si un filtro está mal escrito |

El contrato completo (cuerpos, campos, errores y códigos) está en `docs/api.md`.
- Las rutas públicas viven en `ArchivoMunin.Api/Public/`, una clase estática por recurso con su `Map…` y sus `record` de respuesta. Las respuestas son proyecciones (`Select`) a esos `record`, nunca entidades: así no se escapan campos internos.
- Los errores, con `Results.Problem` y el texto en español.

## Comandos
```bash
dotnet run --project api/ArchivoMunin.Api                    # sirve la API
dotnet run --project api/ArchivoMunin.Api -- cargar-demo     # aplica migraciones, carga la demo y termina
dotnet ef migrations add NombreDelCambio --project api/ArchivoMunin.Api --output-dir Migrations
dotnet ef migrations has-pending-model-changes --project api/ArchivoMunin.Api
dotnet ef database update --project api/ArchivoMunin.Api
```
`dotnet ef` ejecuta `Program.cs` hasta `builder.Build()`, así que también carga el `.env`.

## Reglas que no se rompen
- **Origen de cada dato.** Todo lo que se publica conserva su fuente: URL, fecha del hecho, fecha de consulta y referencia (`docs/fuentes-y-evidencias.md`).
- **Publicar exige fuente.** La restricción `ck_statements_published_has_source` lo impide en la base; la API también lo comprobará (T09). No la quites.
- **Borradores privados.** Una ruta pública nunca devuelve borradores ni datos retirados.
- **Esquema.** Solo con migraciones nuevas; una migración que ya está en `main` no se edita. Tablas en minúsculas con `ToTable` y longitudes explícitas en los textos indexados (`docs/modelo-de-datos.md`).
- **Fechas.** Las de calendario son `DateOnly` (columna `date`); las de alta y cambio, `DateTime` en UTC, y las pone `MuninDbContext` al guardar.
- **Demo.** Los datos ficticios solo entran con `cargar-demo`, llevan `IsDemo` y la carga es repetible sin duplicar.
- **Escrituras.** A partir de T07, toda escritura exige autorización en la API, también las peticiones directas.

## Trampas y decisiones
- `MySql.EntityFrameworkCore` escribe `DateOnly` pero no sabe leerlo (devuelve `DateTime`): por eso el conversor de `MuninDbContext`. Pomelo, el otro proveedor, no tiene versión para EF Core 10 (`docs/decisiones.md`).
- El proveedor usa `UseMySQL` (con «SQL» en mayúsculas).
- Una clave única sobre `varchar(2048)` no cabe en un índice de MySQL con utf8mb4: las URL de las fuentes no son únicas en la base, y la carga de demo las busca en código.
- MySQL no hace transaccional el DDL: si una migración falla a medias, revisa la base antes de reintentar.
- El proveedor no sabe crear un índice `FULLTEXT` (genera un índice normal, que MySQL rechaza sobre `text`) ni traducir `EF.Functions.Match` con EF Core 10. El índice se crea con SQL en la migración y la búsqueda usa `FromSql` con `MATCH … AGAINST` y el patrón como parámetro (D-20).
- Al cambiar una columna existente, la migración que genera el proveedor no escribe su intercalación (`UseCollation`): sale un `MODIFY` sin `COLLATE` y la columna no cambia. Revisa el SQL y, si hace falta, escribe el `ALTER TABLE … MODIFY … COLLATE` a mano, en `Up` y en `Down` (`TemasYBusqueda`).
- `cargar-demo` corta los argumentos antes de pasarlos al host: añade otros comandos de la misma forma, no como `--opciones`.

## Pruebas
Aún no hay tests automáticos: llegarán con la primera lógica que lo merezca. Mientras tanto, cada tarea comprueba su criterio de aceptación contra la base local y lo deja escrito en el commit. Cuando exista, docs/pruebas.md explicará qué base usan las pruebas y cómo se preparan.

## Si cambias esta zona
- Una ruta: `docs/api.md`, la tabla «Rutas» de este archivo y el cliente en `web/lib/`.
- El modelo: la skill `nueva-migracion` y `docs/modelo-de-datos.md`.
- La configuración: `.env.example`, `README.md` y la sección «Configuración» de aquí.
- Una dependencia: pregunta antes y anótala en `docs/decisiones.md`.

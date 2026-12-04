# api — Guía para agentes

## Qué hace
La API que lee y escribe los datos en MySQL y los sirve a la web. ASP.NET Core 10 con minimal APIs y Entity Framework Core 10 con el proveedor `MySql.EntityFrameworkCore` (Oracle). Escucha en `http://localhost:5080` en desarrollo.

## Estructura
| Archivo | Qué hace |
| --- | --- |
| `ArchivoMunin.Api/Program.cs` | Arranque: carga el `.env`, registra el contexto y la seguridad del panel, deja en el registro la configuración usada, atiende los comandos `cargar-demo` y `crear-cuenta`, declara las rutas (las públicas, en un grupo abierto) y comprueba que ninguna escritura quede abierta |
| `ArchivoMunin.Api/DotEnv.cs` | Lee el `.env` más cercano (sin pasar de la raíz del repositorio) y rellena solo las variables que no existen |
| `ArchivoMunin.Api/DatabaseConnection.cs` | Compone la conexión desde `MYSQL_*` o usa `ConnectionStrings__Default`; `Describe` la resume sin la contraseña |
| `ArchivoMunin.Api/MuninDbContext.cs` | El contexto: tablas, índices, restricciones, fechas de alta y cambio, y el conversor de `DateOnly` |
| `ArchivoMunin.Api/Model/Entities.cs` | Las entidades: `Party`, `Person`, `Source`, `Statement`, `Topic` |
| `ArchivoMunin.Api/Model/Cargos.cs` | Cargos y pertenencias: `Institution`, `Legislature`, `ParliamentaryGroup`, `Position`, `Membership` |
| `ArchivoMunin.Api/Model/Cuentas.cs` | Las cuentas del panel y sus sesiones: `Account`, `AccountSession` |
| `ArchivoMunin.Api/Migrations/` | El esquema, generado por `dotnet ef` |
| `ArchivoMunin.Api/DemoData.cs` | Los datos ficticios de `cargar-demo` y el recuento de filas |
| `ArchivoMunin.Api/Texts.cs` | `WithoutAccents`: un texto sin tildes, para la búsqueda y para generar enlaces |
| `ArchivoMunin.Api/Panel/` | El panel (D-23): `SessionAuthentication.cs` (el esquema `Sesion`, que lee el token de `Authorization: Bearer`, y la política que exige sesión en toda ruta), `EndpointGuard.cs` (la comprobación de arranque y `AllowAnonymousWrite`), `AuthEndpoints.cs` (entrar, la sesión y salir, con el bloqueo por intentos), `Accounts.cs` (nombre, contraseña y hash), `SessionTokens.cs` (crear un token y su SHA-256) y `CreateAccountCommand.cs` (el comando `crear-cuenta`). Desde T08 (D-24), las rutas que editan el directorio: `PartiesPanelEndpoints.cs` (partidos), `PeoplePanelEndpoints.cs` (personas) y `DirectoryEditing.cs` (sus reglas comunes: textos, fuente, enlace y los errores por campo) |
| `ArchivoMunin.Api/Public/` | Las rutas públicas y sus respuestas: `PeopleEndpoints.cs` (personas), `PartiesEndpoints.cs` (partidos), `TopicsEndpoints.cs` (temas), `StatementsEndpoints.cs` (la búsqueda de declaraciones y la lectura de las publicadas, que comparte con la ficha), `Affiliations.cs` (el grupo y el partido de una fecha, D-18), `Slugs.cs` (el formato válido de un identificador y cómo se genera del nombre) y `Ordering.cs` (el orden alfabético español de los listados) |

## Configuración
- Variables: `MYSQL_HOST`, `MYSQL_PORT`, `MYSQL_DATABASE`, `MYSQL_USER`, `MYSQL_PASSWORD` (plantilla en `.env.example`). `ConnectionStrings__Default`, si existe, tiene prioridad.
- Las variables de entorno reales tienen prioridad sobre el `.env`.
- Al arrancar, la API registra qué `.env` cargó, los nombres de las variables aplicadas, ya definidas o vacías, y el destino de la conexión («usuario munin, con contraseña»). Nunca registres un valor de una variable ni la cadena de conexión.

## Rutas
| Método y ruta | Respuesta |
| --- | --- |
| `GET /health` | `200 {"status":"ok","database":"ok"}` si llega a MySQL; `503 {"status":"degraded","database":"unreachable"}` si no. El motivo del fallo va al registro, no a la respuesta |
| `GET /people` | `200` con las personas publicadas (`slug`, nombre e `isDemo`), por nombre |
| `GET /people/{slug}` | `200` con la ficha de una persona publicada: la fuente de su nombre, cargos y pertenencias con sus periodos y fuentes, y solo las declaraciones publicadas, cada una con su fuente, el grupo y el partido de esa fecha y sus temas. `404` (Problem Details) si no existe, está en borrador o el slug no es válido |
| `GET /parties` | `200` con los partidos publicados (`slug`, nombre, siglas e `isDemo`), por nombre |
| `GET /parties/{slug}` | `200` con un partido publicado, la fuente de su nombre y sus siglas, y las personas publicadas cuya pertenencia a él consta, cada una con sus periodos y sus fuentes. `404` (Problem Details) si no existe, está en borrador o el slug no es válido |
| `GET /topics` | `200` con el catálogo de temas (`slug` y nombre), por nombre |
| `GET /statements` | `200` con las declaraciones publicadas que cumplen todos los filtros (`q`, `person`, `party` de la fecha, `topic`, `from`, `to`), de la más reciente a la más antigua, hasta 100, y su `total`. `400` (Problem Details) si un filtro está mal escrito |
| `POST /auth/login` | Sin sesión. `200` con `{token, expiresAt, username}` si el usuario y la contraseña coinciden; `401` igual para cualquier fallo. Tras 5 fallos seguidos, la cuenta se bloquea 15 minutos |
| `GET /auth/session` | Con sesión. `200` con `{username, expiresAt}` |
| `POST /auth/logout` | Con sesión. `204`: el token deja de valer |
| `GET /panel/parties` y `GET /panel/people` | Con sesión. `200` con todos, publicados o en borrador (`id`, `slug`, nombre, `status`, `isDemo` y `updatedAt`) |
| `GET /panel/parties/{id}` y `GET /panel/people/{id}` | Con sesión. `200` con el registro y la fuente de su nombre; `404` si no existe |
| `POST /panel/parties` y `POST /panel/people` | Con sesión. Crea un borrador: `201` con `Location`; `400` (`ValidationProblem`, por campo) si un dato no vale |
| `PUT /panel/parties/{id}` y `PUT /panel/people/{id}` | Con sesión. Guarda los cambios: `200`, o `400` por campo. Un enlace publicado no cambia y la fuente no se puede quitar. `409` si otra petición lo ha cambiado mientras tanto |
| `POST /panel/parties/{id}/publish` y `POST /panel/people/{id}/publish` | Con sesión. Publica: `200`, `400` si no tiene fuente, o `409` como el anterior |

Las rutas de la tabla hasta `/statements` son públicas; el resto exige sesión. Sin ella, la API responde 401 a cualquier otra ruta, exista o no (D-23).

El contrato completo (cuerpos, campos, errores y códigos) está en `docs/api.md`.
- Las rutas públicas viven en `ArchivoMunin.Api/Public/`, una clase estática por recurso con su `Map…` y sus `record` de respuesta. Las respuestas son proyecciones (`Select`) a esos `record`, nunca entidades: así no se escapan campos internos.
- Los errores, con `Results.Problem` y el texto en español.
- Una ruta pública nueva se abre añadiéndola al grupo `publicRoutes` de `Program.cs`, que lleva `AllowAnonymous`, y solo si es de lectura. Todo lo demás exige sesión sin hacer nada.

## Comandos
```bash
dotnet run --project api/ArchivoMunin.Api                    # sirve la API
dotnet run --project api/ArchivoMunin.Api -- cargar-demo     # aplica migraciones, carga la demo y termina
dotnet run --project api/ArchivoMunin.Api -- crear-cuenta nombre   # aplica migraciones, crea la cuenta o cambia su contraseña (la pide por el terminal) y termina
dotnet ef migrations add NombreDelCambio --project api/ArchivoMunin.Api --output-dir Migrations
dotnet ef migrations has-pending-model-changes --project api/ArchivoMunin.Api
dotnet ef database update --project api/ArchivoMunin.Api
```
`dotnet ef` ejecuta `Program.cs` hasta `builder.Build()`, así que también carga el `.env`.

## Reglas que no se rompen
- **Origen de cada dato.** Todo lo que se publica conserva su fuente: URL, fecha del hecho, fecha de consulta y referencia (`docs/fuentes-y-evidencias.md`).
- **Publicar exige fuente.** Las restricciones `ck_statements_published_has_source`, `ck_parties_published_has_source` y `ck_people_published_has_source` lo impiden en la base. La API lo comprueba en partidos y personas (D-24) y lo comprobará en las citas (T09). No las quites.
- **Borradores privados.** Una ruta pública nunca devuelve borradores ni datos retirados, ni lo que depende de una persona o un partido en borrador: sus citas, sus pertenencias (D-24).
- **Esquema.** Solo con migraciones nuevas; una migración que ya está en `main` no se edita. Tablas en minúsculas con `ToTable` y longitudes explícitas en los textos indexados (`docs/modelo-de-datos.md`).
- **Fechas.** Las de calendario son `DateOnly` (columna `date`); las de alta y cambio, `DateTime` en UTC, y las pone `MuninDbContext` al guardar.
- **Demo.** Los datos ficticios solo entran con `cargar-demo`, llevan `IsDemo` y la carga es repetible sin duplicar.
- **Escrituras.** Toda escritura exige una sesión del panel, también las peticiones directas. La API está cerrada por defecto y no arranca si una ruta que no es GET o HEAD queda abierta (`EndpointGuard`). No uses `AllowAnonymous` fuera del grupo de rutas públicas; `AllowAnonymousWrite` es solo para entrar (D-23).
- **Secretos.** El registro lleva el id de la cuenta, nunca el nombre que se escribió al entrar, la contraseña, su hash ni el token. Las contraseñas solo entran por `crear-cuenta` y por `POST /auth/login`.

## Trampas y decisiones
- `MySql.EntityFrameworkCore` escribe `DateOnly` pero no sabe leerlo (devuelve `DateTime`): por eso el conversor de `MuninDbContext`. Pomelo, el otro proveedor, no tiene versión para EF Core 10 (`docs/decisiones.md`).
- El proveedor usa `UseMySQL` (con «SQL» en mayúsculas).
- Una clave única sobre `varchar(2048)` no cabe en un índice de MySQL con utf8mb4: las URL de las fuentes no son únicas en la base, y la carga de demo las busca en código.
- MySQL no hace transaccional el DDL: si una migración falla a medias, revisa la base antes de reintentar.
- El proveedor no sabe crear un índice `FULLTEXT` (genera un índice normal, que MySQL rechaza sobre `text`) ni traducir `EF.Functions.Match` con EF Core 10. El índice se crea con SQL en la migración y la búsqueda usa `FromSql` con `MATCH … AGAINST` y el patrón como parámetro (D-20).
- Al cambiar una columna existente, la migración que genera el proveedor no escribe su intercalación (`UseCollation`): sale un `MODIFY` sin `COLLATE` y la columna no cambia. Revisa el SQL y, si hace falta, escribe el `ALTER TABLE … MODIFY … COLLATE` a mano, en `Up` y en `Down` (`TemasYBusqueda`).
- `cargar-demo` y `crear-cuenta` cortan sus argumentos antes de pasarlos al host: añade otros comandos de la misma forma, no como `--opciones`.
- Sin `AllowAnonymous`, la política por defecto también se aplica a lo que no casa con ninguna ruta: sin sesión, una ruta inexistente, un método no admitido o un `Content-Type` que la ruta no acepta dan 401, no 404, 405 o 415.
- El panel nunca cambia una fuente que ya existe: si los datos del formulario no coinciden con la actual, crea otra (`DirectoryEditing.Resolve`). Puede citarla otra fila, y su fecha de consulta vale para todo lo que la cita (D-18, D-24).
- `ExecuteUpdateAsync` no pasa por `SaveChanges`, así que `MuninDbContext` no pone `UpdatedAt`: ponlo en la misma orden (`AuthEndpoints.LogOut`).
- En `parties` y `people`, `UpdatedAt` es el control de concurrencia: un guardado que leyó la fila antes de que otra petición la cambiara no la pisa (`DbUpdateConcurrencyException`, 409). Un cambio por SQL en esas tablas también debe cambiar `UpdatedAt`, o un guardado del panel que ya la había leído lo pisará sin avisar (D-24).
- Un choque con un índice único llega como `DbUpdateException` con un `MySqlException` 1062 dentro, cuyo mensaje nombra el índice: `DirectoryEditing.Duplicate` lo traduce al campo. Cualquier otro error de la base se deja subir, en lugar de presentarlo como un dato que corregir.
- `PasswordHasher` y la autenticación vienen con el framework de ASP.NET Core (`Microsoft.AspNetCore.App`): no hace falta ningún paquete NuGet.

## Pruebas
Aún no hay tests automáticos: llegarán con la primera lógica que lo merezca. Mientras tanto, cada tarea comprueba su criterio de aceptación contra la base local y lo deja escrito en el commit. Cuando exista, docs/pruebas.md explicará qué base usan las pruebas y cómo se preparan.

## Si cambias esta zona
- Una ruta: `docs/api.md`, la tabla «Rutas» de este archivo y el cliente en `web/lib/`.
- El modelo: la skill `nueva-migracion` y `docs/modelo-de-datos.md`.
- La configuración: `.env.example`, `README.md` y la sección «Configuración» de aquí.
- Una dependencia: pregunta antes y anótala en `docs/decisiones.md`.

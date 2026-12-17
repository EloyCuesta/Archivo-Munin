# api — Guía para agentes

ASP.NET Core 10 con minimal APIs y EF Core 10 sobre `MySql.EntityFrameworkCore` (Oracle). En desarrollo escucha en `http://localhost:5080`.

## Puntos de entrada

- `ArchivoMunin.Api/Program.cs` arranca el servicio, registra las rutas (las públicas, en un grupo abierto), atiende `cargar-demo`, `crear-cuenta`, `importar-diputados`, `importar-municipios`, `registrar-institucion`, `registrar-grupos` y `cargar-bienes` y comprueba que ninguna escritura quede abierta.
- `ArchivoMunin.Api/Public/` reúne las rutas públicas y sus respuestas. `InstitutionsEndpoints.cs` da las instituciones y la ficha de una cámara (CAN03, D-33). `StatementsEndpoints.cs` comparte con la ficha la consulta de declaraciones publicadas. `Affiliations.cs` resuelve grupo y partido por fecha (D-18). `Slugs.cs` valida y genera los enlaces.
- `ArchivoMunin.Api/Panel/` reúne el panel (D-23): `SessionAuthentication.cs` (el esquema `Sesion` y la política que exige sesión en toda ruta), `EndpointGuard.cs` (la comprobación de arranque y `AllowAnonymousWrite`), `AuthEndpoints.cs` (entrar, la sesión y salir), `Accounts.cs`, `SessionTokens.cs` y `CreateAccountCommand.cs`. Desde T08 (D-24), `PartiesPanelEndpoints.cs`, `PeoplePanelEndpoints.cs` y sus reglas comunes en `DirectoryEditing.cs` (textos, fuente, enlace, versión y errores por campo). Desde T09 (D-25), `StatementsPanelEndpoints.cs` (las citas) y `Revisions.cs`, el historial de cambios, que escriben las tres. Desde T17 (D-39), `EconomicConceptsPanelEndpoints.cs` edita los conceptos económicos, con versión entera como las posiciones y el mismo historial; su lectura pública está en `ArchivoMunin.Api/Public/EconomicConceptsEndpoints.cs`. Desde T20 (D-42), `AssetDeclarationsPanelEndpoints.cs` publica y retira las declaraciones de bienes, con el mismo historial; su lectura pública está en `ArchivoMunin.Api/Public/AssetDeclarationsEndpoints.cs`. Desde T21 (D-43), `RectificationsPanelEndpoints.cs` gestiona las solicitudes de rectificación y enlaza la corrección o retirada que las responde; las recibe `ArchivoMunin.Api/Public/RectificationsEndpoints.cs`, con el límite de envíos, y su modelo está en `ArchivoMunin.Api/Model/Rectificaciones.cs`.
- `ArchivoMunin.Api/MuninDbContext.cs` configura las entidades de `ArchivoMunin.Api/Model/` (el historial, en `ArchivoMunin.Api/Model/Historial.cs`; las declaraciones de bienes de T19, en `ArchivoMunin.Api/Model/Bienes.cs`). La demo vive en `ArchivoMunin.Api/DemoData.cs`. `ArchivoMunin.Api/Texts.cs` quita las tildes para la búsqueda y los enlaces y detecta los caracteres invisibles, y `ArchivoMunin.Api/Dates.cs` da el día de la España peninsular.
- `ArchivoMunin.Api/Import/` reúne el importador de diputados del Congreso (T10, D-26; T11, D-27) y, desde CAN04, del Parlamento de Cantabria (D-34): `DeputyBatch.cs` lee y comprueba un lote del Congreso y `DeputyBatch.Cantabria.cs`, uno del directorio de Cantabria, `BatchPlan.cs` clasifica cada fila frente a la base e `ImportDeputiesCommand.cs` atiende las órdenes (vista previa, decidir, aplicar y comprobar) y deja cada ejecución en el registro de importaciones (`ArchivoMunin.Api/Model/Importaciones.cs`). El formato, las columnas y los pasos están en [la importación](../docs/importacion.md). Desde MUN01 (D-29), `IneMunicipalityBatch.cs` lee y comprueba la relación de municipios del INE (un `.xlsx`, con la biblioteca estándar) e `ImportMunicipalitiesCommand.cs` la comprueba o la importa en `municipalities` (`ArchivoMunin.Api/Model/Municipios.cs`); los pasos están en [el catálogo de municipios](../docs/municipios.md). Desde CAN01 (D-31), `RegisterInstitutionCommand.cs` comprueba o registra una institución y una legislatura desde un `lote.json` con su fuente ([instituciones y legislaturas](../docs/instituciones.md)). Desde CAN02 (D-32), `RegisterGroupsCommand.cs` hace lo mismo con los grupos de una legislatura y los partidos a los que los vincula la fuente. Desde T20 (D-42), `LoadAssetDeclarationsCommand.cs` comprueba o carga en borrador las declaraciones de bienes de un `lote.json` revisado ([el lote del piloto](../datos/congreso/xv/bienes-piloto/LEEME.md)).

## Configuración

`DotEnv.cs` busca el `.env` más cercano hasta la raíz y rellena solo las variables que no existen. `DatabaseConnection.cs` usa las variables de [la plantilla](../.env.example). `ConnectionStrings__Default` tiene prioridad sobre `MYSQL_*`. El arranque, incluido `dotnet ef`, registra los nombres de las variables y un resumen de destino con `DatabaseConnection.Describe`. Mantén los valores y la cadena de conexión fuera del registro.

## Rutas
| Método y ruta | Respuesta |
| --- | --- |
| `GET /health` | Estado de la API y MySQL. Si falta MySQL, devuelve 503 y registra el motivo. |
| `GET /people` | Personas publicadas por nombre. Con `institution` y `on`, las que tienen un cargo en esa institución o que cubre ese día. 400 si `on` no es una fecha. |
| `GET /people/{slug}` | Persona publicada, la fuente de su nombre, cargos y pertenencias con periodos y fuentes, y declaraciones publicadas con la adscripción de su fecha. 404 si el slug no existe, no es válido o está en borrador. |
| `GET /parties` | Partidos publicados por nombre. |
| `GET /parties/{slug}` | Partido publicado, la fuente de su nombre y las personas publicadas con pertenencias documentadas, con periodos y fuentes. 404 si el slug no existe, no es válido o está en borrador. |
| `GET /institutions` | Instituciones por nombre, con su ámbito y su territorio. Con `scope` (`state` o `regional`), solo las de ese ámbito; 400 si no es ninguno. |
| `GET /institutions/{slug}` | Institución con la fuente de su nombre, sus legislaturas con sus grupos (y el partido de su lista, si está publicado) y las personas publicadas con un cargo en ella, solo con esos cargos. 404 si no existe o el slug no es válido. |
| `GET /topics` | Temas por nombre. |
| `GET /statements` | Declaraciones publicadas que cumplen los filtros, hasta 100 y su total. 400 si un filtro no es válido. |
| `GET /economic-concepts` | Con `institution`, sus baremos publicados; con `person`, lo declarado y lo pagado publicado de esa persona, si está publicada. Importe `null` si no consta. 400 sin uno de los dos filtros. |
| `GET /asset-declarations` | Con `person`, sus declaraciones de bienes publicadas, si está publicada, con sus partidas. Valor `null` si no consta. 400 sin `person` o con un enlace no válido. |
| `GET /rectifications/target` | El dato publicado al que se refiere una solicitud de rectificación, por `kind` y `ref`. 400 sin ellos o con un `kind` que no existe; 404 si no se ve en la web. |
| `POST /rectifications` | Sin sesión (D-43). Recibe una solicitud: 202 sin devolver nada de lo enviado, 400 por campo, 404 si el dato no se ve, 413 por encima de 8 KB y 429 tras 20 envíos en una hora desde la misma dirección. Con el campo trampa `website` relleno, 202 y no guarda nada. |
| `POST /auth/login` | Sin sesión. 200 con el token si el usuario y la contraseña coinciden; 401 igual para cualquier fallo. Tras 5 fallos seguidos, bloquea la cuenta 15 minutos. |
| `GET /auth/session` | La cuenta y la caducidad de la sesión. |
| `POST /auth/logout` | 204: el token deja de valer. |
| `GET /panel/parties` y `GET /panel/people` | Todos, publicados o en borrador. |
| `GET /panel/parties/{id}` y `GET /panel/people/{id}` | El registro, la fuente de su nombre y su historial. 404 si no existe. |
| `POST /panel/parties` y `POST /panel/people` | Crea un borrador: 201, o 400 por campo. |
| `PUT /panel/parties/{id}` y `PUT /panel/people/{id}` | Guarda: 200, o 400 por campo. Un enlace publicado no cambia, la fuente no se puede quitar y corregir algo publicado exige el motivo. 409 si otra petición lo ha cambiado desde que se leyó o mientras tanto. |
| `POST /panel/parties/{id}/publish` y `POST /panel/people/{id}/publish` | Publica: 200, 400 si no tiene fuente (en una persona, también si tiene un cargo importado cuya ficha nadie ha comprobado, D-27) o 409 como el anterior. |
| `GET /panel/statements` y `GET /panel/statements/{id}` | Las citas en cualquier estado; una, con su fuente, sus temas y su historial. |
| `POST /panel/statements` y `PUT /panel/statements/{id}` | Crea un borrador (201) o guarda (200), o 400 por campo. En una publicada es una corrección, con motivo, y la persona no cambia. 409 como en partidos, o si está retirada. |
| `POST /panel/statements/{id}/publish` | Publica: 200, 400 si no tiene fuente o 409. |
| `POST /panel/statements/{id}/retire` | Retira con un motivo: 200, 400 sin motivo o 409. No tiene vuelta atrás. |
| `GET /panel/economic-concepts`, `GET /panel/economic-concepts/options` y `GET /panel/economic-concepts/{id}` | Los conceptos económicos en cualquier estado, lo que se puede elegir en el formulario y uno con su fuente y su historial. |
| `POST /panel/economic-concepts` y `PUT /panel/economic-concepts/{id}` | Crea un borrador (201) o guarda (200), o 400 por campo. Con `version`; 409 si no es la actual o si está retirado. En uno publicado es una corrección, con motivo. |
| `POST /panel/economic-concepts/{id}/publish` y `POST /panel/economic-concepts/{id}/retire` | Publica (400 si la fuente es de demostración) o retira con un motivo. 409 si `version` no es la actual. |
| `GET /panel/asset-declarations` y `GET /panel/asset-declarations/{id}` | Las declaraciones de bienes en cualquier estado; una, con su fuente, sus partidas y su historial. |
| `POST /panel/asset-declarations/{id}/publish` y `POST /panel/asset-declarations/{id}/retire` | Publica (400 si la fuente es de demostración) o retira con un motivo. 409 si `version` no es la actual o, al publicar, si está retirada. Las partidas no se editan. |
| `GET /panel/rectifications` y `GET /panel/rectifications/{id}` | Las solicitudes de rectificación, abiertas primero; una, con lo enviado (el contacto, hasta resolverla), su rastro y los cambios del dato que pueden responderla. |
| `POST /panel/rectifications/{id}/review`, `…/accept` y `…/reject` | Pasa a revisión, acepta con una nota y la corrección o retirada ya hecha del dato, o rechaza con una nota. Al resolver borra el contacto. 409 si `version` no es la actual o ya está resuelta. |

Las rutas hasta `/rectifications` y `POST /auth/login` son públicas; el resto exige sesión. Sin ella, la API responde 401 a cualquier otra ruta, exista o no (D-23).

Consulta el [contrato](../docs/api.md) para cuerpos, filtros y códigos. Usa una clase estática por recurso con su método `Map…`, proyecciones `Select` a los `record` de respuesta y errores `Results.Problem` en español. Una ruta pública nueva se abre en el grupo `publicRoutes` de `Program.cs`, con `AllowAnonymous`, y solo si es de lectura. La única excepción es `POST /rectifications`, con `AllowAnonymousWrite`, su límite de envíos y de tamaño (D-43).

## Reglas que no se rompen

- Filtra en la consulta los borradores y datos retirados, y lo que depende de una persona o un partido en borrador: sus citas y sus pertenencias (D-24). Conserva la trazabilidad de [fuentes y evidencias](../docs/fuentes-y-evidencias.md).
- Publicar exige fuente. Conserva `ck_statements_published_has_source`, `ck_parties_published_has_source` y `ck_people_published_has_source`. La API lo comprueba en partidos, personas (D-24) y citas (D-25).
- Cada cambio del panel deja su entrada en el historial con `Revisions.Add`, en el mismo `SaveChanges` que el cambio: entran los dos o ninguno. Corregir algo publicado y retirar una cita exigen el motivo; una cita retirada no se edita ni se vuelve a publicar (D-25).
- Toda escritura exige una sesión del panel, incluidas las peticiones directas. La API está cerrada por defecto y no arranca si una ruta que no es GET o HEAD queda abierta (`EndpointGuard`). No uses `AllowAnonymous` fuera del grupo de rutas públicas; `AllowAnonymousWrite` es solo para entrar (D-23) y para recibir solicitudes de rectificación (D-43).
- Una solicitud de rectificación no devuelve nada de lo enviado. Su motivo, su evidencia y su contacto solo salen en `/panel/rectifications`, el contacto se borra al resolverla y el registro anota solo su número y el dato (D-43).
- El registro lleva el id de la cuenta, nunca el nombre que se escribió al entrar, la contraseña, su hash ni el token. Las contraseñas solo entran por `crear-cuenta` y por `POST /auth/login`.
- Configura las tablas en minúsculas con `ToTable` y da longitudes explícitas a los textos indexados. Usa `DateOnly` para fechas de calendario y `DateTime` en UTC para altas y cambios. El contexto asigna estas últimas al guardar.
- Mantén repetible `cargar-demo` sin duplicar filas. `importar-diputados` tampoco duplica: reconoce lo que ya importó por (`LegislatureId`, `ExternalId`), y no empareja personas solo por el nombre (D-26). Nunca pisa lo que ya está en la base: lo que difiere sale como conflicto, y `aplicar` no hace nada si el lote o la base han cambiado desde la vista previa. Cada ejecución, también la que se niega, queda en `import_runs` (D-27).
- `cargar-bienes` reconoce a la persona por su código del Congreso en la legislatura del lote y exige que el nombre coincida; la declaración, por persona y fecha. Crea en borrador lo que falta y nunca cambia lo que ya está: una diferencia es un conflicto y no se guarda nada (D-42).
- `registrar-institucion` reconoce la institución por su enlace y la legislatura por su nombre dentro de ella, y nunca cambia lo que ya está: lo que difiere sale como conflicto. No toca una institución de demostración (D-31). `registrar-grupos` reconoce el grupo por su nombre en la legislatura y el partido por su `slug` o por su nombre, sin distinguir tildes ni mayúsculas, como la base; crea en borrador el partido que falta y tampoco cambia ni borra nada: un vínculo que el lote ya no trae, o uno nuevo en un grupo que ya estaba, sale como conflicto (D-32).
- `importar-municipios` reconoce cada municipio por su código INE y nunca cambia lo que ya está: lo que difiere sale como conflicto. Una fila mal formada para el lote entero (D-29).
- Una persona con un cargo importado no se publica hasta que `importar-diputados comprobar` registra que alguien abrió su ficha (`Position.CheckedOn`, D-27). Lo comprueba la API al publicar, no la base.

## Trampas y decisiones
- `MySql.EntityFrameworkCore` escribe `DateOnly` pero no sabe leerlo (devuelve `DateTime`): por eso el conversor de `MuninDbContext`. Pomelo, el otro proveedor, no tiene versión para EF Core 10 (`docs/decisiones.md`).
- El proveedor usa `UseMySQL` (con «SQL» en mayúsculas).
- Una clave única sobre `varchar(2048)` no cabe en un índice de MySQL con utf8mb4: las URL de las fuentes no son únicas en la base, y la carga de demo las busca en código.
- MySQL no hace transaccional el DDL: si una migración falla a medias, revisa la base antes de reintentar.
- Si un índice nuevo empieza por la columna de una clave foránea, EF quita primero el índice que tenía esa columna, y MySQL no lo deja (error 1553). Reordena a mano: en `Up`, crea el nuevo antes de quitar el viejo; en `Down`, al revés (`ImportacionDelCongreso`).
- El proveedor no sabe crear un índice `FULLTEXT` (genera un índice normal, que MySQL rechaza sobre `text`) ni traducir `EF.Functions.Match` con EF Core 10. El índice se crea con SQL en la migración y la búsqueda usa `FromSql` con `MATCH … AGAINST` y el patrón como parámetro (D-20).
- Al cambiar una columna existente, la migración que genera el proveedor no escribe su intercalación (`UseCollation`): sale un `MODIFY` sin `COLLATE` y la columna no cambia. Revisa el SQL y, si hace falta, escribe el `ALTER TABLE … MODIFY … COLLATE` a mano, en `Up` y en `Down` (`TemasYBusqueda`).
- `cargar-demo`, `crear-cuenta`, `importar-diputados`, `importar-municipios`, `registrar-institucion`, `registrar-grupos` y `cargar-bienes` cortan sus argumentos antes de pasarlos al host (los importadores, hasta el primero que empieza por «--», como `--MYSQL_DATABASE=…`): añade otros comandos de la misma forma, no como `--opciones`.
- `dotnet run --project` arranca la API en la carpeta del proyecto, no en la de quien lo lanza: una ruta relativa que recibe un comando no se resuelve desde la raíz. `importar-diputados`, `registrar-institucion`, `registrar-grupos` y `cargar-bienes` la buscan también desde la raíz del repositorio.
- Sin `AllowAnonymous`, la política por defecto también se aplica a lo que no casa con ninguna ruta: sin sesión, una ruta inexistente, un método no admitido o un `Content-Type` que la ruta no acepta dan 401, no 404, 405 o 415.
- El panel nunca cambia una fuente que ya existe: si los datos del formulario no coinciden con la actual, crea otra (`DirectoryEditing.Resolve`). Puede citarla otra fila, y su fecha de consulta vale para todo lo que la cita (D-18, D-24).
- `ExecuteUpdateAsync` no pasa por `SaveChanges`, así que `MuninDbContext` no pone `UpdatedAt`: ponlo en la misma orden (`AuthEndpoints.LogOut`).
- En `parties`, `people` y `statements`, `UpdatedAt` es el control de concurrencia: un guardado que leyó la fila antes de que otra petición la cambiara no la pisa (`DbUpdateConcurrencyException`, 409). El formulario envía además la versión que leyó (`updatedAt`) y `DirectoryEditing.CheckVersion` la compara antes de guardar. Un cambio por SQL en esas tablas también debe cambiar `UpdatedAt`, o un guardado del panel que ya la había leído lo pisará sin avisar (D-24 y D-25).
- `MuninDbContext` trunca `CreatedAt` y `UpdatedAt` a microsegundos, lo que guarda `datetime(6)`: así el `updatedAt` que devuelve un guardado es el mismo que leerá la página después, y la versión coincide.
- Un choque con un índice único llega como `DbUpdateException` con un `MySqlException` 1062 dentro, cuyo mensaje nombra el índice: `DirectoryEditing.Duplicate` lo traduce al campo. Cualquier otro error de la base se deja subir, en lugar de presentarlo como un dato que corregir.
- `PasswordHasher` y la autenticación vienen con el framework de ASP.NET Core (`Microsoft.AspNetCore.App`): no hace falta ningún paquete NuGet.

## Pruebas

Sigue la [verificación local](../docs/verificacion.md) y comprueba la aceptación contra la base local. Los [comandos de base de datos](../README.md#base-de-datos) y la skill `integrar-datos` cubren la preparación y las migraciones.

## Si cambias esta zona

Aplica la [tabla de documentación](../AGENTS.md#mantener-la-documentación). Si cambia la configuración, actualiza también `.env.example`, el arranque en `README.md` y «Configuración» en esta guía.

El comando cargar-votaciones y la lectura pública GET /votings usan la muestra de la XV descrita en [importación](../docs/importacion.md).

Posiciones de T14 en Panel/PolicyEndpoints.cs. GET /policies es pública. GET y POST /panel/policies y POST /panel/policies/{id} exigen sesión. Consulta [API](../docs/api.md#posiciones-por-tema).

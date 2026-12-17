# Modelo de datos

El esquema de MySQL tal como lo crean las migraciones de `api/ArchivoMunin.Api/Migrations/`. Las entidades están en `api/ArchivoMunin.Api/Model/Entities.cs` y su configuración en `api/ArchivoMunin.Api/MuninDbContext.cs`. Lo que significa cada término está en `docs/glosario.md`.

## Tablas
### `parties` — partidos
| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `Slug` | varchar(120) | Único. Se usa en `/partidos/[slug]`. Se genera del nombre y no cambia desde que se publica (D-24) |
| `Name` | varchar(200) | Único, sin distinguir tildes ni mayúsculas (la intercalación de la columna, `utf8mb4_0900_ai_ci`) |
| `ShortName` | varchar(40), nulo | Siglas. Únicas como el nombre; varias filas pueden no tenerlas |
| `Status` | varchar(20) | `Draft` o `Published` (como texto). Las filas que existían antes de T08 pasaron a `Draft` |
| `SourceId` | int, nulo | La fuente del nombre y las siglas. Foránea a `sources`, `RESTRICT`. Obligatoria si está publicado |
| `Reference` | varchar(200), nulo | Dónde está el dato dentro de la fuente |
| `IsDemo` | tinyint(1) | Dato ficticio |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | Los pone `MuninDbContext`. `UpdatedAt` es también el control de concurrencia del panel (D-24) |

Índices: `Slug`, `Name` y `ShortName` (únicos) y `SourceId`. Restricción `ck_parties_published_has_source`: `Status <> 'Published' OR SourceId IS NOT NULL` (D-24).

### `people` — personas
| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `Slug` | varchar(120) | Único. Se usa en `/politicos/[slug]` (T03). Como en `parties` |
| `FullName` | varchar(200) | No es único: dos personas pueden llamarse igual |
| `Status` | varchar(20) | Como en `parties` |
| `SourceId` | int, nulo | La fuente del nombre. Foránea a `sources`, `RESTRICT`. Obligatoria si está publicada |
| `Reference` | varchar(200), nulo | |
| `IsDemo` | tinyint(1) | |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | `UpdatedAt`, control de concurrencia como en `parties` |

Índices: `Slug` (único) y `SourceId`. Restricción `ck_people_published_has_source`, como la de `parties`.

### `sources` — fuentes
| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `Url` | varchar(2048) | El documento original. No es única en la base (no cabe en un índice) |
| `Title` | varchar(300) | |
| `Publisher` | varchar(200), nulo | Quién publica el documento |
| `PublishedOn` | date, nulo | Fecha del documento |
| `AccessedOn` | date | Fecha de consulta |
| `LastUpdatedOn` | date, nulo | Fecha de actualización: la última actualización de los datos según quien los publica, si la da. En lo importado del Congreso, el día (hora peninsular) del `lastModified` del fichero del que sale la fila (D-28). El panel no la escribe; en las demás fuentes queda vacía |
| `IsDemo` | tinyint(1) | |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

### `statements` — declaraciones
| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `PersonId` | int | Persona que habla. Foránea a `people`, `RESTRICT` |
| `SourceId` | int, nulo | Foránea a `sources`, `RESTRICT`. Obligatoria si está publicada |
| `Text` | text, intercalación `utf8mb4_es_0900_ai_ci` | La cita literal. La intercalación española la hereda el índice de texto completo: no distingue tildes ni mayúsculas, pero sí la ñ (D-20) |
| `StatedOn` | date | Fecha del hecho |
| `Reference` | varchar(200), nulo | Página, minuto o sección |
| `Status` | varchar(20) | `Draft`, `Published` o `Retired` (como texto). Una cita retirada no vuelve a otro estado (D-25); solo deshacer la migración `HistorialDeCambios` la devuelve a `Draft`, porque el modelo anterior no conoce `Retired` |
| `IsDemo` | tinyint(1) | |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | `UpdatedAt`, control de concurrencia como en `parties` (D-25) |

Índices:
- (`PersonId`, `StatedOn`), para la ficha de una persona, y `SourceId`.
- `IX_statements_Text`: índice `FULLTEXT` de InnoDB sobre `Text`, para la búsqueda (D-20). El proveedor de EF Core no lo genera como tal ni escribe la intercalación al cambiar la columna, así que la migración `TemasYBusqueda` hace las dos cosas con SQL.

Restricción `ck_statements_published_has_source`: `Status <> 'Published' OR SourceId IS NOT NULL`.

### `topics` — temas
El catálogo con el que se etiquetan las declaraciones (D-20). La migración `TemasYBusqueda` crea los tres primeros: vivienda, sanidad e impuestos. Quién los asigna y amplía está pendiente (`docs/decisiones.md`, «Pendiente»).

| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria. Los de la migración son 1, 2 y 3 |
| `Slug` | varchar(120) | Único. Se usa en `/buscar?tema=[slug]` |
| `Name` | varchar(100) | Único. «Vivienda» |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

### `statement_topics` — temas de cada declaración
| Columna | Tipo | Notas |
| --- | --- | --- |
| `StatementId` | int | Foránea a `statements`, `RESTRICT` |
| `TopicId` | int | Foránea a `topics`, `RESTRICT` |

Clave primaria (`StatementId`, `TopicId`): un tema no se repite en la misma cita. Índice `TopicId`, para filtrar por tema. Una declaración puede no tener ningún tema.

### `institutions` — instituciones
| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `Slug` | varchar(120) | Único. Identificador estable para URL y filtros |
| `Name` | varchar(200) | |
| `ShortName` | varchar(40), nulo | Nombre corto |
| `Scope` | varchar(20) | El ámbito: `State` (estatal) o `Regional` (autonómico), como texto. Las que había antes de CAN01 quedaron en `State` (D-31) |
| `Territory` | varchar(100), nulo | La comunidad autónoma de una autonómica: «Cantabria». Vacío en las estatales |
| `SourceId` | int, nulo | La fuente del nombre, el ámbito y el territorio. Foránea a `sources`, `RESTRICT`. Vacía en las que había antes de CAN01 y en la que da de alta `importar-diputados` |
| `Reference` | varchar(200), nulo | Dónde están esos datos dentro de la fuente |
| `IsDemo` | tinyint(1) | |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

Índices: `Slug` (único) y `SourceId`. Restricción `ck_institutions_regional_has_territory`: `Scope <> 'Regional' OR Territory IS NOT NULL`. Las da de alta `registrar-institucion` desde un lote con su fuente (`docs/instituciones.md`) o, la del Congreso, `importar-diputados`.

### `legislatures` — legislaturas
| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `InstitutionId` | int | Foránea a `institutions`, `RESTRICT` |
| `Name` | varchar(100) | «XV legislatura». Único dentro de su institución |
| `StartsOn` | date | Inicio |
| `EndsOn` | date, nulo | Fin; nulo mientras sigue abierta |
| `SourceId` | int, nulo | La fuente del nombre y de las fechas. Foránea a `sources`, `RESTRICT`. Vacía como en `institutions` (D-31) |
| `Reference` | varchar(200), nulo | Dónde están el nombre y las fechas dentro de la fuente |
| `IsDemo` | tinyint(1) | |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

Índices: (`InstitutionId`, `Name`), único, y `SourceId`. Restricción `ck_legislatures_dates`: el fin no es anterior al inicio.

### `parliamentary_groups` — grupos parlamentarios
| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `LegislatureId` | int | Foránea a `legislatures`, `RESTRICT`. Un grupo es de una legislatura |
| `Name` | varchar(200) | Único dentro de su legislatura |
| `ShortName` | varchar(40), nulo | Siglas o nombre corto |
| `StartsOn` | date, nulo | Desde cuándo existe, según su fuente. Nulo si no consta: vale el inicio de su legislatura (CAN02) |
| `EndsOn` | date, nulo | Hasta cuándo, si se disolvió antes del fin de su legislatura. Nulo si no consta |
| `SourceId` | int, nulo | La fuente del nombre y del periodo: el escrito de constitución en el boletín. Foránea a `sources`, `RESTRICT`. Vacía en los que da de alta `importar-diputados` (D-32) |
| `Reference` | varchar(200), nulo | Dónde están el nombre y el periodo dentro de la fuente |
| `IsDemo` | tinyint(1) | |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

Índices: (`LegislatureId`, `Name`), único, y `SourceId`. Restricción `ck_parliamentary_groups_dates`: el fin no es anterior al inicio. El grupo de una fecha solo se atribuye dentro del periodo del grupo, o de su legislatura si no consta (D-18, D-32).

### `parliamentary_group_parties` — partidos vinculados a un grupo
El partido de la lista por la que se eligieron los miembros de un grupo, cuando una fuente lo dice (CAN02, D-32). No es la pertenencia de nadie a un partido ni hace del grupo un partido: dos grupos de cámaras distintas vinculados al mismo partido siguen siendo dos grupos. Lo da de alta `registrar-grupos` (`docs/instituciones.md`).

| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `ParliamentaryGroupId` | int | Foránea a `parliamentary_groups`, `RESTRICT` |
| `PartyId` | int | Foránea a `parties`, `RESTRICT`. Puede estar en borrador |
| `SourceId` | int | La fuente del vínculo. Foránea a `sources`, `RESTRICT`. Obligatoria |
| `Reference` | varchar(200), nulo | Dónde lo dice, con su texto: «de la lista del Partido Popular» |
| `IsDemo` | tinyint(1) | |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

Índices: (`ParliamentaryGroupId`, `PartyId`), único, `PartyId` y `SourceId`.

### `positions` — cargos
| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `PersonId` | int | Foránea a `people`, `RESTRICT` |
| `LegislatureId` | int | Foránea a `legislatures`, `RESTRICT`. La institución es la de la legislatura |
| `Title` | varchar(120) | El cargo como lo nombra la fuente: «Diputada por Madrid» |
| `StartsOn` | date, nulo | Inicio; nulo si no consta en la fuente |
| `EndsOn` | date, nulo | Fin; nulo si la fuente no da fecha de fin |
| `ExternalId` | varchar(40), nulo | El identificador que da la institución al cargo, si se importó: en el Congreso, el `codParlamentario` del diputado en la legislatura (D-26); en el Parlamento de Cantabria, el final del enlace de su ficha (D-34) |
| `ElectoralList` | varchar(150), nulo | La formación electoral por la que se obtuvo el cargo, tal como figura en la fuente: un partido, una federación o una coalición. No es una pertenencia a un partido (D-26) |
| `CheckedOn` | date, nulo | En un cargo importado, el último día en que alguien abrió su ficha y la comparó con lo importado (`importar-diputados comprobar`). Nulo hasta entonces: la API no publica a la persona (D-27) |
| `SourceId` | int | Foránea a `sources`, `RESTRICT`. Obligatoria |
| `Reference` | varchar(200), nulo | Página, sección o registro dentro de la fuente |
| `IsDemo` | tinyint(1) | |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

Índices: (`PersonId`, `StartsOn`), `SourceId` y (`LegislatureId`, `ExternalId`), único: un identificador de la institución no se repite en una legislatura, y los cargos sin él (nulo) no chocan. Restricciones:
- `ck_positions_dates`: el fin no es anterior al inicio.
- `ck_positions_checked_imported`: solo un cargo importado (con `ExternalId`) tiene `CheckedOn`.

### `memberships` — pertenencias a un partido o a un grupo
| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `PersonId` | int | Foránea a `people`, `RESTRICT` |
| `PartyId` | int, nulo | Foránea a `parties`, `RESTRICT` |
| `ParliamentaryGroupId` | int, nulo | Foránea a `parliamentary_groups`, `RESTRICT` |
| `StartsOn` | date, nulo | Inicio; nulo si no consta (entonces no se atribuye a ningún acto) |
| `EndsOn` | date, nulo | Fin; nulo si la fuente no da fecha de fin (entonces cubre solo hasta la fecha de consulta de la fuente) |
| `SourceId` | int | Foránea a `sources`, `RESTRICT`. Obligatoria |
| `Reference` | varchar(200), nulo | Página, sección o registro dentro de la fuente |
| `IsDemo` | tinyint(1) | |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

Índices: (`PersonId`, `StartsOn`), `PartyId`, `ParliamentaryGroupId` y `SourceId`.
Restricciones:
- `ck_memberships_party_or_group`: exactamente uno de `PartyId` y `ParliamentaryGroupId`.
- `ck_memberships_dates`: el fin no es anterior al inicio.

### `accounts` — cuentas internas del panel
No son datos publicables: sin fuente ni `IsDemo`, y ninguna ruta pública las devuelve. Las crea el comando `crear-cuenta` (D-23).

| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `Username` | varchar(64) | Único. En minúsculas: letras sin tilde, cifras, «.», «_» y «-» |
| `PasswordHash` | varchar(255) | El hash PBKDF2 de `PasswordHasher`. Nunca la contraseña |
| `IsActive` | tinyint(1) | Una cuenta inactiva no entra y sus sesiones dejan de valer |
| `FailedLoginCount` | int | Fallos seguidos; vuelve a 0 al entrar, al bloquearse o al cambiar la contraseña |
| `LockedUntil` | datetime(6), UTC, nulo | Hasta cuándo no se puede entrar tras 5 fallos seguidos |
| `LastLoginAt` | datetime(6), UTC, nulo | La última entrada |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

Índice único: `Username`.

### `account_sessions` — sesiones del panel
| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `AccountId` | int | Foránea a `accounts`, `RESTRICT` |
| `TokenHash` | char(64) | Único. El SHA-256 del token en hexadecimal; el token solo lo tiene el navegador |
| `ExpiresAt` | datetime(6), UTC | Ocho horas después de entrar |
| `RevokedAt` | datetime(6), UTC, nulo | Cuándo se cerró o se anuló |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

Índices: `AccountId` y `TokenHash` (único). Las sesiones caducadas o cerradas se quedan en la tabla («Pendiente» en `docs/decisiones.md`).

El partido y el grupo de una fecha no se guardan en cada acto: se calculan con estos periodos, según la regla de D-18 (`docs/decisiones.md`).

### `revisions` — historial de cambios del panel
Cada cambio que el panel guarda en una cita, una persona, un partido (D-25), un concepto económico (T17, D-39) o una declaración de bienes (T20, D-42). No es un dato publicable: sin fuente ni `IsDemo`, y de él las rutas públicas solo dan la fecha de la última corrección de una cita.

| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria. Ordena los cambios |
| `StatementId`, `PersonId`, `PartyId`, `EconomicConceptId`, `AssetDeclarationId` | int, nulo | El registro que cambia: uno y solo uno. Foráneas, `RESTRICT` |
| `AccountId` | int | La cuenta que hizo el cambio. Foránea a `accounts`, `RESTRICT` |
| `Action` | varchar(20) | `Created`, `Edited`, `Published`, `Corrected` o `Retired` (como texto) |
| `Reason` | varchar(500), nulo | El motivo. Obligatorio en `Corrected` y `Retired` |
| `Changes` | json | Cada campo que cambió, con su valor antes y después: `{"text": {"before": …, "after": …}}` (`docs/api.md`) |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | Cuándo se hizo el cambio. Una entrada no se modifica |

Índices: `StatementId`, `PersonId`, `PartyId`, `EconomicConceptId`, `AssetDeclarationId` y `AccountId`. Restricciones:
- `ck_revisions_one_record`: exactamente uno de `StatementId`, `PersonId`, `PartyId`, `EconomicConceptId` y `AssetDeclarationId`.
- `ck_revisions_reason`: `Action NOT IN ('Corrected', 'Retired') OR Reason IS NOT NULL`.

Una corrección o una retirada puede responder a una solicitud de rectificación: la enlaza `rectification_requests.AppliedRevisionId` (T21).

`cargar-demo` borra las entradas de los registros de la demo al volver a cargarlos.

### `import_runs` — ejecuciones de `importar-diputados`
Cada vista previa, decisión, aplicación o comprobación con fecha, también la que no hizo nada (D-27). Es el registro de lo que cambian las importaciones, que no pasan por el historial del panel. No es un dato publicable: sin fuente ni `IsDemo`, y ninguna ruta lo devuelve.

| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria. Es el número de la vista previa que piden `decidir` y `aplicar` |
| `Action` | varchar(20) | `Preview`, `Decide`, `Apply` o `Check` (como texto) |
| `Folder` | varchar(500), nulo | La carpeta del lote, como se escribió |
| `InstitutionSlug` | varchar(120), nulo | El enlace de la institución del lote o del cargo comprobado (D-34). Las ejecuciones anteriores con legislatura son del Congreso |
| `LegislatureNumber` | int, nulo | El número de la legislatura del lote o del cargo comprobado |
| `AccessedOn` | date, nulo | El `accessedOn` del lote o, en una comprobación, el día en que se abrió la ficha |
| `BatchHash` | char(64), nulo | El SHA-256 de `lote.json` y de los tres ficheros, en hexadecimal: aplicar exige el mismo que en la vista previa |
| `PreviewRunId` | int, nulo | En una aplicación o una decisión, la vista previa a la que se refiere. Foránea a `import_runs`, `RESTRICT` |
| `ExitCode` | int | 0, nada pendiente; 2, quedan filas por revisar o sin importar; 1, no se hizo nada |
| `Error` | text, nulo | Por qué no se hizo nada, si fue así |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

Índice: `PreviewRunId`. Restricción `ck_import_runs_exit_code`: `ExitCode IN (0, 1, 2)`.

### `import_run_items` — cada fila de una ejecución
| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `RunId` | int | Foránea a `import_runs`, `RESTRICT` |
| `Origin` | varchar(200) | Dónde está la fila: «DiputadosActivos….json, fila 3» o, en una comprobación, «ficha del Congreso, XV legislatura» |
| `ExternalId` | varchar(40), nulo | El identificador de la fila (el `codParlamentario` o el enlace de la ficha), si se pudo leer |
| `Name` | varchar(200), nulo | El nombre de la fila, si se pudo leer |
| `Outcome` | varchar(20) | `New` (alta), `Match` (coincidencia), `Conflict`, `Held` (retenida), `Rejected`, `Linked` (unida a una persona que ya estaba) o `Checked` |
| `Detail` | text, nulo | Los problemas de una rechazada, las diferencias de un conflicto, el motivo de una retención, lo que se decidió sobre ella o la fecha de consulta que cambió |
| `PersonId` | int, nulo | La persona creada, la que ya estaba o la que tiene el mismo nombre. Foránea a `people`, `RESTRICT` |
| `Decision` | varchar(20), nulo | En una vista previa, la decisión vigente sobre una retenida; en una decisión, la que se tomó: `SamePerson` u `OtherPerson` |
| `DecisionPersonId` | int, nulo | Con `SamePerson`, la persona elegida. Foránea a `people`, `RESTRICT` |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | `UpdatedAt` cambia al decidir |

Índices: (`RunId`, `ExternalId`), `PersonId` y `DecisionPersonId`. Restricciones:
- `ck_import_run_items_decision`: solo se decide sobre una fila `Held`.
- `ck_import_run_items_decision_person`: `DecisionPersonId` va con `SamePerson`, y solo con él.

### `municipalities` — municipios
El catálogo de municipios de la relación oficial del INE (MUN01, D-29; `docs/municipios.md`). Solo territorio: no lleva cargos ni corporaciones. Ninguna ruta lo devuelve todavía.

| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `IneCode` | char(5) | Único. El código INE, provincia y municipio, como texto: `39075`. Sin el dígito de control |
| `Name` | varchar(200) | La denominación oficial, tal cual: «Astillero, El» |
| `Slug` | varchar(120) | Único. Se genera en el alta, con el artículo delante (`el-astillero`), y no cambia después |
| `ReferenceYear` | int | El año de la relación del INE (a 1 de enero) |
| `SourceId` | int | La relación del INE. Foránea a `sources`, `RESTRICT` |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

Índices: `IneCode` y `Slug` (únicos) y `SourceId`. Restricciones:
- `ck_municipalities_ine_code`: `IneCode REGEXP '^[0-9]{5}$'`.
- `ck_municipalities_reference_year`: `ReferenceYear BETWEEN 1900 AND 2999`.

### `economic_concepts` — conceptos económicos
Retribuciones, dietas e indemnizaciones tal como las da su fuente (T16, D-38). La entidad está en `api/ArchivoMunin.Api/Model/Economia.cs`. Desde T17 (D-39) tienen estado y versión: el panel las edita y `GET /economic-concepts` da solo las publicadas.

| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `Name` | varchar(200) | El concepto como lo nombra la fuente: «Asignación constitucional» |
| `Nature` | varchar(12) | `Scale` (baremo), `Declared` (cifra declarada) o `Paid` (pago documentado) |
| `InstitutionId` | int, nulo | Solo en un baremo: la institución donde rige. Foránea a `institutions`, `RESTRICT` |
| `Role` | varchar(120), nulo | Solo en un baremo: el cargo como lo nombra la norma, «Diputado». No es una fila de `positions` |
| `PositionId` | int, nulo | Solo en lo declarado o pagado: el cargo de la persona, y con él la persona. Foránea a `positions`, `RESTRICT` |
| `Amount` | decimal(12,2), nulo | El importe, si consta. Sin valor por defecto: si no consta queda nulo, nunca 0 |
| `Currency` | char(3), nulo | Código ISO 4217 en mayúsculas, `EUR`. Va si y solo si hay importe |
| `Unit` | varchar(16), nulo | A qué se refiere el importe: `Monthly`, `Yearly`, `Daily`, `PerSession`, `PerKilometre` u `OneOff` (pago puntual). Obligatoria con importe; nula si la fuente no la da |
| `StartsOn` | date, nulo | Desde cuándo rige o inicio del periodo al que se refiere; nulo si no consta |
| `EndsOn` | date, nulo | Fin de la vigencia o del periodo; nulo si no consta o sigue vigente |
| `SourceId` | int | Foránea a `sources`, `RESTRICT`. Obligatoria |
| `Reference` | varchar(200), nulo | Artículo, tabla o fila dentro de la fuente |
| `IsDemo` | tinyint(1) | |
| `Status` | varchar(16) | `Draft`, `Published` o `Retired` (T17). La migración `PublicacionDeConceptosEconomicos` deja en `Draft` lo que ya había |
| `Version` | int | Sube con cada cambio del panel. Control de concurrencia, como en `policies` |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

Índices: `InstitutionId`, `PositionId` y `SourceId`. Restricciones:
- `ck_economic_concepts_nature` y `ck_economic_concepts_unit`: solo los valores de la tabla.
- `ck_economic_concepts_scope`: un baremo lleva institución y cargo de la norma, y no lleva cargo de persona; lo declarado y lo pagado llevan el cargo de la persona, y no llevan institución ni cargo de la norma. Un mismo importe no cambia de naturaleza sin cambiar a quién se refiere.
- `ck_economic_concepts_amount`: un importe no es negativo y lleva su unidad.
- `ck_economic_concepts_currency`: hay moneda si y solo si hay importe, con tres letras mayúsculas.
- `ck_economic_concepts_dates`: el fin no es anterior al inicio.
- `ck_economic_concepts_status`: solo los tres estados.

Publicar exige una fuente que no sea de demostración; lo comprueba la API, porque MySQL no admite restricciones entre tablas. Lo mismo el periodo de lo declarado o pagado dentro del cargo (D-39).

### `asset_declarations` — declaraciones de bienes
Cada documento patrimonial que presenta una persona en una fecha (T19, D-41). Una fila por documento. Guarda lo que declara el documento, no el patrimonio actual. Las entidades están en `api/ArchivoMunin.Api/Model/Bienes.cs`.

| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `PersonId` | int | Quién declara. Foránea a `people`, `RESTRICT` |
| `DeclaredOn` | date | Fecha del documento |
| `Reason` | varchar(8), nulo | `Start` (inicio del mandato), `Change` (modificación) o `End` (cese). Nulo si el documento no lo dice |
| `SourceId` | int | El documento oficial. Foránea a `sources`, `RESTRICT`. Obligatoria |
| `Reference` | varchar(200), nulo | Boletín o página dentro de la fuente |
| `IsDemo` | tinyint(1) | |
| `Status` | varchar(16) | `Draft`, `Published` o `Retired`, como en `economic_concepts` |
| `Version` | int | Control de concurrencia, como en `economic_concepts` |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

Índices: (`PersonId`, `DeclaredOn`), único (una declaración por persona y fecha), y `SourceId`. Restricciones:
- `ck_asset_declarations_reason`: solo los tres motivos o nulo.
- `ck_asset_declarations_status`: solo los tres estados.

### `asset_declaration_items` — partidas de una declaración de bienes
Cada línea declarada, con su apartado, su alcance y su valor si consta (T19, D-41).

| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `AssetDeclarationId` | int | Foránea a `asset_declarations`, `RESTRICT` |
| `Position` | int | Orden en el documento |
| `Category` | varchar(16) | `RealEstate` (inmuebles), `Deposits` (depósitos), `Securities` (valores, acciones, fondos y seguros), `Vehicles` (vehículos, embarcaciones y aeronaves), `Debts` (deudas) u `Other` |
| `OwnershipRight` | varchar(16), nulo | Derecho declarado: `FullOwnership` (pleno dominio), `BareOwnership` (nuda propiedad), `Usufruct` (usufructo) u `Other`. Nulo si no consta |
| `SharePercent` | decimal(5,2), nulo | Porcentaje de titularidad, mayor que 0 y hasta 100. Nulo si no consta |
| `ValueStatus` | varchar(12) | `Reported` (valor informado) o `NotStated` (no consta). Obligatorio y sin valor por defecto |
| `Value` | decimal(14,2), nulo | La cifra de la fuente. Solo con `Reported`; nunca 0 por defecto |
| `Currency` | char(3), nulo | ISO 4217 en mayúsculas. Va si y solo si hay valor |
| `Reference` | varchar(200), nulo | Apartado y fila dentro del documento |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

Índice único (`AssetDeclarationId`, `Position`). Restricciones:
- `ck_asset_declaration_items_category` y `ck_asset_declaration_items_right`: solo los valores de la tabla.
- `ck_asset_declaration_items_share`: porcentaje mayor que 0 y hasta 100.
- `ck_asset_declaration_items_value`: `ValueStatus` es uno de los dos; hay valor si y solo si es `Reported`, y no es negativo. Un 0 solo entra como valor informado.
- `ck_asset_declaration_items_currency`: hay moneda si y solo si hay valor, con tres letras mayúsculas.

**Columnas que serían públicas.** De la declaración: `DeclaredOn`, `Reason`, `Reference` y la fuente (URL, título y fechas), además de la persona publicada. De cada partida: `Position`, `Category`, `OwnershipRight`, `SharePercent`, `ValueStatus`, `Value`, `Currency` y `Reference`. Ninguna tabla tiene direcciones, situación, referencias catastrales, matrículas, marcas o modelos, números de cuenta, entidades ni identificadores personales, y no hay campo descriptivo libre donde escribirlos. Si la revisión interna los necesita, quedan fuera de este esquema (D-41). `Reference` solo localiza la línea en el documento. Aún no hay rutas públicas: las abre T20.

### `rectification_requests` — solicitudes de rectificación
Cada petición de corregir o retirar un dato publicado que llega desde la web (T21, D-43). No es un dato publicable: ninguna ruta pública devuelve sus columnas.

| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria. Es el «n.º» de la solicitud en el panel |
| `StatementId`, `PolicyId`, `EconomicConceptId`, `AssetDeclarationId`, `PersonId`, `PartyId` | int, nulo | El dato al que se refiere: uno y solo uno. Foráneas, `RESTRICT` |
| `Reason` | varchar(2000) | Qué está mal y por qué, tal como llegó. Privado |
| `EvidenceUrl` | varchar(2048), nulo | La URL `http` o `https` que aporta quien la envía. Privada |
| `Contact` | varchar(200), nulo | Correo o teléfono opcional. Privado y borrado al resolver la solicitud |
| `Status` | varchar(12) | `Received` (recibida), `InReview` (en revisión), `Accepted` (aceptada) o `Rejected` (rechazada) |
| `EditorialNote` | varchar(500), nulo | La nota del equipo al resolverla |
| `AppliedRevisionId` | int, nulo | La corrección o retirada de `revisions` que responde a la solicitud. Foránea, `RESTRICT`, única |
| `AppliedPolicyRevisionId` | int, nulo | Lo mismo en una posición, de `policy_revisions`. Foránea, `RESTRICT`, única |
| `Version` | int | Control de concurrencia: sube con cada paso |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | Recepción y último paso |

Índices: cada foránea, `Status` y los dos únicos de los cambios aplicados (un cambio responde como mucho a una solicitud). Restricciones:
- `ck_rectification_requests_one_record`: exactamente uno de los seis datos.
- `ck_rectification_requests_status`: solo los cuatro estados.
- `ck_rectification_requests_resolution`: abierta, sin nota ni cambio aplicado; aceptada, con nota, sin contacto y con un cambio aplicado y solo uno; rechazada, con nota, sin contacto y sin cambio aplicado.

`cargar-demo` borra las solicitudes sobre datos de la demo, con su rastro.

### `rectification_events` — rastro de cada solicitud
Un paso de una solicitud: la recepción, el paso a revisión y la resolución (T21, D-43). Solo se ve en el panel.

| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria. Ordena el rastro |
| `RectificationRequestId` | int | Foránea a `rectification_requests`, `RESTRICT` |
| `Status` | varchar(12) | El estado al que pasa, como en la solicitud (`ck_rectification_events_status`) |
| `AccountId` | int, nulo | La cuenta que dio el paso. Nulo en la recepción, que llega desde la web. Foránea, `RESTRICT` |
| `Note` | varchar(500), nulo | La nota editorial de la resolución |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | Cuándo. Una entrada no se modifica |

## Relaciones
```
people, parties >── 0..1 sources              (la fuente del nombre)
people 1 ──< statements >── 0..1 sources
             statements >──< topics           (por statement_topics)
people 1 ──< positions >── 1 legislatures >── 1 institutions
institutions, legislatures >── 0..1 sources   (el nombre, el ámbito y las fechas)
people 1 ──< memberships >── 0..1 parties
             memberships >── 0..1 parliamentary_groups >── 1 legislatures
parliamentary_groups >──< parties              (por parliamentary_group_parties, con su fuente)
parliamentary_groups >── 0..1 sources          (el nombre y el periodo)
positions, memberships >── 1 sources
accounts 1 ──< account_sessions
statements, people, parties, economic_concepts, asset_declarations 1 ──< revisions >── 1 accounts
import_runs 1 ──< import_run_items >── 0..1 people   (la persona y la elegida)
import_runs >── 0..1 import_runs                    (la vista previa que aplica)
municipalities >── 1 sources                        (la relación del INE)
economic_concepts >── 0..1 institutions             (un baremo: institución y cargo de la norma)
economic_concepts >── 0..1 positions                (lo declarado o pagado: el cargo de la persona)
economic_concepts >── 1 sources
people 1 ──< asset_declarations >── 1 sources   (una por persona y fecha)
asset_declarations 1 ──< asset_declaration_items
statements, policies, economic_concepts, asset_declarations, people, parties 1 ──< rectification_requests
rectification_requests >── 0..1 revisions, 0..1 policy_revisions   (el cambio que la responde)
rectification_requests 1 ──< rectification_events >── 0..1 accounts
```

## Reglas del esquema
- **Solo migraciones.** Cada cambio es una migración nueva (skill `integrar-datos`); una que ya está en `main` no se edita.
- **Nombres.** Tablas en minúsculas y en plural (D-07 en `docs/decisiones.md`); columnas con el nombre de la propiedad.
- **Textos.** Siempre con longitud máxima, salvo los largos de verdad (`text`). Un índice sobre texto no puede superar 768 caracteres en utf8mb4.
- **Fechas.** `date` para las de calendario (`DateOnly`, con el conversor de D-03) y `datetime(6)` en UTC para las de alta y cambio.
- **Borrados.** Las foráneas son `RESTRICT`: no se borra una persona o una fuente con datos que dependan de ella. Retirar una cita es cambiar su estado a `Retired`, no borrarla (D-25).
- **Juego de caracteres.** La base usa utf8mb4 con `utf8mb4_0900_ai_ci`: las búsquedas no distinguen tildes ni mayúsculas.

## Lo que llega después
| Tarea | Cambio previsto |
| --- | --- |
| CAN04 | Cómo se registran «no adscrito» y «sin partido» (D-18, «Pendiente»), si el Parlamento de Cantabria los necesita |
| CAN01 | Cada acto vinculado a su institución, para elegir el grupo de esa cámara cuando una persona tiene grupo en dos (D-18) |
| T13 | Votaciones y votos |
| T14 y T15 | Programas y posiciones por tema, sobre el catálogo de `topics` |
| T18 | Retribuciones y dietas del Congreso sobre `economic_concepts` (T17 añadió estado, versión e historial) |
| T20 | Declaraciones de bienes oficiales del Congreso sobre `asset_declarations` (T19 creó el modelo), con su lectura pública |

## Votaciones de la XV (T13)

`votings` identifica cada punto votado por un slug único y la URL única del acta. Conserva expediente, propuesta, referencia, enlace al texto de la iniciativa, fecha de votación y consulta. `individual_votes` identifica el resultado por votación y cargo (clave única, relaciones restrictivas). El escaño sirve de referencia. Los resultados son Yes, No, Abstain y Absent. Una fila que falta no acredita ausencia.

## Posiciones editoriales (T14)

`policies` guarda tema, periodo, síntesis, estado y versión para concurrencia. Admite exactamente una fuente de programa con partido, fecha electoral y referencia, una cita con su versión o un voto individual. Las relaciones son restrictivas. `policy_revisions` guarda el texto y estado tras cada cambio, cuenta, instante UTC y motivo. La pareja posición y versión es única. El historial es privado.

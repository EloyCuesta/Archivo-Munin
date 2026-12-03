# Modelo de datos

El esquema de MySQL tal como lo crean las migraciones de `api/ArchivoMunin.Api/Migrations/`. Las entidades están en `api/ArchivoMunin.Api/Model/Entities.cs` y su configuración en `api/ArchivoMunin.Api/MuninDbContext.cs`. Lo que significa cada término está en `docs/glosario.md`.

## Tablas
### `parties` — partidos
| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `Slug` | varchar(120) | Único. Identificador estable para la URL |
| `Name` | varchar(200) | |
| `ShortName` | varchar(40), nulo | Siglas |
| `IsDemo` | tinyint(1) | Dato ficticio |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | Los pone `MuninDbContext` |

### `people` — personas
| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `Slug` | varchar(120) | Único. Se usa en `/politicos/[slug]` (T03) |
| `FullName` | varchar(200) | |
| `IsDemo` | tinyint(1) | |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

### `sources` — fuentes
| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `Url` | varchar(2048) | El documento original. No es única en la base (no cabe en un índice) |
| `Title` | varchar(300) | |
| `Publisher` | varchar(200), nulo | Quién publica el documento |
| `PublishedOn` | date, nulo | Fecha del documento |
| `AccessedOn` | date | Fecha de consulta |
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
| `Status` | varchar(20) | `Draft` o `Published` (como texto) |
| `IsDemo` | tinyint(1) | |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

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
| `IsDemo` | tinyint(1) | |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

### `legislatures` — legislaturas
| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `InstitutionId` | int | Foránea a `institutions`, `RESTRICT` |
| `Name` | varchar(100) | «XV legislatura». Único dentro de su institución |
| `StartsOn` | date | Inicio |
| `EndsOn` | date, nulo | Fin; nulo mientras sigue abierta |
| `IsDemo` | tinyint(1) | |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

Restricción `ck_legislatures_dates`: el fin no es anterior al inicio.

### `parliamentary_groups` — grupos parlamentarios
| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `LegislatureId` | int | Foránea a `legislatures`, `RESTRICT`. Un grupo es de una legislatura |
| `Name` | varchar(200) | Único dentro de su legislatura |
| `ShortName` | varchar(40), nulo | Siglas o nombre corto |
| `IsDemo` | tinyint(1) | |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

### `positions` — cargos
| Columna | Tipo | Notas |
| --- | --- | --- |
| `Id` | int, autoincremental | Clave primaria |
| `PersonId` | int | Foránea a `people`, `RESTRICT` |
| `LegislatureId` | int | Foránea a `legislatures`, `RESTRICT`. La institución es la de la legislatura |
| `Title` | varchar(120) | El cargo como lo nombra la fuente: «Diputada» |
| `StartsOn` | date, nulo | Inicio; nulo si no consta en la fuente |
| `EndsOn` | date, nulo | Fin; nulo si la fuente no da fecha de fin |
| `SourceId` | int | Foránea a `sources`, `RESTRICT`. Obligatoria |
| `Reference` | varchar(200), nulo | Página, sección o registro dentro de la fuente |
| `IsDemo` | tinyint(1) | |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

Índices: (`PersonId`, `StartsOn`), `LegislatureId` y `SourceId`. Restricción `ck_positions_dates`: el fin no es anterior al inicio.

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

El partido y el grupo de una fecha no se guardan en cada acto: se calculan con estos periodos, según la regla de D-18 (`docs/decisiones.md`).

## Relaciones
```
people 1 ──< statements >── 0..1 sources
             statements >──< topics           (por statement_topics)
people 1 ──< positions >── 1 legislatures >── 1 institutions
people 1 ──< memberships >── 0..1 parties
             memberships >── 0..1 parliamentary_groups >── 1 legislatures
positions, memberships >── 1 sources
```

## Reglas del esquema
- **Solo migraciones.** Cada cambio es una migración nueva (skill `nueva-migracion`); una que ya está en `main` no se edita.
- **Nombres.** Tablas en minúsculas y en plural (D-07 en `docs/decisiones.md`); columnas con el nombre de la propiedad.
- **Textos.** Siempre con longitud máxima, salvo los largos de verdad (`text`). Un índice sobre texto no puede superar 768 caracteres en utf8mb4.
- **Fechas.** `date` para las de calendario (`DateOnly`, con el conversor de D-03) y `datetime(6)` en UTC para las de alta y cambio.
- **Borrados.** Las foráneas son `RESTRICT`: no se borra una persona o una fuente con datos que dependan de ella. Retirar un dato (T09) es cambiar su estado, no borrarlo.
- **Juego de caracteres.** La base usa utf8mb4 con `utf8mb4_0900_ai_ci`: las búsquedas no distinguen tildes ni mayúsculas.

## Lo que llega después
| Tarea | Cambio previsto |
| --- | --- |
| T07 a T09 | Cuentas internas, autor, retirada e historial de correcciones. Según D-18, la revisión de cargos y pertenencias antes de publicarlas (hoy no tienen borrador), la validación de solapes y periodos fuera de la legislatura, y el registro de los cambios de periodo, porque cambian el grupo que muestran citas ya publicadas |
| T10 y T11 | Identificador y URL de origen de los datos importados, lotes de importación. Cómo se registran «no adscrito» y «sin partido» (D-18, «Pendiente») |
| CAN01 | Cada acto vinculado a su institución, para elegir el grupo de esa cámara cuando una persona tiene grupo en dos (D-18) |
| T13 | Votaciones y votos |
| T14 y T15 | Programas y posiciones por tema, sobre el catálogo de `topics` |
| T16 a T18 | Conceptos económicos con importe decimal, moneda, periodo y naturaleza |
| T19 y T20 | Declaraciones de bienes fechadas, por categorías |
| T21 | Rectificaciones |

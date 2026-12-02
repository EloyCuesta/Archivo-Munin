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
| `Text` | text | La cita literal |
| `StatedOn` | date | Fecha del hecho |
| `Reference` | varchar(200), nulo | Página, minuto o sección |
| `Status` | varchar(20) | `Draft` o `Published` (como texto) |
| `IsDemo` | tinyint(1) | |
| `CreatedAt`, `UpdatedAt` | datetime(6), UTC | |

Índices: (`PersonId`, `StatedOn`) para la ficha de una persona y `SourceId`.
Restricción `ck_statements_published_has_source`: `Status <> 'Published' OR SourceId IS NOT NULL`.

## Relaciones
```
people 1 ──< statements >── 0..1 sources
parties (aún sin relación: la pertenencia con fechas llega en T04)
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
| T04 | Instituciones, legislaturas, cargos y pertenencias a partido o grupo con intervalos de fechas |
| T06 | Temas de las declaraciones e índice de texto completo |
| T07 a T09 | Cuentas internas, autor, retirada e historial de correcciones |
| T10 y T11 | Identificador y URL de origen de los datos importados, lotes de importación |
| T13 | Votaciones y votos |
| T14 y T15 | Programas y posiciones por tema |
| T16 a T18 | Conceptos económicos con importe decimal, moneda, periodo y naturaleza |
| T19 y T20 | Declaraciones de bienes fechadas, por categorías |
| T21 | Rectificaciones |

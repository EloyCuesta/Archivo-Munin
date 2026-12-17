# API

El contrato de la API: rutas, cuerpos, errores y códigos. La implementación está en `api/` (`api/AGENTS.md`); el cliente de la web, en `web/lib/`.

## Convenciones
- **Base.** `http://localhost:5080` en desarrollo. La web la configura con `API_URL`.
- **Formato.** JSON en UTF-8 con propiedades en camelCase (`fullName`, `statedOn`).
- **Fechas.** Las de calendario, como texto `AAAA-MM-DD` (`"2026-01-15"`). Las de alta y cambio no salen en las rutas públicas, salvo el día de la última corrección de una cita (`correctedOn`), como fecha de calendario de la España peninsular. En las del panel, `updatedAt` y la fecha de cada cambio del historial (`createdAt`) van en ISO 8601 y UTC.
- **Nulos.** Un dato que falta llega como `null`, nunca como cadena vacía ni como 0 (`docs/fuentes-y-evidencias.md`).
- **Solo lo publicado.** Las rutas públicas no devuelven borradores, datos retirados ni campos internos. Una persona o un partido en borrador no existen para ellas, y tampoco lo que depende de ellos: las citas de esa persona o su pertenencia a ese partido (D-24).
- **Demo.** Cada objeto con datos lleva `isDemo`; la web lo usa para avisar de que es ficticio.
- **Sesión.** Las rutas públicas (`/health`, `/people`, `/parties`, `/topics` y `/statements`) se leen sin sesión. Sin sesión solo escriben `POST /auth/login` y `POST /rectifications` (D-43). Las demás exigen la de una cuenta del panel, también las que aún no existen: la API está cerrada por defecto (D-23). Ver «Autenticación».

## Autenticación
- **Entrar.** `POST /auth/login` con el usuario y la contraseña devuelve un token. Se crea una cuenta con `crear-cuenta` (`api/AGENTS.md`).
- **Usar la sesión.** Cada petición lleva el token en la cabecera `Authorization: Bearer <token>`. La web lo hace desde el servidor; el navegador nunca llama a la API.
- **Caducidad.** Una sesión dura 8 horas desde que se abre. `POST /auth/logout` la anula antes; también la anulan cambiar la contraseña de la cuenta o desactivarla.
- **Sin sesión.** Una ruta que la exige responde 401 con `WWW-Authenticate: Bearer`. Sin token, el `title` es «Hace falta una sesión»; con uno que no vale, o que ha caducado o se ha cerrado, es «La sesión no vale» y la cabecera añade `error="invalid_token"`.

## Errores
Siguen el estándar Problem Details (RFC 9457) con `Content-Type: application/problem+json` y el texto en español:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "No encontrado",
  "status": 404,
  "detail": "No hay ninguna persona con el identificador «no-existe»."
}
```

| Código | Cuándo |
| --- | --- |
| 400 | Una búsqueda con un filtro mal escrito (`GET /statements`): el `detail` dice cuál y cómo escribirlo. Un formulario del panel, o una solicitud de rectificación, con datos que no valen: el problema de cada campo va en `errors` (ver «Panel») |
| 401 | Falta la sesión o no vale (ver «Autenticación»), o `POST /auth/login` no ha podido abrirla. Sin sesión, también una ruta o un método que no existen: la API no dice qué existe a quien no ha entrado |
| 404 | El recurso no existe o el identificador no tiene un formato válido |
| 405 | Con sesión, un método que la ruta no admite |
| 409 | Un guardado, una publicación o una retirada del panel sobre un registro que otra petición ha cambiado desde que el formulario lo leyó o mientras tanto, o un cambio en una cita retirada (ver «Panel») |
| 413 | `POST /auth/login` con un cuerpo de más de 4 KB, `POST /rectifications` con uno de más de 8 KB, o una ruta del panel con uno de más de 64 KB |
| 429 | Más de 20 solicitudes de rectificación en una hora desde la misma dirección (ver `POST /rectifications`) |
| 503 | `/health` no llega a la base de datos |

## Rutas
### `GET /health`
Comprueba que la API responde y llega a MySQL.

| Respuesta | Cuerpo |
| --- | --- |
| 200 | `{"status":"ok","database":"ok"}` |
| 503 | `{"status":"degraded","database":"unreachable"}`. El motivo va al registro de la API |

### `GET /people`
Las personas publicadas, ordenadas por nombre completo en orden alfabético español (la ñ, tras la n; sin distinguir acentos ni mayúsculas) y por `slug` si coinciden. El mismo orden para todas: ninguna se destaca.

Dos filtros opcionales, que se combinan (CAN01, D-31). Vacíos, cuentan como ausentes:

| Parámetro | Qué deja |
| --- | --- |
| `institution` | Las que tienen algún cargo en la institución con ese identificador: `parlamento-de-cantabria`, `congreso-de-los-diputados`. Es el `institutionSlug` de los cargos de la ficha. Un formato imposible o una institución que no existe dan `[]` |
| `on` | Las que tienen un cargo que cubre ese día (AAAA-MM-DD). Con `institution`, un cargo en esa institución. Un cargo cubre un día con la regla de las pertenencias (D-18): necesita su inicio; sin fin, llega hasta la fecha de consulta de su fuente; y siempre dentro de su legislatura |

Así, `?institution=parlamento-de-cantabria&on=2026-12-01` son las personas con un cargo en el Parlamento de Cantabria ese día, y no las que solo lo tuvieron en el Congreso.

```json
[
  { "slug": "persona-demo", "fullName": "Persona Demo (ficticia)", "isDemo": true }
]
```

| Código | Cuándo |
| --- | --- |
| 200 | Siempre que llegue a la base. Sin personas, o sin ninguna que cumpla los filtros, `[]` |
| 400 | `on` no es una fecha AAAA-MM-DD. Cuerpo `ProblemDetails` |

### `GET /people/{slug}`
La ficha pública de una persona publicada con:
- la fuente de su nombre (`source`) y su referencia (`reference`), como en las declaraciones (D-24);
- sus cargos;
- sus pertenencias a partidos y grupos;
- sus declaraciones publicadas, de la más reciente a la más antigua, cada una con su fuente y con el grupo y el partido que tenía la persona ese día.

Cargos y pertenencias van del inicio más reciente al más antiguo; los que no tienen fecha de inicio, al final.

- `slug`: minúsculas, dígitos y guiones, hasta 120 caracteres. Otro formato responde 404 sin consultar la base.
- Las declaraciones en borrador no aparecen. Una publicada siempre tiene fuente (lo garantiza la base).
- El grupo y el partido de una declaración se calculan con los periodos de `memberships`, según la regla de D-18 (`docs/decisiones.md`). Llegan con su estado:
  - `documented` y la pertenencia que los acredita;
  - `missing` si no consta ninguna;
  - `conflict` si constan varias del mismo tipo a la vez con grupos o partidos distintos. Si coinciden, es `documented` con la que empezó más tarde.

Ejemplo con la demo, recortado: un cargo de los tres, una pertenencia de las cuatro y una declaración de las tres publicadas.

```json
{
  "slug": "persona-demo",
  "fullName": "Persona Demo (ficticia)",
  "isDemo": true,
  "source": {
    "url": "https://example.org/demo/registro-de-diputados-ficticio",
    "title": "Registro de diputados de ejemplo (demo, documento ficticio)",
    "publisher": "Asamblea Demo (ficticia)",
    "publishedOn": null,
    "accessedOn": "2026-12-03",
    "lastUpdatedOn": null,
    "isDemo": true
  },
  "reference": "Ficha 1 (referencia de ejemplo)",
  "positions": [
    {
      "title": "Diputada (demo)",
      "institution": "Asamblea Demo (ficticia)",
      "institutionSlug": "asamblea-demo",
      "legislature": "II legislatura (demo)",
      "startsOn": "2026-01-10",
      "endsOn": null,
      "reference": "Sección II (referencia de ejemplo)",
      "isDemo": true,
      "source": {
        "url": "https://example.org/demo/registro-de-diputados-ficticio",
        "title": "Registro de diputados de ejemplo (demo, documento ficticio)",
        "publisher": "Asamblea Demo (ficticia)",
        "publishedOn": null,
        "accessedOn": "2026-12-03",
        "lastUpdatedOn": null,
        "isDemo": true
      }
    }
  ],
  "memberships": [
    {
      "kind": "group",
      "party": null,
      "parliamentaryGroup": {
        "name": "Grupo Demo Uno (ficticio)",
        "shortName": "GDU (demo)",
        "institution": "Asamblea Demo (ficticia)",
        "legislature": "II legislatura (demo)",
        "isDemo": true
      },
      "startsOn": "2026-01-10",
      "endsOn": "2026-02-28",
      "reference": "Grupos, alta y baja (referencia de ejemplo)",
      "isDemo": true,
      "source": {
        "url": "https://example.org/demo/registro-de-diputados-ficticio",
        "title": "Registro de diputados de ejemplo (demo, documento ficticio)",
        "publisher": "Asamblea Demo (ficticia)",
        "publishedOn": null,
        "accessedOn": "2026-12-03",
        "lastUpdatedOn": null,
        "isDemo": true
      }
    }
  ],
  "statements": [
    {
      "id": 1,
      "text": "Cita de ejemplo (demo): este texto es ficticio y sirve para probar la ficha pública.",
      "statedOn": "2026-01-15",
      "reference": "Página 12 (referencia de ejemplo)",
      "isDemo": true,
      "source": {
        "url": "https://example.org/demo/diario-de-sesiones-ficticio",
        "title": "Diario de Sesiones de ejemplo (demo, documento ficticio)",
        "publisher": "Fuente de ejemplo (demo)",
        "publishedOn": "2026-01-15",
        "accessedOn": "2026-12-02",
        "lastUpdatedOn": null,
        "isDemo": true
      },
      "parliamentaryGroup": {
        "status": "documented",
        "membership": { "kind": "group", "parliamentaryGroup": { "name": "Grupo Demo Uno (ficticio)" } }
      },
      "party": {
        "status": "documented",
        "membership": { "kind": "party", "party": { "name": "Partido Demo (ficticio)" } }
      },
      "topics": [{ "slug": "vivienda", "name": "Vivienda" }],
      "correctedOn": null
    }
  ]
}
```

En el ejemplo, las dos `membership` de la declaración están recortadas: llegan completas, igual que en `memberships[]`, con su periodo, su referencia y su fuente.

| Campo | Tipo | Notas |
| --- | --- | --- |
| `positions[].title` | texto | El cargo como lo nombra la fuente |
| `positions[].institution`, `positions[].legislature` | texto | Dónde y en qué legislatura |
| `positions[].institutionSlug` | texto | El identificador de la institución, el del filtro `institution` de `GET /people` (CAN01) |
| `positions[].startsOn`, `positions[].endsOn` | fecha o `null` | Periodo; `null` si no consta en la fuente |
| `memberships[].kind` | `"party"` o `"group"` | Llega `party` o `parliamentaryGroup`; el otro es `null` |
| `memberships[].startsOn`, `memberships[].endsOn` | fecha o `null` | Periodo; `null` si no consta en la fuente |
| `parliamentaryGroup.institution`, `parliamentaryGroup.legislature` | texto | La institución y la legislatura del grupo |
| `statements[].statedOn` | fecha | Fecha del hecho |
| `statements[].parliamentaryGroup`, `statements[].party` | objeto | El grupo y el partido de esa fecha. Nunca `null` |
| `….status` | `"documented"`, `"missing"` o `"conflict"` | Acreditado, no consta ninguna pertenencia o constan varias a la vez |
| `….membership` | pertenencia o `null` | Con `documented`, la pertenencia que lo acredita (como en `memberships[]`); si no, `null` |
| `statements[].topics` | lista | Sus temas, como en `GET /topics`, por nombre. Puede estar vacía |
| `statements[].correctedOn` | fecha o `null` | El día (hora peninsular) de su última corrección en el archivo, o `null` si no se ha corregido desde que se publicó. Lo que cambió y su motivo no salen: quedan en el historial del panel (D-25) |
| `…reference` | texto o `null` | Página, minuto o sección dentro de la fuente |
| `…source.publisher` | texto o `null` | Quién publica el documento |
| `…source.publishedOn` | fecha o `null` | Fecha del documento |
| `…source.accessedOn` | fecha | Fecha de consulta |
| `…source.lastUpdatedOn` | fecha o `null` | Fecha de actualización: la última actualización de los datos según quien los publica, si la da. En lo importado del Congreso, la de los ficheros abiertos de los que sale, que su aviso legal pide mencionar (D-28); en lo demás, `null` |

| Código | Cuándo |
| --- | --- |
| 200 | La persona existe (puede no tener declaraciones publicadas: `statements` vacío) |
| 404 | No existe, está en borrador o el `slug` no es válido |

### `GET /parties`
Todos los partidos publicados, ordenados por nombre, en el mismo orden alfabético que `GET /people`.

```json
[
  { "slug": "partido-demo", "name": "Partido Demo (ficticio)", "shortName": "DEMO", "isDemo": true }
]
```

| Código | Cuándo |
| --- | --- |
| 200 | Siempre que llegue a la base. Sin partidos, `[]` |

### `GET /parties/{slug}`
La ficha pública de un partido publicado, con la fuente de su nombre y sus siglas (`source` y `reference`, D-24) y las personas publicadas cuya pertenencia a él consta en la fuente oficial de su cargo (D-18 en `docs/decisiones.md`). No es una lista de afiliados. Las personas van por nombre, en el mismo orden alfabético que `GET /people`; los periodos de cada una, del inicio más reciente al más antiguo, y los que no tienen fecha de inicio, al final. El `slug` sigue las mismas reglas que en `GET /people/{slug}`.

```json
{
  "slug": "partido-demo",
  "name": "Partido Demo (ficticio)",
  "shortName": "DEMO",
  "isDemo": true,
  "source": {
    "url": "https://example.org/demo/registro-de-partidos-ficticio",
    "title": "Registro de partidos de ejemplo (demo, documento ficticio)",
    "publisher": "Administración Demo (ficticia)",
    "publishedOn": null,
    "accessedOn": "2026-12-04",
    "lastUpdatedOn": null,
    "isDemo": true
  },
  "reference": "Inscripción 1 (referencia de ejemplo)",
  "people": [
    {
      "person": { "slug": "persona-demo", "fullName": "Persona Demo (ficticia)", "isDemo": true },
      "periods": [
        {
          "startsOn": "2025-01-13",
          "endsOn": null,
          "reference": "Partido (referencia de ejemplo)",
          "isDemo": true,
          "source": {
            "url": "https://example.org/demo/registro-de-diputados-ficticio",
            "title": "Registro de diputados de ejemplo (demo, documento ficticio)",
            "publisher": "Asamblea Demo (ficticia)",
            "publishedOn": null,
            "accessedOn": "2026-12-03",
            "lastUpdatedOn": null,
            "isDemo": true
          }
        }
      ]
    }
  ]
}
```

| Campo | Tipo | Notas |
| --- | --- | --- |
| `shortName` | texto o `null` | Siglas, si las tiene |
| `source` | objeto | La fuente del nombre y las siglas. Un partido publicado siempre la tiene (lo garantiza la base) |
| `reference` | texto o `null` | Dónde está el dato dentro de la fuente |
| `people[].person` | objeto | La persona, como en `GET /people` |
| `people[].periods[]` | lista | Cada pertenencia de esa persona al partido, con su periodo, su referencia y su fuente, como en `memberships[]` de la ficha de persona |

| Código | Cuándo |
| --- | --- |
| 200 | El partido existe (puede no tener personas: `people` vacío) |
| 404 | No existe, está en borrador o el `slug` no es válido |

### `GET /institutions`
Las instituciones, ordenadas por nombre en el mismo orden alfabético que `GET /people`, con su ámbito (`state`, estatal, o `regional`, autonómica) y su territorio (D-31). Desde CAN03 (D-33).

| Parámetro | Qué filtra |
| --- | --- |
| `scope` | `state` o `regional`: solo las de ese ámbito. Vacío, todas |

```json
[
  { "slug": "parlamento-de-cantabria", "name": "Parlamento de Cantabria", "shortName": null, "scope": "regional", "territory": "Cantabria", "isDemo": false }
]
```

| Código | Cuándo |
| --- | --- |
| 200 | Siempre que llegue a la base. Sin instituciones, `[]` |
| 400 | `scope` no es `state` ni `regional` |

### `GET /institutions/{slug}`
La ficha pública de una institución (CAN03, D-33): la fuente de su nombre (`source`, `reference`; null en las que no la tienen, como el Congreso), sus legislaturas de la más reciente a la más antigua y, en cada una, sus grupos por nombre con su periodo, su fuente y el partido de su lista (D-32). Solo sale un partido publicado: `unpublishedParties` cuenta los vínculos cuyo partido sigue en borrador, que no salen. Después, las personas publicadas con un cargo en esta institución, por nombre, con esos cargos del inicio más reciente al más antiguo. Ningún cargo de otra institución. El `slug` sigue las mismas reglas que en `GET /people/{slug}`.

```json
{
  "slug": "parlamento-autonomico-demo",
  "name": "Parlamento Autonómico Demo (ficticio)",
  "shortName": "Parlamento Demo",
  "scope": "regional",
  "territory": "Comunidad Demo (ficticia)",
  "isDemo": true,
  "source": { "url": "https://example.org/…", "title": "Registro de diputados autonómicos de ejemplo (demo, documento ficticio)", "publisher": null, "publishedOn": null, "accessedOn": "2026-12-09", "lastUpdatedOn": null, "isDemo": true },
  "reference": "Portada (referencia de ejemplo)",
  "legislatures": [
    {
      "name": "I legislatura autonómica (demo)", "startsOn": "2023-06-01", "endsOn": null, "reference": "…", "isDemo": true, "source": { "…": "…" },
      "groups": [
        {
          "name": "Grupo Autonómico Demo (ficticio)", "shortName": "GAD (demo)", "startsOn": "2023-06-10", "endsOn": null, "reference": "…", "isDemo": true, "source": { "…": "…" },
          "parties": [ { "party": { "slug": "partido-demo", "name": "Partido Demo (ficticio)", "shortName": "DEMO", "isDemo": true }, "reference": "…", "isDemo": true, "source": { "…": "…" } } ],
          "unpublishedParties": 0
        }
      ]
    }
  ],
  "people": [
    {
      "person": { "slug": "persona-demo", "fullName": "Persona Demo (ficticia)", "isDemo": true },
      "positions": [ { "title": "Diputada autonómica (demo)", "legislature": "I legislatura autonómica (demo)", "startsOn": "2023-06-01", "endsOn": "2024-12-20", "reference": "…", "isDemo": true, "source": { "…": "…" } } ]
    }
  ]
}
```

| Código | Cuándo |
| --- | --- |
| 200 | La institución existe (puede no tener legislaturas, grupos ni personas: listas vacías) |
| 404 | No existe o el `slug` no es válido |

### `GET /topics`
El catálogo de temas con que se etiquetan las declaraciones, por nombre, en el mismo orden alfabético que `GET /people`. No lleva `isDemo` (D-20).

```json
[
  { "slug": "impuestos", "name": "Impuestos" },
  { "slug": "sanidad", "name": "Sanidad" },
  { "slug": "vivienda", "name": "Vivienda" }
]
```

| Código | Cuándo |
| --- | --- |
| 200 | Siempre que llegue a la base |

### `GET /economic-concepts`
Los conceptos económicos publicados (T17, D-38 y D-39): con `institution`, los baremos de esa institución; con `person`, las cifras declaradas y los pagos documentados de esa persona por sus cargos, si la persona está publicada. Hace falta uno de los dos, no ambos. Un borrador o un concepto retirado nunca sale. No suma ni calcula totales: cada fila es la cifra que da su fuente. Llegan por cargo, por naturaleza y de la vigencia más reciente a la más antigua.

```json
[
  {
    "id": 2,
    "name": "Dieta por asistencia a sesión (demo)",
    "nature": "scale",
    "institution": { "slug": "asamblea-demo", "name": "Asamblea Demo (ficticia)", "shortName": "Asamblea Demo", "isDemo": true },
    "role": "Diputado o diputada (demo)",
    "position": null,
    "amount": null,
    "currency": null,
    "unit": "perSession",
    "startsOn": "2026-01-10",
    "endsOn": null,
    "source": { "url": "https://example.org/demo/baremo-de-retribuciones-ficticio", "title": "…", "publisher": "…", "publishedOn": null, "accessedOn": "2026-12-13", "lastUpdatedOn": null, "isDemo": true },
    "reference": "Artículo 5, sin cuantía (referencia de ejemplo)",
    "isDemo": true
  }
]
```

| Campo | Notas |
| --- | --- |
| `nature` | `scale` (baremo: lo que corresponde al cargo según la norma), `declared` (cifra declarada por la persona) o `paid` (pago documentado) |
| `institution` | La institución donde rige el baremo o, en lo declarado o pagado, la del cargo de la persona |
| `role` | Solo en un baremo: el cargo como lo nombra la norma. `null` en lo demás |
| `position` | Solo en lo declarado o pagado: `title`, `legislature`, `startsOn`, `endsOn` y `person` (`slug`, `fullName`, `isDemo`). `null` en un baremo |
| `amount` | Número con dos decimales, o `null` si la fuente no da la cuantía: nunca 0 |
| `currency` | ISO 4217 (`EUR`). Llega si y solo si hay importe |
| `unit` | `monthly`, `yearly`, `daily`, `perSession`, `perKilometre`, `oneOff` o `null` si no hay importe y la fuente no la da |
| `startsOn`, `endsOn` | Vigencia de un baremo, o periodo al que se refiere lo declarado o pagado. `null` si no consta |

| Código | Cuándo |
| --- | --- |
| 200 | Siempre que llegue a la base. Una institución o una persona sin conceptos publicados, o que no existe, da `[]` |
| 400 | Falta el filtro, llegan los dos o el enlace no tiene un formato válido |

### `GET /asset-declarations`
Las declaraciones de bienes publicadas de una persona publicada (T20, D-41 y D-42), de la más reciente a la más antigua, con sus partidas en el orden del documento. Un borrador o una declaración retirada nunca sale. No suma ni calcula totales: cada valor es el que da el documento.

```json
[
  {
    "id": 3,
    "declaredOn": "2025-12-03",
    "reason": null,
    "source": { "url": "https://www.congreso.es/docbienes/…pdf", "title": "Declaración de bienes y rentas de …", "publisher": "Congreso de los Diputados", "publishedOn": "2025-12-03", "accessedOn": "2026-12-17", "lastUpdatedOn": null, "isDemo": false },
    "reference": "Registro de Intereses, libro II, bienes n.º 525",
    "isDemo": false,
    "items": [
      { "position": 1, "category": "realEstate", "ownershipRight": "fullOwnership", "sharePercent": 100, "valueStatus": "notStated", "value": null, "currency": null, "reference": "Página 2 · Bienes inmuebles de naturaleza urbana, fila 1" },
      { "position": 2, "category": "deposits", "ownershipRight": null, "sharePercent": null, "valueStatus": "reported", "value": 29747.00, "currency": "EUR", "reference": "Página 2 · Depósitos, fila 1" }
    ]
  }
]
```

| Campo | Notas |
| --- | --- |
| `reason` | `start` (toma de posesión), `change` (modificación), `end` (cese) o `null` si el documento marca «Otra causa» o no lo indica |
| `category` | `realEstate`, `deposits`, `securities`, `vehicles`, `debts` u `other` |
| `ownershipRight` | `fullOwnership`, `bareOwnership`, `usufruct`, `other` o `null` si no consta |
| `sharePercent` | Porcentaje de titularidad, mayor que 0 y hasta 100, o `null` |
| `valueStatus` | `reported` si el documento da la cifra; `notStated` si no, y entonces `value` y `currency` son `null`: nunca 0. En una deuda, la cifra es el saldo pendiente |
| `reference` | Dónde está la partida en el documento. Nunca lleva direcciones, matrículas, cuentas ni entidades |

| Código | Cuándo |
| --- | --- |
| 200 | Siempre que llegue a la base. Una persona sin declaraciones publicadas, en borrador o que no existe da `[]` |
| 400 | Falta `person` o el enlace no tiene un formato válido |

### `GET /statements`
La búsqueda de declaraciones publicadas (D-20). Todos los filtros son opcionales y se combinan: una declaración sale si cumple todos. Sin filtros, salen todas las publicadas. Un filtro vacío (`?topic=`) no filtra.

| Parámetro | Qué filtra |
| --- | --- |
| `q` | El texto de la cita. Deben aparecer todas sus palabras, enteras o como principio de otra («vivienda» encuentra «viviendas»), sin distinguir tildes ni mayúsculas, pero sí la ñ. Una palabra son letras, cifras y guiones bajos seguidos. No cuentan los signos ni las palabras de menos de tres letras, tampoco las siglas de dos. Las muy comunes («los», «para», «según»…: la lista está en `api/ArchivoMunin.Api/Public/StatementsEndpoints.cs`) solo se buscan si no hay otras. Como mucho, 200 caracteres |
| `person` | El `slug` de la persona |
| `party` | El `slug` del partido que tenía la persona **el día de la cita**, calculado con la regla de D-18. Una cita cuyo partido no consta o está en conflicto no sale con ningún partido |
| `topic` | El `slug` de un tema |
| `from`, `to` | La fecha del hecho, `AAAA-MM-DD`, con los dos extremos incluidos |

Las declaraciones van de la más reciente a la más antigua. `total` cuenta todas las que coinciden; `statements` trae como mucho `limit` (hoy, 100), las más recientes. Si una cita deja de publicarse mientras se responde, no sale y no se cuenta.

```json
{
  "total": 1,
  "limit": 100,
  "statements": [
    {
      "person": { "slug": "persona-demo", "fullName": "Persona Demo (ficticia)", "isDemo": true },
      "statement": { "id": 3, "text": "Segunda cita de ejemplo (demo): …", "statedOn": "2026-03-10" }
    }
  ]
}
```

En el ejemplo, `statement` está recortado: llega completo, como en `statements[]` de `GET /people/{slug}`, con su fuente, su grupo y su partido de esa fecha, sus temas y `correctedOn`.

| Código | Cuándo |
| --- | --- |
| 200 | La búsqueda es válida, coincida algo o no. Un `slug` que no existe, o con un formato imposible, da `total` 0 |
| 400 | `from` o `to` no son una fecha `AAAA-MM-DD`, `from` es posterior a `to`, `q` pasa de 200 caracteres o no le queda ninguna palabra que buscar. El `detail` nombra el parámetro (`«from» no es una fecha válida…`) |

### `GET /rectifications/target`
Sin sesión. Identifica el dato publicado sobre el que se quiere pedir una rectificación (T21, D-43), con `kind` y `ref`:

| `kind` | `ref` |
| --- | --- |
| `statement` | El número de la cita |
| `policy` | El número de la posición |
| `economic-concept` | El número del concepto económico (un importe o un baremo) |
| `asset-declaration` | El número de la declaración de bienes |
| `person` | El enlace de la persona |
| `party` | El enlace del partido |

```json
{
  "kind": "statement",
  "ref": "3",
  "subject": { "kind": "person", "slug": "persona-demo", "name": "Persona Demo (ficticia)" },
  "date": "2026-01-15",
  "name": null,
  "excerpt": "Cita de ejemplo (demo): …",
  "isDemo": true
}
```

`subject` es la persona, el partido o la institución de la que es el dato (`kind`: `person`, `party` o `institution`). `date` es la fecha del dato (la de la cita, el inicio de la posición, la vigencia del concepto o la fecha de la declaración), `name` su nombre si lo tiene (el tema de una posición, el concepto) y `excerpt`, el texto recortado a 280 caracteres. El dato tiene que verse en la web, con el mismo criterio que sus rutas públicas.

| Código | Cuándo |
| --- | --- |
| 200 | El dato se ve en la web |
| 400 | Falta `kind` o `ref`, o `kind` no es ninguno de la tabla |
| 404 | «Ese dato no existe o no está publicado.»: no existe, está en borrador o retirado, o depende de una persona o un partido en borrador |

### `POST /rectifications`
Sin sesión. Recibe una solicitud de rectificación de un dato publicado (T21, D-43). Es la única escritura sin sesión, además de entrar al panel.

```json
{
  "kind": "statement",
  "ref": "3",
  "reason": "La fuente dice «vivienda pública», no «vivienda».",
  "evidenceUrl": "https://example.org/diario#pagina-7",
  "contact": "persona@example.org",
  "website": ""
}
```

`kind` y `ref`, como en `GET /rectifications/target`. `reason` es obligatorio, hasta 2000 caracteres. `evidenceUrl` es opcional: una URL `http` o `https`, hasta 2048. `contact` es opcional, hasta 200: solo lo ve el panel y se borra al resolver la solicitud. `website` es un campo trampa que el formulario de la web oculta: debe llegar vacío o no llegar.

| Código | Cuándo |
| --- | --- |
| 202 | `{"status":"received"}`, sin nada de lo enviado. También si `website` llega relleno, pero entonces no se guarda nada |
| 400 | Por campo, en `errors`: `target` (`kind` o `ref` que no valen), `reason` (falta o es demasiado largo), `evidenceUrl` (no es una URL `http` o `https` válida) o `contact` (demasiado largo) |
| 404 | El dato no se ve en la web, como en `GET /rectifications/target` |
| 413 | El cuerpo pasa de 8 KB |
| 429 | «Demasiadas solicitudes»: más de 20 en una hora desde la misma dirección. `Retry-After` da los segundos que faltan. El límite se guarda en memoria y vuelve a cero al reiniciar la API |

Ninguna ruta pública devuelve el motivo, la evidencia ni el contacto de una solicitud, y el registro de la API solo anota su número y el dato.

### `POST /auth/login`
Abre una sesión. Es la única ruta que escribe sin sesión. El nombre no distingue mayúsculas ni espacios a los lados.

```json
{ "username": "editora", "password": "…" }
```

| Respuesta | Cuerpo |
| --- | --- |
| 200 | `{"token":"…","expiresAt":"2026-12-04T00:42:22Z","username":"editora"}`, con `Cache-Control: no-store`. El token (43 caracteres base64url) solo se ve aquí: la base guarda su SHA-256. `expiresAt`, en ISO 8601 y UTC |
| 401 | `title` «No se ha podido entrar». La misma respuesta si la cuenta no existe, la contraseña no coincide, la cuenta está desactivada o bloqueada, o falta un campo. Tras 5 fallos seguidos, la cuenta se bloquea 15 minutos, también para la contraseña buena |
| 400 | El cuerpo no es JSON válido |

### `GET /auth/session`
Exige sesión. Devuelve la de la petición: `{"username":"editora","expiresAt":"2026-12-04T00:42:22Z"}`.

### `POST /auth/logout`
Exige sesión. Anula la de la petición y responde 204 sin cuerpo. Su token deja de valer al momento.

### Panel: partidos y personas
Las rutas con las que el panel crea, corrige y publica partidos y personas (D-24). Todas exigen sesión. Leen y escriben también los borradores, y cada cambio queda en el historial (ver «Panel: historial de cambios», D-25).

| Método y ruta | Qué hace |
| --- | --- |
| `GET /panel/parties` | Todos los partidos, publicados o no, en el orden de `GET /parties` |
| `GET /panel/parties/{id}` | Un partido, con la fuente de su nombre y su historial |
| `POST /panel/parties` | Crea un partido en borrador. Responde 201 con `Location` |
| `PUT /panel/parties/{id}` | Guarda los cambios. Si está publicado, es una corrección: exige el motivo y se ve en la web al guardarla |
| `POST /panel/parties/{id}/publish` | Publica el partido. Sobre uno publicado, no cambia nada. Admite un cuerpo `{"updatedAt": "…"}`: si no coincide con la versión de la base, 409 |
| `GET /panel/people`, `GET /panel/people/{id}`, `POST /panel/people`, `PUT /panel/people/{id}` y `POST /panel/people/{id}/publish` | Lo mismo con las personas |

En la lista, cada registro lleva `id`, `slug`, el nombre (`name` y `shortName`, o `fullName`), `status` (`draft` o `published`), `isDemo` y `updatedAt`. Uno solo añade `source` (como en las rutas públicas, sin `lastUpdatedOn`, o `null`), `reference` y `revisions`, su historial (recortado en el ejemplo):

```json
{
  "id": 1,
  "slug": "partido-demo",
  "name": "Partido Demo (ficticio)",
  "shortName": "DEMO",
  "status": "published",
  "isDemo": true,
  "source": { "url": "https://example.org/demo/registro-de-partidos-ficticio", "title": "Registro de partidos de ejemplo (demo, documento ficticio)", "publisher": "Administración Demo (ficticia)", "publishedOn": null, "accessedOn": "2026-12-04", "isDemo": true },
  "reference": "Inscripción 1 (referencia de ejemplo)",
  "updatedAt": "2026-12-04T14:18:59.616574Z",
  "revisions": []
}
```

`POST` y `PUT` reciben el formulario entero. Un campo que falta o va vacío se guarda vacío, salvo `slug`.

```json
{
  "name": "Partido de ejemplo (ficticio)",
  "shortName": "PEF",
  "slug": "partido-de-ejemplo",
  "source": { "url": "https://example.org/…", "title": "…", "publisher": "…", "publishedOn": "2026-11-30", "accessedOn": "2026-12-04" },
  "reference": "Inscripción 12",
  "reason": "La fuente da las siglas con punto final.",
  "updatedAt": "2026-12-04T14:18:59.616574Z"
}
```

| Campo | Regla |
| --- | --- |
| `name` (partido) o `fullName` (persona) | Obligatorio, de una línea y hasta 200 caracteres. Dos partidos no pueden llamarse igual, sin distinguir tildes ni mayúsculas (tampoco la ñ de la n), y lo garantiza un índice único; dos personas sí |
| `shortName` | Solo partidos. Opcional, hasta 40 caracteres y distinto del de otro partido, con el mismo criterio y su índice único |
| `slug` | Opcional. Vacío o igual al actual, se queda el actual; en un alta, se genera del nombre (con «-2», «-3»… si ya existe). Con el formato de `GET /people/{slug}` y libre. Desde que se publica, no cambia |
| `source` | Opcional mientras es borrador. Si llega algún campo, hacen falta `url` (http o https, hasta 2048), `title` (hasta 300) y `accessedOn`; `publisher` (hasta 200) y `publishedOn` son opcionales. Las fechas, `AAAA-MM-DD`, no posteriores a hoy (hora peninsular), y la de consulta, no anterior a la del documento. Si los datos coinciden con la fuente actual, se queda; si no, se crea otra, que no puede tener una fecha de consulta anterior a la de la actual (`errors["source.accessedOn"]`) y es de demostración si el registro lo es: nunca se cambia una fuente que ya existe |
| `reference` | Opcional, hasta 200 caracteres. Sin fuente, no se guarda |
| `reason` | El motivo, que queda en el historial. Obligatorio para cambiar algo publicado: un párrafo de hasta 500 caracteres. En un borrador, opcional |
| `updatedAt` | Opcional. La versión que leyó el formulario, como la devolvió la API: si otra petición ha cambiado el registro desde entonces, 409 y no se guarda nada |

Los textos se recortan y se guardan normalizados (NFC: la «ñ», como un solo carácter). Ninguno admite caracteres que no se ven o que cambian cómo se lee: saltos de línea, tabuladores, marcas de dirección (U+202E), espacios de ancho cero, separadores, uso privado ni caracteres sin asignar. En los de un párrafo (`reason` y el texto de una cita), los saltos de línea y los espacios seguidos se guardan como un espacio. La `url` tampoco admite un usuario delante del servidor (`https://boe.es@otro.example`).

Un guardado que no cambia nada responde 200 con el registro tal cual: no cambia `updatedAt` ni deja nada en el historial.

| Código | Cuándo |
| --- | --- |
| 200 | Leído, guardado o publicado. Devuelve el registro como `GET /panel/…/{id}` |
| 201 | Creado (`POST /panel/parties` o `POST /panel/people`) |
| 400 | Datos que no valen: `title` «Hay datos que corregir» y, en `errors`, un mensaje por campo (`name`, `fullName`, `shortName`, `slug`, `source`, `source.url`, `source.title`, `source.publisher`, `source.publishedOn`, `source.accessedOn`, `reference`, `reason`, `updatedAt`). No se guarda nada. También el cuerpo que no es JSON, `publish` sin fuente (`errors.source`), el `publish` de una persona con un cargo importado cuya ficha nadie ha comprobado (`errors.positions`), una corrección sin motivo (`errors.reason`) y un nombre, unas siglas o un enlace que otra petición ha ocupado a la vez (su campo) |
| 409 | Otra petición ha cambiado el registro desde que el formulario lo leyó (el `updatedAt` enviado ya no es el de la base) o mientras se guardaba; por ejemplo, lo ha publicado. No se guarda nada: hay que volver a leerlo. `UpdatedAt` es el control de concurrencia (D-24 y D-25) |
| 413 | Un cuerpo de más de 64 KB |
| 401 | Sin sesión (ver «Autenticación») |
| 404 | No hay ningún registro con ese `id` |

Un registro publicado no puede quedarse sin fuente (`errors.source`). La base también lo impide (`ck_parties_published_has_source` y `ck_people_published_has_source`).

Una persona con un cargo importado del Congreso no se publica hasta que alguien abre la ficha de ese cargo, la compara con lo importado y lo registra con `importar-diputados comprobar` (`errors.positions`; [la importación](importacion.md), D-27). Lo comprueba la API, no la base, y solo al publicar: una persona ya publicada no deja de estarlo.

### Panel: citas
Las rutas con las que el panel crea, publica, corrige y retira citas (D-25). Todas exigen sesión. Leen y escriben las citas en cualquier estado: `draft`, `published` o `retired`.

| Método y ruta | Qué hace |
| --- | --- |
| `GET /panel/statements` | Todas las citas, de la más reciente a la más antigua por el día en que se dijeron |
| `GET /panel/statements/{id}` | Una cita, con su fuente, sus temas y su historial |
| `POST /panel/statements` | Crea una cita en borrador. Responde 201 con `Location` |
| `PUT /panel/statements/{id}` | Guarda los cambios. En una publicada es una corrección: exige el motivo, se ve en la web al guardarla y la cita pasa a llevar `correctedOn` |
| `POST /panel/statements/{id}/publish` | Publica la cita. Sin fuente, 400 (`errors.source`). Sobre una publicada, no cambia nada. Admite `{"updatedAt": "…"}`, como la de partidos |
| `POST /panel/statements/{id}/retire` | Retira la cita con `{"reason": "…", "updatedAt": "…"}`: deja de verse en la ficha y la búsqueda, y no tiene vuelta atrás. Sin motivo, 400 (`errors.reason`). Sobre una retirada, no cambia nada |

En la lista, cada cita lleva `id`, `person` (`id`, `slug`, `fullName`, `status` e `isDemo`: la cita de una persona en borrador no se ve en la web), `text`, `statedOn`, `status`, `isDemo` y `updatedAt`. Una sola añade `source`, `reference`, `topics` (los nombres de sus temas, que el panel aún no asigna) y `revisions` (recortado en el ejemplo):

```json
{
  "id": 1,
  "person": { "id": 1, "slug": "persona-demo", "fullName": "Persona Demo (ficticia)", "status": "published", "isDemo": true },
  "text": "Cita de ejemplo (demo): este texto es ficticio y sirve para probar la ficha pública.",
  "statedOn": "2026-01-15",
  "status": "published",
  "isDemo": true,
  "source": { "url": "https://example.org/demo/diario-de-sesiones-ficticio", "title": "Diario de Sesiones de ejemplo (demo, documento ficticio)", "publisher": "Fuente de ejemplo (demo)", "publishedOn": "2026-01-15", "accessedOn": "2026-12-02", "isDemo": true },
  "reference": "Página 12 (referencia de ejemplo)",
  "topics": ["Vivienda"],
  "updatedAt": "2026-12-04T17:48:36.123456Z",
  "revisions": []
}
```

`POST` y `PUT` reciben el formulario entero:

```json
{
  "personId": 1,
  "text": "Cita de ejemplo (ficticia), tal como figura en la fuente […].",
  "statedOn": "2026-01-15",
  "source": { "url": "https://example.org/…", "title": "…", "publisher": "…", "publishedOn": "2026-01-15", "accessedOn": "2026-12-04" },
  "reference": "Página 12",
  "reason": "La fuente dice «vivienda pública».",
  "updatedAt": "2026-12-04T17:48:36.123456Z"
}
```

| Campo | Regla |
| --- | --- |
| `personId` | Obligatorio: el `id` de una persona, publicada o en borrador, que no sea de la demo. En una cita publicada o de la demo no cambia: si se le atribuyó por error, se crea otra y se retira esta |
| `text` | Obligatorio, un párrafo de hasta 2000 caracteres. Literal y, si se recorta, con […] (`docs/fuentes-y-evidencias.md`) |
| `statedOn` | Obligatorio, `AAAA-MM-DD`, desde 1900 y no posterior a hoy (hora peninsular), ni a la fecha del documento de su fuente ni a la de consulta |
| `source`, `reference`, `reason` y `updatedAt` | Como en partidos y personas. Una cita publicada no puede quedarse sin fuente |

El panel no crea citas de demostración: las de la demo son las que carga `cargar-demo` (D-25). Los códigos son los de partidos y personas, con las claves `personId`, `text`, `statedOn` y `reason` en `errors`, y un 409 más: cualquier cambio en una cita retirada (`title` «La cita está retirada»), que ya no se edita ni se vuelve a publicar.

### Panel: conceptos económicos
Las rutas de `/panel/economic-concepts` (T17, D-39) exigen sesión, como todo el panel. Cada cambio sube `version`, que es el control de concurrencia, y deja su entrada en el historial (`revisions`), en el mismo guardado.

| Método y ruta | Respuesta |
| --- | --- |
| `GET /panel/economic-concepts` | Todos, en cualquier estado, del último cambio al más antiguo: `id`, `name`, `nature`, `scope`, `amount`, `currency`, `unit`, `startsOn`, `endsOn`, `status` (`draft`, `published` o `retired`), `isDemo` y `version` |
| `GET /panel/economic-concepts/options` | Lo que se puede elegir: `institutions` (`id`, `name`, `isDemo`) y `positions` (`id`, `person`, `title`, `legislature`, `institution`, `startsOn`, `endsOn`, `isDemo`) |
| `GET /panel/economic-concepts/{id}` | Uno, con `source`, `reference` y su historial en `revisions`. 404 si no existe |
| `POST /panel/economic-concepts` | Crea un borrador: 201, o 400 por campo |
| `PUT /panel/economic-concepts/{id}` | Guarda: 200, o 400 por campo. En uno publicado es una corrección, exige `reason`, y la naturaleza, la institución y el cargo no cambian. 409 si `version` no es la actual o si está retirado |
| `POST /panel/economic-concepts/{id}/publish` | Con `{ "version": 3 }`. Publica: 200, 400 (`source`) si la fuente es de demostración, 409 como el anterior. Sobre uno publicado no cambia nada |
| `POST /panel/economic-concepts/{id}/retire` | Con `{ "version": 3, "reason": "…" }`. Retira: 200, 400 sin motivo o 409. No tiene vuelta atrás |

El cuerpo de `POST` y `PUT`:

```json
{
  "name": "Asignación mensual",
  "nature": "scale",
  "institutionId": 4,
  "role": "Diputado o diputada",
  "positionId": null,
  "amount": "1000,00",
  "currency": "EUR",
  "unit": "monthly",
  "startsOn": "2026-01-10",
  "endsOn": "",
  "source": { "url": "https://…", "title": "…", "publisher": "", "publishedOn": "", "accessedOn": "2026-12-17" },
  "reference": "Artículo 2",
  "reason": "",
  "version": 3
}
```

- `nature`: un baremo (`scale`) necesita `institutionId` y `role`; lo declarado (`declared`) y lo pagado (`paid`), `positionId`. Lo que no corresponde se ignora. Un concepto nuevo no usa una institución ni un cargo de la demo, y uno de la demo no los cambia.
- `amount`: texto con hasta diez cifras y dos decimales, con coma o punto y sin separador de miles. Vacío si la fuente no da la cuantía; entonces `currency` va vacío. Con importe, `currency` (ISO 4217, se pasa a mayúsculas) y `unit` son obligatorios.
- `startsOn` y `endsOn`: AAAA-MM-DD u omitidos; pueden ser futuros (una norma que rige más adelante). En lo declarado o pagado, dentro del periodo del cargo.
- `source`: obligatoria. Como en partidos y personas, una fuente que ya existe no se edita: si cambia algún dato, se crea otra.
- `version`: obligatoria al guardar, publicar y retirar (400 sin ella). Las claves de error son las de los campos (`name`, `nature`, `institutionId`, `role`, `positionId`, `amount`, `currency`, `unit`, `startsOn`, `endsOn`, `source.*`, `reference`, `reason`, `version`).

En el historial, `changes` de un concepto lleva `name`, `nature`, `institutionId`, `role`, `positionId`, `amount` (texto con dos decimales), `currency`, `unit`, `startsOn`, `endsOn`, `source`, `reference` y `status`.

### Panel: declaraciones de bienes
Las rutas de `/panel/asset-declarations` (T20, D-42) exigen sesión. Las declaraciones llegan en borrador con `cargar-bienes`; el panel no las crea ni cambia sus partidas, solo las publica o las retira. `version` es el control de concurrencia y cada cambio deja su entrada en `revisions`.

| Ruta | Respuesta |
| --- | --- |
| `GET /panel/asset-declarations` | Todas, por nombre de la persona y de la más reciente a la más antigua: `id`, `person` (`id`, `slug`, `fullName`, `status`), `declaredOn`, `reason`, `sourceUrl`, `itemCount`, `status` (`draft`, `published` o `retired`), `isDemo` y `version` |
| `GET /panel/asset-declarations/{id}` | Una, con `source` (también `isDemo`), `reference`, `items` como en la ruta pública y su historial en `revisions`. 404 si no existe |
| `POST /panel/asset-declarations/{id}/publish` | Con `{ "version": 0 }`. Publica: 200, 400 (`source`) si la fuente es de demostración, 400 (`version`) sin versión y 409 si no es la actual o si está retirada. Sobre una publicada no cambia nada |
| `POST /panel/asset-declarations/{id}/retire` | Con `{ "version": 1, "reason": "…" }`. Retira: 200, 400 (`reason`) sin motivo o 409. No tiene vuelta atrás |

En el historial, `changes` de una declaración lleva solo `status`.

### Panel: solicitudes de rectificación
Las rutas de `/panel/rectifications` (T21, D-43) exigen sesión, con cuerpos de hasta 64 KB. Una solicitud está `received` o `in-review` mientras sigue abierta y queda `accepted` o `rejected` al resolverse. `version` es el control de concurrencia: sube con cada paso.

| Ruta | Respuesta |
| --- | --- |
| `GET /panel/rectifications` | Todas, primero las abiertas y después por número: `id`, `status`, `target`, `receivedAt` y `updatedAt`. Sin el motivo ni el contacto |
| `GET /panel/rectifications/{id}` | Una, con `reason`, `evidenceUrl`, `contact` (`null` si no lo dejó o tras resolverla), `editorialNote`, `appliedChange`, `events`, `candidates`, `version`, `receivedAt` y `updatedAt`. 404 si no existe |
| `POST /panel/rectifications/{id}/review` | Con `{ "version": 0 }`. Pasa una recibida a revisión: 200. Sobre una que ya está en revisión no cambia nada |
| `POST /panel/rectifications/{id}/accept` | Con `{ "version": 1, "note": "…", "change": { "source": "revision", "id": 12 } }`. Acepta: 200. Borra el contacto |
| `POST /panel/rectifications/{id}/reject` | Con `{ "version": 1, "note": "…" }`. Rechaza: 200. El dato no cambia. Borra el contacto |

Las tres escrituras devuelven la solicitud como `GET /panel/rectifications/{id}`. Responden 400 (`version`) sin versión, 409 si no es la actual o si la solicitud ya está resuelta, y 400 por campo: `note` (falta o pasa de 500 caracteres) y `change`.

`target` es el dato, como en la ruta pública, con `recordId` (su número en el panel) y `status` (`draft`, `published` o `retired`), aunque ya no se vea en la web. `events` es el rastro, del más antiguo al más reciente: `status`, `account` (`null` en la recepción, que llega desde la web), `note` y `createdAt`.

Aceptar no cambia el dato. Antes se corrige o se retira desde su ruta del panel, con su motivo. `candidates` son los cambios que pueden responder a la solicitud: de `revisions` (`source` `revision`), las correcciones y retiradas del mismo dato; de una posición, las ediciones y retiradas de `policy_revisions` (`source` `policy-revision`). Han de ser posteriores a la recepción y no responder ya a otra solicitud. Cada uno lleva `id`, `action` (`corrected` o `retired`), `account`, `reason` y `createdAt`. Al aceptar, `change` tiene que ser uno de ellos; si no, 400 (`change`). `appliedChange` es el elegido, con los mismos campos.

### Panel: historial de cambios
Cada alta, guardado con cambios, publicación, corrección y retirada de una cita, una persona, un partido, un concepto económico o una declaración de bienes deja una entrada en `revisions`, en el mismo guardado que el cambio (D-25). Llegan de la más reciente a la más antigua:

```json
{
  "id": 7,
  "action": "corrected",
  "account": "editora",
  "reason": "La fuente dice «vivienda pública».",
  "changes": { "text": { "before": "…", "after": "…" } },
  "createdAt": "2026-12-04T17:48:36.123456Z",
  "rectificationRequestId": 3
}
```

| Campo | Notas |
| --- | --- |
| `action` | `created` (alta), `edited` (cambio en un borrador), `published`, `corrected` (cambio en algo publicado) o `retired` |
| `account` | El nombre de la cuenta del panel que hizo el cambio |
| `rectificationRequestId` | La solicitud de rectificación a la que responde el cambio, si se aceptó con él, o `null` (T21) |
| `reason` | El motivo: siempre en `corrected` y `retired`. En un alta o un cambio en un borrador, el que se haya dado, o `null`; al publicar, `null` |
| `changes` | Cada campo que cambió, con su valor antes (`before`) y después (`after`); en un alta, `before` es `null`. De una cita: `person` (`id` y `fullName`), `text`, `statedOn`, `source` (`url`, `title`, `publisher`, `publishedOn` y `accessedOn`), `reference` y `status`. De una persona: `fullName`, `slug`, `source`, `reference` y `status`. De un partido: `name`, `shortName`, `slug`, `source`, `reference` y `status`. Llegan en cualquier orden: MySQL guarda las claves ordenadas por longitud, y el panel las ordena como el formulario |

El historial solo se lee en el panel: las rutas públicas dan de él la fecha de la última corrección de una cita (`correctedOn`). `cargar-demo` deshace los cambios hechos en el panel a los registros de la demo y borra su historial.

## Cómo se usa desde la web
`web/lib/people.ts`, `web/lib/parties.ts` y `web/lib/topics.ts` piden los datos con `"use cache"` y los guardan unos minutos con una etiqueta: `personas`, `partidos` y `temas` para los listados, `persona:{slug}` y `partido:{slug}` para las fichas. Los de personas y partidos llevan además `directorio`, que el panel invalida al guardar o publicar algo que se ve en la web (D-24). Las fichas convierten el 404 en `null`. Cualquier otro error se lanza: la ficha muestra su pantalla de error y el listado, un aviso en su lugar.

`web/lib/institutions.ts` pide las instituciones y la ficha de una cámara igual, con la etiqueta `instituciones` y `directorio` (CAN03). `web/lib/economic-concepts.ts` pide `GET /economic-concepts` igual, con `conceptos-economicos` y `directorio` (T17), y `web/lib/asset-declarations.ts` pide `GET /asset-declarations` con `declaraciones-de-bienes` y `directorio` (T20). El filtro del listado de políticos (`filterPeople` en `web/lib/people.ts`) llama a `GET /people` con `institution` y `on`, sin caché: los traduce de `camara` y `fecha` en la URL de la web. Un 400, que solo puede deberse a la fecha, se muestra junto al formulario; una cámara que no está en `GET /institutions` no se pregunta a la API.

La búsqueda (`web/lib/statements.ts`) no se guarda en caché: cada combinación de filtros se pide en la visita (D-20). Traduce los nombres de la URL de la web (`q`, `persona`, `partido`, `tema`, `desde`, `hasta`) a los de la API. Antes revisa las fechas, para avisar con el nombre del campo («Desde», «Hasta») sin preguntar a la API. Un 400 de la API, que entonces solo puede deberse al texto, se muestra con su `detail` junto al formulario, con el campo «Texto» marcado.

El panel (`web/lib/session.ts`) guarda el token en la cookie `munin_sesion` y llama a las rutas de `/auth` sin caché, con el token en `Authorization: Bearer` (D-23). Un 401 de `GET /auth/session` se muestra como sesión caducada o cerrada; cualquier otro error, como API que no responde.

`web/lib/rectifications.ts` pide `GET /rectifications/target` y envía `POST /rectifications` sin caché y desde el servidor, también sin JavaScript: el navegador nunca llama a la API. Devuelve el dato o `not-found`, y el envío, `received`, `invalid` con las claves de `errors`, `not-found`, `too-large` (413), `too-many` (429) o `unavailable`. Todas las peticiones llegan a la API desde la web, así que el límite de 429 cuenta los envíos de toda la web (D-43).

Las rutas de `/panel` se llaman con `web/lib/panel-api.ts`, igual: sin caché y con el token. Devuelve el resultado o el motivo: `invalid` con las claves de `errors`, `not-found`, `conflict` (409), `unauthorized` (sin sesión o un 401) o `unavailable` (la API no responde o da otro error). Los formularios traducen cada clave al campo y al aviso que la explica. Envían el `updatedAt` que leyó la página y, en «Guardar y publicar», publican con el que devuelve el guardado (D-25).

### GET /votings

Lista de puntos de la XV por fecha descendente con slug, file, proposal, reference, votedOn, url, motionUrl, accessedOn y votes. Cada voto lleva id, slug y fullName del diputado, seat y result (Yes, No, Abstain o Absent). Solo aparecen votos de personas publicadas y ajenas a la demo. Una lista vacía indica falta de cobertura pública.

## Posiciones por tema

- GET /policies devuelve las síntesis publicadas con evidencia vigente. Incluye tema, titular, slug, fechas, tipo (programme, statement o vote), resumen y enlace original. Para las personas muestra la cita o el resultado y el enlace a la votación.
- GET /panel/policies devuelve también borradores, retiradas, versión, vigencia e historial. Todas las rutas de panel requieren sesión.
- POST /panel/policies crea un borrador (201). Envía topic, startsOn, endsOn y summary junto con statementId, voteId o el conjunto partyId, programme (campos de fuente), electionOn y reference. Solo una opción, con fecha dentro del intervalo.
- POST /panel/policies/{id} recibe version y action. Para publish exige borrador válido. Para edit exige summary y reason y devuelve a borrador. Cada entrada del historial lleva rectificationRequestId, la solicitud de rectificación que responde, o null (T21). Para retire exige reason. Las versiones antiguas o retiradas devuelven 409, una evidencia inválida 400, una posición inexistente 404. Ambas escrituras devuelven id y version.

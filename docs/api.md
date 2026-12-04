# API

El contrato de la API: rutas, cuerpos, errores y códigos. La implementación está en `api/` (`api/AGENTS.md`); el cliente de la web, en `web/lib/`.

## Convenciones
- **Base.** `http://localhost:5080` en desarrollo. La web la configura con `API_URL`.
- **Formato.** JSON en UTF-8 con propiedades en camelCase (`fullName`, `statedOn`).
- **Fechas.** Las de calendario, como texto `AAAA-MM-DD` (`"2026-01-15"`). Las de alta y cambio no salen en las rutas públicas.
- **Nulos.** Un dato que falta llega como `null`, nunca como cadena vacía ni como 0 (`docs/fuentes-y-evidencias.md`).
- **Solo lo publicado.** Las rutas públicas no devuelven borradores, datos retirados ni campos internos.
- **Demo.** Cada objeto con datos lleva `isDemo`; la web lo usa para avisar de que es ficticio.
- **Sesión.** Las rutas públicas (`/health`, `/people`, `/parties`, `/topics` y `/statements`) se leen sin sesión. Las demás exigen la de una cuenta del panel, también las que aún no existen: la API está cerrada por defecto (D-21). Ver «Autenticación».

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
| 400 | Una búsqueda con un filtro mal escrito (`GET /statements`). El `detail` dice cuál y cómo escribirlo |
| 401 | Falta la sesión o no vale (ver «Autenticación»), o `POST /auth/login` no ha podido abrirla. Sin sesión, también una ruta o un método que no existen: la API no dice qué existe a quien no ha entrado |
| 404 | El recurso no existe o el identificador no tiene un formato válido |
| 405 | Con sesión, un método que la ruta no admite |
| 413 | `POST /auth/login` con un cuerpo de más de 4 KB |
| 503 | `/health` no llega a la base de datos |

## Rutas
### `GET /health`
Comprueba que la API responde y llega a MySQL.

| Respuesta | Cuerpo |
| --- | --- |
| 200 | `{"status":"ok","database":"ok"}` |
| 503 | `{"status":"degraded","database":"unreachable"}`. El motivo va al registro de la API |

### `GET /people`
Todas las personas con ficha, ordenadas por nombre completo en orden alfabético español (la ñ, tras la n; sin distinguir acentos ni mayúsculas) y por `slug` si coinciden. El mismo orden para todas: ninguna se destaca.

```json
[
  { "slug": "persona-demo", "fullName": "Persona Demo (ficticia)", "isDemo": true }
]
```

| Código | Cuándo |
| --- | --- |
| 200 | Siempre que llegue a la base. Sin personas, `[]` |

### `GET /people/{slug}`
La ficha pública de una persona con:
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

Ejemplo con la demo, recortado: un cargo de los dos, una pertenencia de las tres y una declaración de las dos publicadas.

```json
{
  "slug": "persona-demo",
  "fullName": "Persona Demo (ficticia)",
  "isDemo": true,
  "positions": [
    {
      "title": "Diputada (demo)",
      "institution": "Asamblea Demo (ficticia)",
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
      "topics": [{ "slug": "vivienda", "name": "Vivienda" }]
    }
  ]
}
```

En el ejemplo, las dos `membership` de la declaración están recortadas: llegan completas, igual que en `memberships[]`, con su periodo, su referencia y su fuente.

| Campo | Tipo | Notas |
| --- | --- | --- |
| `positions[].title` | texto | El cargo como lo nombra la fuente |
| `positions[].institution`, `positions[].legislature` | texto | Dónde y en qué legislatura |
| `positions[].startsOn`, `positions[].endsOn` | fecha o `null` | Periodo; `null` si no consta en la fuente |
| `memberships[].kind` | `"party"` o `"group"` | Llega `party` o `parliamentaryGroup`; el otro es `null` |
| `memberships[].startsOn`, `memberships[].endsOn` | fecha o `null` | Periodo; `null` si no consta en la fuente |
| `parliamentaryGroup.institution`, `parliamentaryGroup.legislature` | texto | La institución y la legislatura del grupo |
| `statements[].statedOn` | fecha | Fecha del hecho |
| `statements[].parliamentaryGroup`, `statements[].party` | objeto | El grupo y el partido de esa fecha. Nunca `null` |
| `….status` | `"documented"`, `"missing"` o `"conflict"` | Acreditado, no consta ninguna pertenencia o constan varias a la vez |
| `….membership` | pertenencia o `null` | Con `documented`, la pertenencia que lo acredita (como en `memberships[]`); si no, `null` |
| `statements[].topics` | lista | Sus temas, como en `GET /topics`, por nombre. Puede estar vacía |
| `…reference` | texto o `null` | Página, minuto o sección dentro de la fuente |
| `…source.publisher` | texto o `null` | Quién publica el documento |
| `…source.publishedOn` | fecha o `null` | Fecha del documento |
| `…source.accessedOn` | fecha | Fecha de consulta |

| Código | Cuándo |
| --- | --- |
| 200 | La persona existe (puede no tener declaraciones publicadas: `statements` vacío) |
| 404 | No existe o el `slug` no es válido |

### `GET /parties`
Todos los partidos, ordenados por nombre, en el mismo orden alfabético que `GET /people`.

```json
[
  { "slug": "partido-demo", "name": "Partido Demo (ficticio)", "shortName": "DEMO", "isDemo": true }
]
```

| Código | Cuándo |
| --- | --- |
| 200 | Siempre que llegue a la base. Sin partidos, `[]` |

### `GET /parties/{slug}`
La ficha pública de un partido con las personas cuya pertenencia a él consta en la fuente oficial de su cargo (D-18 en `docs/decisiones.md`). No es una lista de afiliados. Las personas van por nombre, en el mismo orden alfabético que `GET /people`; los periodos de cada una, del inicio más reciente al más antiguo, y los que no tienen fecha de inicio, al final. El `slug` sigue las mismas reglas que en `GET /people/{slug}`.

```json
{
  "slug": "partido-demo",
  "name": "Partido Demo (ficticio)",
  "shortName": "DEMO",
  "isDemo": true,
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
| `people[].person` | objeto | La persona, como en `GET /people` |
| `people[].periods[]` | lista | Cada pertenencia de esa persona al partido, con su periodo, su referencia y su fuente, como en `memberships[]` de la ficha de persona |

| Código | Cuándo |
| --- | --- |
| 200 | El partido existe (puede no tener personas: `people` vacío) |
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

En el ejemplo, `statement` está recortado: llega completo, como en `statements[]` de `GET /people/{slug}`, con su fuente, su grupo y su partido de esa fecha y sus temas.

| Código | Cuándo |
| --- | --- |
| 200 | La búsqueda es válida, coincida algo o no. Un `slug` que no existe, o con un formato imposible, da `total` 0 |
| 400 | `from` o `to` no son una fecha `AAAA-MM-DD`, `from` es posterior a `to`, `q` pasa de 200 caracteres o no le queda ninguna palabra que buscar. El `detail` nombra el parámetro (`«from» no es una fecha válida…`) |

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

## Cómo se usa desde la web
`web/lib/people.ts`, `web/lib/parties.ts` y `web/lib/topics.ts` piden los datos con `"use cache"` y los guardan unos minutos con una etiqueta: `personas`, `partidos` y `temas` para los listados, `persona:{slug}` y `partido:{slug}` para las fichas. Las fichas convierten el 404 en `null`. Cualquier otro error se lanza: la ficha muestra su pantalla de error y el listado, un aviso en su lugar. Cuando existan las escrituras (T09), publicar, retirar o corregir un dato invalidará sus etiquetas.

La búsqueda (`web/lib/statements.ts`) no se guarda en caché: cada combinación de filtros se pide en la visita (D-20). Traduce los nombres de la URL de la web (`q`, `persona`, `partido`, `tema`, `desde`, `hasta`) a los de la API. Antes revisa las fechas, para avisar con el nombre del campo («Desde», «Hasta») sin preguntar a la API. Un 400 de la API, que entonces solo puede deberse al texto, se muestra con su `detail` junto al formulario, con el campo «Texto» marcado.

El panel (`web/lib/session.ts`) guarda el token en la cookie `munin_sesion` y llama a las rutas de `/auth` sin caché, con el token en `Authorization: Bearer` (D-21). Un 401 de `GET /auth/session` se muestra como sesión caducada o cerrada; cualquier otro error, como API que no responde.

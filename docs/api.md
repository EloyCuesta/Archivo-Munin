# API

El contrato de la API: rutas, cuerpos, errores y códigos. La implementación está en `api/` (`api/AGENTS.md`); el cliente de la web, en `web/lib/`.

## Convenciones
- **Base.** `http://localhost:5080` en desarrollo. La web la configura con `API_URL`.
- **Formato.** JSON en UTF-8 con propiedades en camelCase (`fullName`, `statedOn`).
- **Fechas.** Las de calendario, como texto `AAAA-MM-DD` (`"2026-01-15"`). Las de alta y cambio no salen en las rutas públicas.
- **Nulos.** Un dato que falta llega como `null`, nunca como cadena vacía ni como 0 (`docs/fuentes-y-evidencias.md`).
- **Solo lo publicado.** Las rutas públicas no devuelven borradores, datos retirados ni campos internos.
- **Demo.** Cada objeto con datos lleva `isDemo`; la web lo usa para avisar de que es ficticio.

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
| 404 | El recurso no existe o el identificador no tiene un formato válido |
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
      }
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

## Cómo se usa desde la web
`web/lib/people.ts` y `web/lib/parties.ts` piden los datos con `"use cache"` y los guardan unos minutos con una etiqueta: `personas` y `partidos` para los listados, `persona:{slug}` y `partido:{slug}` para las fichas. Las fichas convierten el 404 en `null`. Cualquier otro error se lanza: la ficha muestra su pantalla de error y el listado, un aviso en su lugar. Cuando existan las escrituras (T09), publicar, retirar o corregir un dato invalidará sus etiquetas.

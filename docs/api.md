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

### `GET /people/{slug}`
La ficha pública de una persona con sus declaraciones publicadas, de la más reciente a la más antigua, cada una con su fuente.

- `slug`: minúsculas, dígitos y guiones, hasta 120 caracteres. Otro formato responde 404 sin consultar la base.
- Las declaraciones en borrador no aparecen. Una publicada siempre tiene fuente (lo garantiza la base).

```json
{
  "slug": "persona-demo",
  "fullName": "Persona Demo (ficticia)",
  "isDemo": true,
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
      }
    }
  ]
}
```

| Campo | Tipo | Notas |
| --- | --- | --- |
| `statements[].statedOn` | fecha | Fecha del hecho |
| `statements[].reference` | texto o `null` | Página, minuto o sección |
| `statements[].source.publisher` | texto o `null` | Quién publica el documento |
| `statements[].source.publishedOn` | fecha o `null` | Fecha del documento |
| `statements[].source.accessedOn` | fecha | Fecha de consulta |

| Código | Cuándo |
| --- | --- |
| 200 | La persona existe (puede no tener declaraciones publicadas: `statements` vacío) |
| 404 | No existe o el `slug` no es válido |

## Cómo se usa desde la web
`web/lib/people.ts` pide la ficha con `"use cache"`, la guarda unos minutos con la etiqueta `persona:{slug}` y convierte el 404 en `null`. Cualquier otro error se lanza y la página muestra su pantalla de error. Cuando existan las escrituras (T09), publicar o retirar una declaración invalidará esa etiqueta.

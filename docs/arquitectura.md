# Arquitectura

## Piezas
```
Navegador ──► web (Next.js, :3000) ──► API (ASP.NET Core, :5080) ──► MySQL (:3306, base munin)
                  │                          │
                  └ /roadmap lee su JSON      └ EF Core + migraciones
```

| Pieza | Responsabilidad | No hace |
| --- | --- | --- |
| web (`web/`) | Pinta las páginas públicas (y el panel desde T07). Pide los datos a la API desde componentes de servidor | No habla con MySQL ni guarda credenciales de la base |
| API (`api/`) | Lee y escribe en MySQL, aplica las reglas (fuente obligatoria al publicar, borradores privados, autorización desde T07) y sirve JSON | No genera HTML |
| MySQL | Guarda los datos y hace cumplir lo esencial con restricciones (claves únicas, foráneas, `CHECK`) | — |
| Roadmap (`web/app/roadmap/`) | Muestra el avance de la beta desde un JSON del repositorio | No usa la API ni la base |

## Flujo de una página con datos
1. El navegador pide una página a la web.
2. Un componente de servidor llama a la API con `apiUrl()` (`web/lib/api.ts`). Con Cache Components, lo que cambia en cada petición va tras `connection()` y dentro de `<Suspense>` (el estado de la portada). Los listados de personas y partidos también se piden en cada visita, para no pedirlos al compilar, pero sin `<Suspense>`: la página espera a tenerlos y los envía en el HTML. Guardan la respuesta de la API unos minutos (D-19 en `docs/decisiones.md`). La búsqueda (`/buscar`) sigue el mismo patrón, pero sus resultados no se guardan en caché (D-20). Los datos públicos que deben poder dar 404, como la ficha de una persona o de un partido, se guardan en caché unos minutos con una etiqueta por recurso (`web/lib/people.ts`, `web/lib/parties.ts`) y la página se genera entera antes de responder (D-14). Lo que el panel publica o cambia invalida la etiqueta común `directorio` y se ve en la siguiente visita (D-22).
3. La API consulta MySQL con EF Core, filtra lo que no es público y responde JSON.
4. La web pinta el resultado o un estado claro si falta el dato o la API no responde.

El navegador nunca llama directamente a la API: todo pasa por el servidor de la web. Por eso la API no tiene CORS.

## Sesión del panel
```
Navegador ──cookie munin_sesion──► web (/panel) ──Authorization: Bearer──► API (/auth/…, /panel/…) ──► account_sessions
```
- **Entre el navegador y la web:** la cookie `munin_sesion`, `httpOnly`, `SameSite=Lax` y solo para `/panel`. El JavaScript de la página no la ve, y no viaja a las páginas públicas.
- **Entre la web y la API:** el mismo token en `Authorization: Bearer`, desde el servidor de la web (`web/lib/session.ts` y `web/lib/panel-api.ts`). La API no usa cookies.
- **Quién decide:** la API, en cada petición, sin caché. `web/proxy.ts` solo manda a «Entrar» a quien no tiene la cookie, para que el 307 funcione sin JavaScript.
- **Escrituras:** toda ruta de la API exige sesión salvo las públicas, abiertas una a una, y la API no arranca si queda abierta una que escribe (D-21).

## API por dentro
Hoy es una sola capa: `Program.cs` declara las rutas y cada una usa `MuninDbContext` directamente. Las primeras que escriben datos (T08, D-22) validan y guardan en la propia ruta, con las reglas que comparten partidos y personas en `api/ArchivoMunin.Api/Panel/DirectoryEditing.cs`. Cuando T09 traiga las citas, la retirada y el historial, se valorará separar casos de uso para que las reglas no queden repartidas entre rutas; la decisión se anotará en `docs/decisiones.md`.

## Configuración por entorno
| Entorno | Web | API | Base |
| --- | --- | --- | --- |
| Desarrollo | `npm run dev`, `API_URL` por defecto | `dotnet run`, `.env` de la raíz | MySQL local o Docker Compose |
| Integración continua | `npm run build` sin API | `dotnet build` y comprobación de migraciones, sin base | — |
| Preproducción y beta | Llegan con T23 (docs/infraestructura.md) | | |

## Comprobaciones automáticas
`.github/workflows/ci.yml` se ejecuta en cada subida y en cada pull request: compila la API, comprueba que no falte una migración, pasa lint, tipos y build de la web, valida el roadmap, pasa las pruebas de su script y valida la documentación. Es lo mismo que exige «Terminado significa» en `AGENTS.md`.

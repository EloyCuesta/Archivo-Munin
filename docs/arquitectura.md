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
2. Un componente de servidor llama a la API con `apiUrl()` (`web/lib/api.ts`). Con Cache Components, lo que cambia en cada petición va tras `connection()` y dentro de `<Suspense>` (el estado de la portada). Los listados de personas y partidos también se piden en cada visita, para no pedirlos al compilar, pero sin `<Suspense>`: la página espera a tenerlos y los envía en el HTML. Guardan la respuesta de la API unos minutos (D-19 en `docs/decisiones.md`). La búsqueda (`/buscar`) sigue el mismo patrón, pero sus resultados no se guardan en caché (D-20). Los datos públicos que deben poder dar 404, como la ficha de una persona o de un partido, se guardan en caché unos minutos con una etiqueta por recurso (`web/lib/people.ts`, `web/lib/parties.ts`) y la página se genera entera antes de responder (D-14). Lo que el panel publica o cambia invalida la etiqueta común `directorio` y se ve en la siguiente visita (D-24).
3. La API consulta MySQL con EF Core, filtra lo que no es público y responde JSON.
4. La web pinta el resultado o un estado claro si falta el dato o la API no responde.

El navegador nunca llama directamente a la API: todo pasa por el servidor de la web. Por eso la API no tiene CORS.

## Portada y fuentes institucionales

El servidor prepara el círculo en `web/app/_circle/catalog.ts` dentro de Suspense. Consulta los clientes públicos de personas, partidos, cámaras, votaciones, posiciones y declaraciones. Un fallo parcial permite seguir abriendo las referencias del archivo con un aviso y opción de reintento. Los datos de personas y partidos pasan por los servicios públicos. El círculo excluye la demostración.

`web/app/_circle/archive.ts` solo se ejecuta en el servidor. Lee cuatro ficheros versionados de datos institucionales al compilar y selecciona referencias concretas según [el criterio de publicación](fuentes-y-evidencias.md#referencias-del-círculo). Las votaciones publicadas tienen prioridad sobre la referencia local con el mismo identificador. Para actualizar estos ficheros hay que volver a compilar.

`web/app/_circle/explorer.tsx` comparte entre círculo y lista el árbol de entradas. La dirección conserva filtros, vista, página y la secuencia de identificadores en el parámetro abrir. El navegador puede volver atrás sin repetir las consultas. Los documentos externos se abren por sus enlaces. La interacción del círculo requiere JavaScript.

## Sesión del panel
```
Navegador ──cookie munin_sesion──► web (/panel) ──Authorization: Bearer──► API (/auth/…, /panel/…) ──► account_sessions
```
- **Entre el navegador y la web:** la cookie `munin_sesion`, `httpOnly`, `SameSite=Lax` y solo para `/panel`. El JavaScript de la página no la ve, y no viaja a las páginas públicas.
- **Entre la web y la API:** el mismo token en `Authorization: Bearer`, desde el servidor de la web (`web/lib/session.ts` y `web/lib/panel-api.ts`). La API no usa cookies.
- **Quién decide:** la API, en cada petición, sin caché. `web/proxy.ts` solo manda a «Entrar» a quien no tiene la cookie, para que el 307 funcione sin JavaScript.
- **Escrituras:** toda ruta de la API exige sesión salvo las públicas, abiertas una a una, y la API no arranca si queda abierta una que escribe (D-23).

## API por dentro
Hoy es una sola capa: `Program.cs` declara las rutas y cada una usa `MuninDbContext` directamente. Las que escriben datos (partidos y personas en T08, D-24; citas en T09, D-25) validan y guardan en la propia ruta, con las reglas comunes en `api/ArchivoMunin.Api/Panel/DirectoryEditing.cs` y el historial de cambios en `api/ArchivoMunin.Api/Panel/Revisions.cs`, que se escribe en el mismo guardado que el cambio. T09 mantuvo la capa única (D-25).

Los comandos (`cargar-demo`, `crear-cuenta` e `importar-diputados`) se atienden en `Program.cs` antes de servir la API: aplican las migraciones, hacen su trabajo y terminan. El importador de diputados (T10, D-26) vive en `api/ArchivoMunin.Api/Import/`: lee y comprueba un lote de ficheros oficiales, lo compara con la base en una vista previa y, si ni el lote ni la base han cambiado desde ella, crea las altas y las retenidas decididas en una transacción. Cada ejecución queda en su propio registro (T11, D-27). Comparte con el panel las reglas de texto y los enlaces, no los casos de uso. T11 mantuvo la capa única (D-27): la comparación con lo que cambia el panel vive en `api/ArchivoMunin.Api/Import/BatchPlan.cs`, y la única regla que el panel toma del importador, no publicar a una persona con un cargo importado sin comprobar su ficha, es una consulta en la ruta de publicar.

## Configuración por entorno
| Entorno | Web | API | Base |
| --- | --- | --- | --- |
| Desarrollo | `npm run dev`, `API_URL` por defecto | `dotnet run`, `.env` de la raíz | MySQL local o Docker Compose |
| Integración continua | `npm run build` y pruebas de accesibilidad, sin API | `dotnet build` y comprobación de migraciones, sin base | — |
| Preproducción y beta | Llegan con T23 (docs/infraestructura.md) | | |

## Comprobaciones automáticas
`.github/workflows/ci.yml` ejecuta en cada subida y pull request los tres bloques descritos en [Verificación local](verificacion.md#al-cerrar).

# Decisiones

Las decisiones de diseño y de dependencias, con su motivo, para no volver a discutirlas sin datos nuevos. Cada una tiene un número fijo. Si una se sustituye, no se borra: se marca como sustituida y se enlaza la nueva.

Formato: **Contexto** (qué pasaba), **Decisión** (qué se eligió), **Consecuencias** (qué implica, también lo malo).

## D-01 · MySQL en lugar de PostgreSQL
*2 dic 2026 · T01*
- **Contexto.** El calendario propone PostgreSQL. La persona responsable trabaja con MySQL 8 y MySQL Workbench, ya instalados en su equipo; Docker no lo está.
- **Decisión.** MySQL para desarrollo y producción. Docker Compose ofrece MySQL 8.4 como alternativa.
- **Consecuencias.** Donde el calendario diga PostgreSQL, se aplica a MySQL. La búsqueda de T06 usará la búsqueda de texto completo de MySQL (`FULLTEXT`) en lugar de la de PostgreSQL. La base local se crea con `scripts/crear-base-local.sql`, que da al usuario `munin` permisos solo sobre su base.

## D-02 · Proveedor `MySql.EntityFrameworkCore` (Oracle)
*2 dic 2026 · T01*
- **Contexto.** El proveedor más usado, Pomelo, no tiene versión para EF Core 10.
- **Decisión.** El proveedor oficial de Oracle, `MySql.EntityFrameworkCore` 10.x.
- **Consecuencias.** Se configura con `UseMySQL`. Tiene carencias conocidas: ver D-03. Si Pomelo publica una versión para EF Core 10, se puede reconsiderar con una migración de prueba.

## D-03 · Conversor de `DateOnly` a `DateTime`
*2 dic 2026 · T02*
- **Contexto.** `MySql.EntityFrameworkCore` guarda `DateOnly`, pero al leerlo devuelve `DateTime` y falla la conversión. Se descubrió al repetir la carga de demo.
- **Decisión.** Un conversor en `MuninDbContext.ConfigureConventions` para todas las propiedades `DateOnly`, con columna `date`.
- **Consecuencias.** Las fechas de calendario siguen siendo `DateOnly` en el código. Si el proveedor lo corrige, se puede quitar el conversor sin migración, porque el tipo de columna no cambia.

## D-04 · .NET 10 (LTS)
*2 dic 2026 · T01*
- **Contexto.** Ya existe .NET 11, pero el SDK instalado es el de .NET 10, que es LTS.
- **Decisión.** `net10.0` y paquetes 10.x (la versión 11 del proveedor exige `net11.0`).
- **Consecuencias.** Al subir de versión, todos los paquetes de EF Core suben juntos, y `dotnet-ef` también (`dotnet-tools.json`).

## D-05 · Next.js 16 con App Router, sin carpeta src y con Cache Components
*2 dic 2026 · T01*
- **Contexto.** El paquete del roadmap espera `web/app/`. Next.js 16 activa Cache Components por defecto.
- **Decisión.** Mantener la plantilla: `web/app/`, Cache Components y la documentación de Next.js incluida en el paquete como referencia.
- **Consecuencias.** Los datos que cambian en cada petición van con `connection()` y `<Suspense>` (`web/AGENTS.md`). `/roadmap` es estático y muestra el JSON del commit desplegado.

## D-06 · `.env` en la raíz, cargado por la API sin dependencias
*2 dic 2026 · T01*
- **Contexto.** Docker Compose y la API necesitan la misma configuración, y no se quería añadir una librería solo para leer un `.env`.
- **Decisión.** `DotEnv.cs` lee el `.env` más cercano sin pasar de la raíz del repositorio y solo rellena las variables que no existen. Al arrancar, la API registra los nombres de las variables, nunca sus valores.
- **Consecuencias.** El `.env` está bloqueado para los agentes (`.claude/settings.json`). Para diagnosticar la configuración, se mira el registro de arranque.

## D-07 · Tablas en minúsculas
*2 dic 2026 · T02*
- **Contexto.** MySQL en Windows guarda los nombres de tabla en minúsculas; en Linux distingue mayúsculas. Una copia hecha en un sistema podría no funcionar en el otro.
- **Decisión.** Todas las tablas con `ToTable("nombre_en_minúsculas")`.
- **Consecuencias.** Las columnas mantienen los nombres de las propiedades (MySQL no distingue mayúsculas en columnas).

## D-08 · Datos de demostración con un comando, no en las migraciones
*2 dic 2026 · T02*
- **Contexto.** El calendario pide datos ficticios para probar, pero no deben llegar a producción.
- **Decisión.** `cargar-demo` aplica las migraciones y carga los datos de `DemoData.cs`, marcados con `IsDemo`. La carga busca cada registro por su clave natural y lo actualiza, así que se puede repetir sin duplicar.
- **Consecuencias.** Una base de producción no recibe demo salvo que alguien ejecute el comando. Si cambia el texto de una cita de demo, se crea otra y la anterior queda: hay que borrarla a mano.

## D-09 · Publicar exige fuente, también en la base
*2 dic 2026 · T02*
- **Contexto.** El calendario pide que la API rechace publicar sin fuente (T09). Un error en el código o una carga directa podrían saltárselo.
- **Decisión.** Una restricción `CHECK` en `statements`: si el estado es `Published`, `SourceId` no puede ser nulo.
- **Consecuencias.** Un borrador puede no tener fuente. La API dará un mensaje claro antes de llegar a la base.

## D-10 · Roadmap fijo de 25 tareas, cambiado solo con su script
*2 dic 2026 · T01A*
- **Contexto.** El calendario mide la beta con 25 tareas y un JSON dentro de la web.
- **Decisión.** `web/app/roadmap/roadmap.json` se cambia solo con `scripts/roadmap.mjs`, que valida el formato y pone las fechas. El trabajo que no es del calendario (como la estructura de documentación) no lo toca.
- **Consecuencias.** `node scripts/roadmap.mjs check` forma parte de la integración continua.

## D-11 · Documentación para agentes como en cuentas_claras
*2 dic 2026*
- **Contexto.** Se quiere que el trabajo con IA sea consistente y de calidad, no improvisado en cada sesión.
- **Decisión.** Un AGENTS.md por zona (con su CLAUDE.md que lo importa), documentos transversales en `docs/`, reglas por tipo de archivo en `.claude/rules/`, skills para los flujos repetidos, agentes revisores y `scripts/check-docs.mjs` en la integración continua.
- **Consecuencias.** Cada cambio actualiza la documentación que le toca (tabla de `AGENTS.md`). Los documentos que aún no hacen falta se escriben cuando llegue su tarea: `docs/api.md` llegó con T03; docs/pruebas.md y docs/infraestructura.md siguen pendientes.

## D-12 · Tokens de diseño en CSS, sin librerías
*2 dic 2026*
- **Contexto.** La portada y el roadmap usaban paletas distintas y colores escritos a mano.
- **Decisión.** `web/app/tokens.css` con variables CSS y `light-dark()` para claro y oscuro. Los módulos CSS solo usan tokens.
- **Consecuencias.** Sin Tailwind ni librerías de componentes por ahora. Un color nuevo se añade como token y se documenta en `docs/diseno.md`.

## D-13 · Roadmap propio para el piloto de Cantabria
*2 dic 2026*
- **Contexto.** Se quiere llevar la web al ámbito autonómico, de momento solo a Cantabria. El calendario propone el Parlamento de Cantabria como piloto autonómico y pide que las 25 tareas de la beta no cambien (D-10).
- **Decisión.** Un plan aparte, `Calendario_Cantabria.md`, con 12 tareas CANXX que dependen de las de la beta y reutilizan lo que construyen. Su estado vive en `web/app/roadmap/cantabria/roadmap.json` y se ve en `/roadmap/cantabria`. Lo cambia el mismo `scripts/roadmap.mjs`, que elige el JSON por el prefijo del identificador. Las dos vistas comparten `web/app/roadmap/roadmap-view.tsx`.
- **Consecuencias.** El porcentaje de la beta no cambia. `node scripts/roadmap.mjs check` valida los dos roadmaps. Otra comunidad sería otro plan, con su carpeta y su prefijo. El Gobierno de Cantabria queda fuera de este piloto.

## D-14 · Fichas estáticas con caché para que un 404 sea un 404
*2 dic 2026 · T03*
- **Contexto.** T03 pide que un identificador inexistente devuelva 404. Con Cache Components, Next.js envía primero una estructura de la página y responde 200; un `notFound()` que llega después solo cambia lo que se ve. En producción, la primera visita a un identificador desconocido salía 200 y solo las siguientes 404.
- **Decisión.** La ficha lee sus datos con `"use cache"` (perfil `minutes`, etiqueta `persona:{slug}`) y exporta `generateStaticParams` con un marcador que nunca es válido, `ensureStatic = "navigation"` e `instant = false`. La primera visita espera a la página completa, decide el 404 antes de responder y la guarda para las siguientes.
- **Consecuencias.** Un cambio en los datos tarda unos minutos en verse, hasta que T09 invalide la etiqueta al publicar o retirar. La compilación no necesita la API. Navegar a una ficha espera a tenerla entera. Si la API falla, el error no se guarda en caché y la página muestra su pantalla de error con «Reintentar». El patrón está explicado en `web/AGENTS.md` para las siguientes páginas con 404.

## D-15 · Errores de la API como Problem Details
*2 dic 2026 · T03*
- **Contexto.** La primera ruta pública necesita un formato de error que la web y cualquier otro cliente entiendan sin acuerdos propios.
- **Decisión.** El estándar Problem Details (RFC 9457) con `application/problem+json`, generado por `Results.Problem` de ASP.NET Core, con `title` y `detail` en español.
- **Consecuencias.** Sin sobre propio de respuesta: las respuestas correctas son el objeto directamente. El contrato está en `docs/api.md`.

## D-16 · Dependencias y criterios en los calendarios, comprobados por el script
*2 dic 2026*
- **Contexto.** El script del roadmap (D-10) cambiaba estados sin mirar dependencias: se podía empezar CAN01 con T04 pendiente o cerrar una tarea que no se había empezado. Las dependencias de la beta no estaban escritas, y una sesión tenía que deducirlas del orden del calendario.
- **Decisión.** Cada calendario tiene en cada fila una columna «Depende de» y otra «Se puede cerrar cuando», y son la única fuente editable de las dependencias y del criterio. La beta recoge solo las dependencias justificadas, con lo que aporta cada una entre paréntesis. Cantabria conserva las suyas. El JSON sigue guardando solo el estado y la fecha. `scripts/roadmap.mjs` lee los calendarios:
  - `show ID` muestra la tarea;
  - `start` y `complete` exigen las dependencias terminadas;
  - `complete` rechaza una tarea pendiente;
  - `check` falla si calendario y JSON no tienen los mismos IDs y semanas, si una dependencia no existe o si hay un ciclo, también entre los dos planes.
- **Consecuencias.** Se edita el calendario de la beta, aunque solo para añadir la columna y su explicación: el texto de las tareas no cambia. Tareas como T07, T19 o T23 se pueden empezar antes de lo que marca el orden del calendario, que sigue siendo el recomendado. `reopen` no cambia de comportamiento y avisa de las tareas que dependen de la reabierta; `check` también las señala, sin fallar. Estos casos los prueba `scripts/roadmap.test.mjs` en la integración continua. Usa el ejecutor de pruebas de Node (`node --test`), sin dependencias, y copias temporales con un estado fijado, así que no depende del avance real.

## D-17 · Skills compartidas por Claude Code y Codex
*2 dic 2026*
- **Contexto.** Las skills vivían solo en `.claude/skills/`, con todos sus pasos dentro, y Codex no las veía. Codex lee `AGENTS.md` y las skills de `.agents/skills/`.
- **Decisión.**
  - Los pasos de cada skill van en un procedimiento común de `docs/procedimientos/`.
  - Cada skill tiene dos SKILL.md breves e iguales que lo enlazan: uno en `.claude/skills/` y otro en `.agents/skills/`.
  - Las reglas permanentes y las órdenes («Planifica ID», «Implementa ID», «Continúa ID») están en `AGENTS.md`.
  - Los revisores siguen en `.claude/agents/`; en Codex se aplican sus listas.
  - `scripts/check-docs.mjs` comprueba que cada skill tenga sus dos SKILL.md, iguales, y que enlacen su procedimiento.
- **Consecuencias.** Un cambio de pasos se hace en un solo archivo. Un SKILL.md no puede tener nada propio de un agente; si algún día hace falta, habrá que relajar esa comprobación.

## D-18 · Cargos y pertenencias con periodo y fuente; el grupo de cada acto se calcula
*3 dic 2026 · T04*
- **Contexto.** T04 pide que una persona pueda tener varios cargos y que, tras un cambio de grupo, cada acto anterior conserve el grupo que le correspondía. Las fechas solo se guardan si constan en la fuente.
- **Decisión.**
  - Un cargo (`positions`) es de una legislatura, y la legislatura, de una institución. Una pertenencia (`memberships`) es a un partido o a un grupo parlamentario, exactamente uno (restricción `ck_memberships_party_or_group`). Un grupo es de una legislatura.
  - Cargos y pertenencias tienen la fuente obligatoria y referencia opcional. Los catálogos (institución, legislatura, grupo) no tienen fuente, igual que `parties`. Su origen llegará con T08 y T10.
  - Las fechas que no constan quedan nulas. Un periodo no puede acabar antes de empezar (restricciones `ck_*_dates`).
  - Una pertenencia a un partido es el partido que consta en la fuente oficial del cargo, no la afiliación privada de la persona.
  - El grupo y el partido de un acto no se guardan en el acto: la API los calcula con los periodos. Una pertenencia acredita una fecha si se cumplen las tres condiciones:
    1. empezó ese día o antes (sin fecha de inicio no acredita ninguna);
    2. no había terminado; sin fecha de fin, solo hasta el día en que se consultó su fuente, porque no se sabe qué pasó después;
    3. si es a un grupo, la fecha cae dentro de la legislatura del grupo.
  - Si la acredita una, la API la devuelve con el acto (`documented`) y la ficha muestra el grupo o el partido con el periodo y la fuente de esa pertenencia, no con la de la cita. Si no la acredita ninguna (`missing`), la ficha muestra «Sin dato publicado». Si la acreditan varias del mismo tipo con el mismo grupo o partido, vale la que empezó más tarde. Si señalan grupos o partidos distintos (`conflict`), no se elige uno y la ficha muestra «Pendiente de revisar».
- **Consecuencias.**
  - Corregir un periodo corrige a la vez todas las citas, y más adelante los votos, que caen en él. Por eso el historial de correcciones (T09) debe registrar también los cambios de periodo, porque cambian lo que muestran citas ya publicadas.
  - Una pertenencia sin fecha de inicio no se atribuye a ninguna cita, aunque esté registrada: la API la devuelve en `memberships` y la ficha la muestra en «Grupos y partidos», con el periodo que conste.
  - Cargos y pertenencias no tienen estado de borrador: como las personas y los partidos, se ven en cuanto existen. Hoy solo los carga `cargar-demo`. La revisión antes de publicar llega con el panel (T08) y los lotes de importación (T11).
  - La base no impide pertenencias solapadas ni una pertenencia a un grupo fuera de las fechas de su legislatura: lo validarán el panel (T08) y el importador (T10). Mientras tanto, un solape deja la cita «Pendiente de revisar», no con un grupo equivocado.
  - Una persona con grupo en dos cámaras a la vez (CAN01 y CAN02) tendría sus citas en conflicto. Para evitarlo, CAN01 tendrá que vincular cada acto a su institución y elegir solo entre los grupos de esa institución.
  - Una cita posterior a la consulta de la fuente de una pertenencia abierta sale «Sin dato publicado» hasta que se vuelva a consultar la fuente. Es el precio de no suponer que nada cambió.
  - La fecha de consulta es de la fuente, y varias pertenencias pueden compartirla, como pasa ya con las citas. Actualizarla significa que se ha vuelto a comprobar todo lo que cita esa fuente. Si no, se alargarían sin comprobar las pertenencias abiertas de otras personas. El panel (T08) y los lotes (T11) tendrán que exigirlo. Si eso no basta, la alternativa es una fecha de comprobación en cada pertenencia («Pendiente»).
  - El cálculo se hace en la API, con las pertenencias de la persona en memoria, y no en SQL.

## D-19 · Directorio con listados pedidos en cada visita y fichas de partido
*3 dic 2026 · T05*
- **Contexto.** T05 pide un directorio de partidos y políticos desde el que se llegue a cada ficha. La compilación (y la CI) no tiene API, y un listado no tiene un 404 que decidir.
- **Decisión.**
  - `/politicos` y `/partidos` se generan en cada visita: llaman a `connection()` al principio y exportan `instant = false`, para que la página espere al listado y lo envíe en el HTML. Con `<Suspense>`, el listado llegaba después de la página y no se veía sin JavaScript. La respuesta de la API se guarda unos minutos con `"use cache"` y las etiquetas `personas` y `partidos`.
  - Si la API falla, el listado muestra «La API no responde…» en su lugar, la página responde 200 y el error queda en el registro de la web.
  - Los listados avisan de que no son una lista completa: la web cubre una muestra de perfiles revisados.
  - La ficha de un partido (`/partidos/[slug]`) sigue D-14, con la etiqueta `partido:{slug}`. Lista las personas cuya pertenencia a él consta en la fuente oficial de su cargo (D-18), cada una con sus periodos y su fuente. No es una lista de afiliados, y no separa «actuales» y «anteriores»: lo dice el periodo, que nunca presenta como vigente un fin que no consta.
  - Listados y personas de un partido van por orden alfabético español del nombre, el mismo criterio para todos. La API lo fija en la consulta con la intercalación `utf8mb4_es_0900_ai_ci` (la ñ, tras la n; sin distinguir acentos ni mayúsculas), así que no depende de la de las columnas.
  - La ficha de persona muestra, antes de las declaraciones, sus cargos y sus grupos y partidos, cada uno con su periodo y su fuente. Un grupo se nombra con su institución y su legislatura.
  - Las piezas que muestran el origen de un dato (fuente, periodo, fechas y textos fijos) pasan a `web/app/_components/`, compartidas por las fichas.
- **Consecuencias.**
  - Una persona o un partido nuevos tardan unos minutos en aparecer, hasta que T09 invalide las etiquetas. Una pertenencia sale en dos fichas: corregirla tendrá que invalidar `persona:{slug}` y `partido:{slug}`, y renombrar un partido, también las fichas de sus personas.
  - Navegar a un listado espera a la API, como abrir una ficha.
  - Las tres rutas de listado (`GET /people`, `GET /parties` y `GET /parties/{slug}`) devuelven todas las filas: hoy personas, partidos y pertenencias se ven en cuanto existen (D-18). Cuando T08 añada la revisión antes de publicar, tendrán que filtrar lo no publicado.
  - El nombre y las siglas de un partido, como el nombre de una persona, se muestran sin fuente propia: el catálogo aún no la tiene (D-18) («Pendiente»).
  - El orden es por nombre completo, es decir, por el nombre de pila: el modelo no separa los apellidos («Pendiente»).
  - Sin paginación: la beta tiene de 10 a 15 perfiles. La búsqueda y los filtros llegan con T06.

## Pendiente
- Cómo se modelan las coaliciones. T04 no las incluye: se decidirá cuando una fuente las necesite, como muy tarde en T10. Mientras tanto, una coalición no se carga como partido.
- Si cada pertenencia necesita su propia fecha de comprobación, en lugar de usar la de consulta de su fuente, que es compartida (D-18). Antes de T08.
- Cómo se registra que una persona no tiene grupo (no adscrita) o no tiene partido, con su fuente. Hoy una pertenencia es siempre a un partido o a un grupo, así que esas citas salen «Sin dato publicado» (antes de T10).
- Si el directorio se ordena por apellido, lo que exigiría separarlo del nombre en el modelo (D-19). Antes de T12, con los perfiles reales.
- De dónde salen el nombre y las siglas de un partido, y el nombre de una persona, que hoy se publican sin fuente (D-19). Antes de T08, que da de alta personas y partidos «con sus fuentes».
- Si se admiten medios como fuente secundaria (`docs/fuentes-y-evidencias.md`).
- Al planificar T10, si se extrae una skill importar-fuente-oficial, con la trazabilidad del origen y la validación del lote, para reutilizarla en CAN04.
- Dónde se despliega la preproducción y la beta (T23).
- Si se añaden tests automáticos de la API antes de T22, y con qué base de pruebas.

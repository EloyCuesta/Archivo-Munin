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
- **Ajuste del 4 dic 2026.** La guía de raíz indica qué leer según el cambio. Las reglas por ruta enlazan a las guías de cada zona y [Verificación local](verificacion.md) recoge los comandos y cuándo reutilizar resultados en la revisión.

## D-12 · Tokens de diseño en CSS, sin librerías
*2 dic 2026*
- **Contexto.** La portada y el roadmap usaban paletas distintas y colores escritos a mano.
- **Decisión.** `web/app/tokens.css` con variables CSS y `light-dark()` para claro y oscuro. Los módulos CSS solo usan tokens.
- **Consecuencias.** Sin Tailwind ni librerías de componentes por ahora. Un color nuevo se añade como token y se documenta en `docs/diseno.md`. Matizada por D-22: una librería sin estilos para las piezas interactivas del panel.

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
  - La configuración inicial de revisiones queda sustituida por D-36.
  - `scripts/check-docs.mjs` comprueba que cada skill tenga sus dos SKILL.md, iguales, y que enlacen su procedimiento.
- **Consecuencias.** Un cambio de pasos se hace en un solo archivo. Un SKILL.md no puede tener nada propio de un agente; si algún día hace falta, habrá que relajar esa comprobación.

## D-18 · Cargos y pertenencias con periodo y fuente; el grupo de cada acto se calcula
*3 dic 2026 · T04*
- **Contexto.** T04 pide que una persona pueda tener varios cargos y que, tras un cambio de grupo, cada acto anterior conserve el grupo que le correspondía. Las fechas solo se guardan si constan en la fuente.
- **Decisión.**
  - Un cargo (`positions`) es de una legislatura, y la legislatura, de una institución. Una pertenencia (`memberships`) es a un partido o a un grupo parlamentario, exactamente uno (restricción `ck_memberships_party_or_group`). Un grupo es de una legislatura.
  - Cargos y pertenencias tienen la fuente obligatoria y referencia opcional. Los catálogos (institución, legislatura, grupo) no tienen fuente; su origen llegará con T10. Los partidos la tienen desde T08 (D-24).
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
  - Cargos y pertenencias no tienen estado de borrador: se ven en cuanto existen, si su persona está publicada y, en una pertenencia a un partido, también el partido (D-24). Los cargan `cargar-demo` y, desde T10, `importar-diputados` (D-26). Desde T11, una persona con un cargo importado no se publica sin la comprobación de su ficha (D-27).
  - La base no impide pertenencias solapadas ni una pertenencia a un grupo fuera de las fechas de su legislatura: desde T11 lo revisa `importar-diputados comprobar` antes de registrar la ficha (D-27), y el panel tendrá que hacerlo cuando edite pertenencias. Mientras tanto, un solape deja la cita «Pendiente de revisar», no con un grupo equivocado.
  - Una persona con grupo en dos cámaras a la vez (CAN01 y CAN02) tendría sus citas en conflicto. Para evitarlo, CAN01 tendrá que vincular cada acto a su institución y elegir solo entre los grupos de esa institución.
  - Una cita posterior a la consulta de la fuente de una pertenencia abierta sale «Sin dato publicado» hasta que se vuelva a consultar la fuente. Es el precio de no suponer que nada cambió.
  - La fecha de consulta es de la fuente, y varias pertenencias pueden compartirla, como pasa ya con las citas. Actualizarla significa que se ha vuelto a comprobar todo lo que cita esa fuente. Si no, se alargarían sin comprobar las pertenencias abiertas de otras personas. Desde T11, `importar-diputados comprobar` no la renueva si otro registro cita esa fuente (D-27), y el panel tendrá que exigirlo cuando edite pertenencias; el de T08 nunca cambia una fuente que ya existe (D-24). Si eso no basta, la alternativa es una fecha de comprobación en cada pertenencia («Pendiente»).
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
  - Una persona o un partido nuevos tardaban unos minutos en aparecer. Desde T08, el panel invalida la etiqueta común `directorio` al guardar algo publicado (D-24). Una pertenencia sale en dos fichas: corregirla tendrá que invalidar `persona:{slug}` y `partido:{slug}`, y renombrar un partido, también las fichas de sus personas.
  - Navegar a un listado espera a la API, como abrir una ficha.
  - Las tres rutas de listado (`GET /people`, `GET /parties` y `GET /parties/{slug}`) devolvían todas las filas: personas, partidos y pertenencias se veían en cuanto existían (D-18). Desde T08 solo devuelven lo publicado (D-24).
  - El nombre y las siglas de un partido, como el nombre de una persona, se mostraban sin fuente propia. Desde T08 la llevan (D-24).
  - El orden es por nombre completo, es decir, por el nombre de pila: el modelo no separa los apellidos («Pendiente»).
  - Sin paginación: la beta tiene de 10 a 15 perfiles. La búsqueda y los filtros llegan con T06.

## D-20 · Búsqueda con el texto completo de InnoDB, temas propios y el partido de la fecha
*3 dic 2026 · T06*
- **Contexto.** T06 pide etiquetar las declaraciones con temas y buscarlas por texto, persona, partido, tema y fechas. Los filtros se tienen que poder combinar, la URL del resultado se tiene que poder compartir y, sin coincidencias, tiene que salir un mensaje claro. El calendario propone la búsqueda de PostgreSQL; la base es MySQL (D-01).
- **Decisión.**
  - **Temas.** Un catálogo propio (`topics`) y una tabla de unión (`statement_topics`). Los tres del calendario (vivienda, sanidad e impuestos) los crea la migración `TemasYBusqueda` con `HasData`, porque son datos reales del archivo y no de demostración; es la excepción que admite `.claude/rules/migraciones-y-modelo.md`. La demo solo etiqueta sus citas. Un tema no lleva fuente ni `isDemo` (qué es: `docs/glosario.md`; cómo se presenta: `docs/fuentes-y-evidencias.md`). Quién los asigna y amplía está pendiente («Pendiente»).
  - **Texto.** Índice `FULLTEXT` de InnoDB sobre `statements.Text` y `MATCH … AGAINST` en modo booleano. La API saca del texto sus palabras (letras, cifras y guiones bajos, que InnoDB también trata como parte de la palabra) y descarta las de menos de tres letras, que el índice no guarda. Exige las demás como principio de palabra (`+vivienda*`), salvo las muy comunes, que solo se buscan si no queda otra. Los operadores que escriba la persona se ignoran. La columna usa la intercalación española (`utf8mb4_es_0900_ai_ci`, la de `Ordering.Spanish`): no distingue tildes ni mayúsculas, pero sí la ñ («año» no es «ano»). Como el proveedor no traduce `EF.Functions.Match`, la consulta del texto se escribe con `FromSql` y el patrón va como parámetro; el resto de filtros se añade con LINQ.
  - **Partido.** Cuenta el que tenía la persona el día de la cita, calculado con la regla de D-18, el mismo que muestra la tarjeta. Una cita cuyo partido no consta o está en conflicto no sale con ningún partido, y la ayuda del filtro lo dice. La base descarta antes a quien nunca tuvo ese partido; el resto se calcula en memoria.
  - **Resultado.** De la más reciente a la más antigua, con el total y, como mucho, las 100 más recientes. Sin filtro de partido, el recuento y las 100 se piden a la base. Sin paginación: si hay más, la página pide acotar la búsqueda.
  - **Web.** `/buscar` es un formulario GET (el componente Form de Next.js) con los filtros en la URL y nombres en español (`q`, `persona`, `partido`, `tema`, `desde`, `hasta`). La URL es el resultado que se comparte y funciona sin JavaScript. Como los listados (D-19), la página llama a `connection()` al principio y exporta `instant = false`, así que los resultados llegan en el HTML. La búsqueda no se guarda en caché; los desplegables usan los listados con caché (`personas`, `partidos` y `temas`). La web revisa las fechas antes de preguntar a la API, para señalar el campo con su nombre en el formulario.
  - **Tarjeta de cita.** La comparten la ficha y la búsqueda (`web/app/_components/statement.tsx`). Sus temas enlazan a la búsqueda de ese tema.
- **Consecuencias.**
  - Sin raíces ni sinónimos: «vivienda» encuentra «viviendas», pero «viviendas» no encuentra «vivienda», e «impuestos» no encuentra «tributos». Los temas cubren esa parte. Si hace falta más, se valorará con los textos reales (T12).
  - La lista de palabras comunes es propia y corta (en la API): artículos, preposiciones, conjunciones y pronombres, sin verbos ni palabras que cambian el sentido («sin», «muy»). La de InnoDB es la inglesa y no quita palabras españolas.
  - Las siglas de dos letras no se pueden buscar por texto, porque el índice no guarda palabras tan cortas (`innodb_ft_min_token_size` vale 3). El efecto no es igual para todos los partidos: unas siglas de cuatro letras se encuentran y otras de dos no. La ayuda del campo y el aviso lo dicen («Pendiente»).
  - El recuento y las citas se leen en dos consultas. Si una cita deja de publicarse entre las dos, no se muestra y se descuenta del total.
  - Cambiar solo los temas de una cita no actualiza su `UpdatedAt`, porque la tabla de unión no tiene fechas. Hoy solo los cambia `cargar-demo`; cuando el panel los edite (T09), tendrá que marcar la cita como cambiada.
  - Lo publicado aparece en la búsqueda al momento: T09 no tendrá que invalidar nada para ella. Cada búsqueda es una petición a la API.
  - El filtro por partido carga en memoria las citas candidatas y las pertenencias de sus personas. Con la muestra de la beta, unos cientos de citas, es inmediato; si el archivo crece mucho, habrá que guardar el partido de cada cita o calcularlo en SQL.
  - Filtrar por grupo parlamentario no entra: el calendario no lo pide. Usaría la misma regla.

## D-21 · Pruebas de accesibilidad automáticas con Playwright y axe
*4 dic 2026*
- **Contexto.** La accesibilidad solo la revisaba a mano el equipo, y la integración continua no probaba nada de lo que se ve: un cambio de un token podía dejar texto sin contraste suficiente sin que nada fallara.
- **Decisión.**
  - Dos dependencias de desarrollo con versión exacta: `@playwright/test` (navegador y ejecutor de pruebas) y `@axe-core/playwright` (las reglas de axe-core).
  - `web/e2e/accesibilidad.spec.ts` abre cada página pública contra la web compilada (`next start` en el puerto 3100) y exige:
    - ninguna infracción de las reglas de WCAG 2.2 de nivel A y AA;
    - un solo `h1`;
    - ningún desborde horizontal.
  - `web/playwright.config.ts` repite cada página en los cuatro casos de `docs/diseno.md`: escritorio y móvil (360 px), en claro y en oscuro.
  - En la CI corre sin API, como el resto del trabajo de la web: los listados, la búsqueda y las fichas se prueban en sus estados de error. En local, con la API encendida, se prueban también con datos.
  - Se ejecuta con `npm run test:a11y`, después de `npm run build`. La variable opcional `CHROMIUM_PATH` usa un Chromium ya instalado, de otra versión que la de Playwright.
- **Consecuencias.**
  - La CI tarda uno o dos minutos más: instala Chromium y abre cada página de la lista en 4 casos.
  - axe encuentra solo una parte de los problemas (contraste, nombres, etiquetas, estructura). El teclado, el orden del foco, los textos y la fuente junto al dato requieren revisión manual.
  - Sin API, la búsqueda no carga sus desplegables y muestra «La API no responde» en lugar del formulario: en la CI no se prueban el formulario, los resultados, el error de fechas ni las fichas con citas («Pendiente»).
  - Una página nueva se añade a la lista de la prueba.

## D-22 · React Aria Components para el panel y patrones de GOV.UK como referencia
*4 dic 2026*
- **Contexto.** El panel (T07 a T09, T11 y T21) necesitará formularios con validación, fechas en español, desplegables con búsqueda, diálogos de confirmación y tablas. Hacerlos accesibles a mano es lo más costoso de la interfaz, y D-12 descartaba las librerías de componentes porque imponen su diseño.
- **Decisión.**
  - `react-aria-components` (Adobe, Apache-2.0) para esas piezas. No trae estilos: se le dan con CSS Modules y tokens, mediante sus atributos de estado (`[data-invalid]`, `[data-focus-visible]`, `[data-selected]`). Trae de serie el idioma `es-ES` en fechas, números y textos para lectores de pantalla.
  - Solo en componentes de cliente del panel. Las páginas públicas siguen siendo de servidor y funcionan sin JavaScript.
  - Se instala con versión exacta cuando llegue la primera pieza que la necesite: fechas en español, un desplegable con búsqueda o un diálogo de confirmación.
  - Los patrones del GOV.UK Design System como referencia, sin instalar su paquete: resumen de errores de un formulario, lista de resumen, comprobar respuestas antes de enviar y aviso destacado. Se reescriben con tokens y se documentan en `docs/diseno.md` cuando existan.
  - Los gráficos (votaciones en T13, importes en T17) empiezan con SVG o HTML propio. Solo si no basta se valora Observable Plot, que puede generar el SVG en el servidor.
- **Alternativas.**
  - Base UI: estable y muy activa, pero con menos idioma de serie.
  - Radix Primitives: se mantiene, pero avanza despacio y acumula incidencias.
  - Ariakit: sigue en versiones 0.x.
  - Kits con estilos (MUI, shadcn/ui, Tailwind): imponen su diseño, contra D-12.
- **Consecuencias.**
  - El panel carga el JavaScript de las piezas que use; la web pública no carga ninguno.
  - Una dependencia más que actualizar.
- **Ajuste del 4 dic 2026.** Se decidió instalarla al empezar T08, pero T08 se terminó sin ella: sus formularios solo tienen campos de texto, una URL y una fecha, que el HTML nativo resuelve con la validación en el servidor y sin JavaScript (D-24). Se instalará con la primera pieza que la necesite, probablemente en T09.
- **Ajuste del 5 dic 2026.** T09 tampoco la trae: la persona de una cita se elige en un `<select>` nativo, las fechas son `type="date"` y retirar es un formulario aparte con un motivo obligatorio, sin diálogo (D-25). Sigue esperando a la primera pieza que la necesite.

## D-23 · Panel con cuentas internas y API cerrada por defecto
*3 dic 2026 · T07*
- **Contexto.** T07 protege el panel: una petición directa sin credenciales no puede crear, modificar ni publicar datos. Aún no hay rutas que escriban datos; llegan con T08 y T09 y tienen que nacer protegidas.
- **Decisión.**
  - **Cuentas.** Tabla `accounts`: nombre en minúsculas (`[a-z0-9._-]`, de 3 a 64) y el hash de la contraseña. El hash es PBKDF2 con `PasswordHasher` de ASP.NET Core Identity, que ya trae el framework: no hay dependencia nueva. Una sola clase de cuenta, sin roles («Pendiente»).
  - **`crear-cuenta`.** La cuenta se crea, y su contraseña se cambia, con `dotnet run --project api/ArchivoMunin.Api -- crear-cuenta nombre`. Pide la contraseña dos veces por el terminal sin mostrarla, exige al menos 12 caracteres y guarda solo el hash. Ninguna contraseña pasa por el `.env`, los argumentos, Git ni el registro. Sobre una cuenta que existe, cambia la contraseña, la desbloquea, la deja activa y cierra sus sesiones.
  - **Sesiones.** `POST /auth/login` devuelve un token aleatorio de 32 bytes; la base guarda solo su SHA-256 (`account_sessions`). Una sesión dura 8 horas desde que se abre, se use o no, y `POST /auth/logout` la anula. Una cuenta desactivada pierde sus sesiones abiertas.
  - **Intentos fallidos.** Cualquier fallo da la misma respuesta (401), y sin cuenta que comprobar se verifica un hash ficticio para tardar lo mismo: no se revela qué cuentas existen. Tras 5 fallos seguidos, la cuenta se bloquea 15 minutos. Cada intento se cuenta como fallo antes de comprobar la contraseña, en una transacción corta (`SELECT … FOR UPDATE`), y se descuenta si acierta: peticiones en paralelo no pasan de 5, y la comprobación, que es lo que tarda, se hace sin bloquear la fila. Si los intentos sobre una cuenta esperasen a los anteriores, dos peticiones a la vez revelarían que existe. Un intento que se corta a medias cuenta como fallo.
  - **Cerrado por defecto.** La política por defecto de ASP.NET Core exige una sesión válida en toda ruta. Las públicas se abren expresamente con `AllowAnonymous`, en un grupo de `Program.cs`. Al arrancar, `EndpointGuard` comprueba que ninguna ruta que no sea GET o HEAD quede abierta; si la hay, la API no arranca. La única excepción marcada es entrar (`AllowAnonymousWrite`). Las rutas de T08 y T09 nacen protegidas sin hacer nada.
  - **Web.** La web guarda el token en la cookie `munin_sesion`: `httpOnly`, `SameSite=Lax`, solo para `/panel` y, en producción, solo por HTTPS. Caduca con la sesión. Lo envía a la API en `Authorization: Bearer` desde el servidor, nunca desde el navegador, así que la API no necesita CORS ni cookies propias. `proxy.ts` manda a `/panel/entrar` a quien no tiene la cookie (307, funciona sin JavaScript); si la sesión vale, lo decide la API en cada petición, sin caché. Entrar y salir son Server Actions, con la comprobación de origen de Next.js contra CSRF.
- **Consecuencias.**
  - Sin sesión, una ruta que no existe, o un método que la ruta no admite, responde 401 y no 404 o 405: la API no dice qué existe a quien no ha entrado.
  - Una comprobación de autorización por ruta de escritura sigue haciendo falta: la política por defecto exige una sesión, no un permiso concreto. Si llegan roles, cada ruta pedirá el suyo.
  - Con la API caída, salir borra la cookie pero no anula la sesión, que vale hasta que caduca. La web lo avisa.
  - Las sesiones caducadas y cerradas se quedan en la tabla («Pendiente»).
  - El bloqueo permite a cualquiera bloquear una cuenta durante 15 minutos si sabe su nombre. Es el precio de frenar las pruebas de contraseñas.
  - Con una contraseña mala, una cuenta que existe tarda unos milisegundos más que una que no existe, porque se guarda el intento. Se acepta: medirlo exige muchas peticiones, y cada cinco bloquean la cuenta.

## D-24 · Partidos y personas desde el panel, con la fuente de su nombre
*4 dic 2026 · T08*
- **Contexto.** T08 pide formularios privados para crear y editar partidos y personas, con validación, registro de origen y enlaces públicos estables, y que lo publicado se encuentre en el directorio. D-19 dejó dos cosas para T08: filtrar lo no publicado y dar fuente al nombre. Las pertenencias y los cargos quedan para T10 y T11.
- **Decisión.**
  - **Estado.** `parties` y `people` tienen `Status`, borrador o publicado, como las citas. La migración `PartidosYPersonasEditables` deja en borrador las filas que ya existían, porque ninguna tenía fuente; `cargar-demo` da a las de demo una fuente ficticia y las publica.
  - **Fuente del nombre.** Cada partido y cada persona guarda `SourceId` y `Reference`. Publicar exige fuente: lo comprueba la API y, en la base, `ck_parties_published_has_source` y `ck_people_published_has_source` (como D-09). Qué fuentes valen: `docs/fuentes-y-evidencias.md`. La API comprueba la forma de la URL (`https://` o `http://`), no su dominio: que la fuente sea la oficial es un control editorial de quien publica, sin lista de dominios.
  - **Fuentes compartidas.** El formulario envía los datos de la fuente. Si coinciden con los de la actual, se queda; si cambia alguno, se crea una fuente nueva. El panel nunca edita una fuente que ya existe: pueden citarla otras filas, y cambiar su fecha de consulta daría por comprobado todo lo que la cita (D-18). La fuente nueva no puede tener una fecha de consulta anterior a la de la actual, para que el dato no parezca comprobado antes de lo que se comprobó, y es de demostración si el registro lo es.
  - **Enlace.** El slug se genera del nombre al crear: sin tildes, la ñ como n, con guiones, hasta 100 caracteres y con «-2», «-3»… si ya existe. Se puede cambiar mientras es borrador; desde que se publica, la API rechaza cambiarlo.
  - **Duplicados.** Dos partidos no pueden tener el mismo nombre ni las mismas siglas, sin distinguir tildes ni mayúsculas. Lo comprueba la API y lo garantizan los índices únicos `IX_parties_Name` e `IX_parties_ShortName`, también con dos altas a la vez. Los dos usan la intercalación de la columna (`utf8mb4_0900_ai_ci`), que tampoco distingue la ñ de la n: es más estricta que el orden de los listados, y para nombres de partido no se ha encontrado un caso en que importe. Dos personas sí pueden llamarse igual: las distingue el enlace.
  - **Textos.** La API recorta y normaliza (NFC) los textos, y rechaza los caracteres que no se ven o cambian cómo se lee el texto (marcas de dirección, espacios de ancho cero, separadores): un nombre publicado se tiene que leer igual que se guardó. Una URL no puede llevar un usuario delante del servidor, que haría pasar otra web por la oficial. Las rutas del panel admiten cuerpos de hasta 64 KB.
  - **Concurrencia.** `UpdatedAt` es el control de concurrencia de `parties` y `people`: si otra petición cambia el registro entre que un guardado lo lee y lo escribe (por ejemplo, lo publica mientras se guarda un enlace nuevo), el guardado no se aplica y la API responde 409. Así, un enlace publicado no cambia ni por una carrera.
  - **Editar lo publicado.** El cambio se aplica al guardar, con las mismas comprobaciones, y la fuente no se puede quitar. El historial de correcciones llega con T09. El nombre de algo publicado solo se corrige: un cambio de denominación (un partido que pasa a llamarse de otra forma) aún no se registra como tal, y el nombre nuevo se vería también en las citas y pertenencias anteriores. El campo lo advierte («Pendiente»).
  - **Visibilidad.** Lo público solo muestra personas y partidos publicados: listados, fichas y personas de la ficha de un partido. Una pertenencia a un partido sin publicar no se muestra ni atribuye partido a una cita, y tampoco cuenta para detectar un conflicto: si coincide en fechas con otra a un partido publicado, la cita muestra el publicado. Hoy solo puede pasar por SQL, porque el panel no edita pertenencias. Las citas de una persona sin publicar no salen ni en su ficha ni en la búsqueda.
  - **Rutas.** `/panel/parties` y `/panel/people`: listar, leer, crear, guardar y publicar. Exigen sesión por la política por defecto (D-23). Los errores van con `ValidationProblem`, por campo (`docs/api.md`).
  - **Caché.** Las cuatro funciones con caché del directorio (`web/lib/people.ts` y `web/lib/parties.ts`) llevan además la etiqueta `directorio`. La Server Action que guarda o publica algo publicado la invalida con `updateTag`, y el cambio sale en la siguiente visita, también en una ficha que antes daba 404. Es una sola etiqueta porque un nombre aparece en varias páginas: el de una persona, en la ficha de cada partido al que perteneció.
  - **Web.** Los formularios siguen el patrón de «Entrar» (D-23): Server Actions que redirigen con un código en la URL (`?error=`, `?guardado=`), cuyo texto la página busca en una lista fija. Los atributos HTML (`required`, `maxLength`, `pattern`, `type`) repiten los límites de la API; la URL lleva además un `pattern` que frena `ftp://`, que `type="url"` acepta. Tras un rechazo, cada campo con problema lleva su motivo debajo y el foco va al primero, también a la vista con JavaScript. Un borrador tiene «Guardar borrador» y «Guardar y publicar» (con `formAction`); algo publicado, «Guardar cambios». Funcionan sin JavaScript. No usan React Aria: ninguna de sus piezas hace falta aún (D-22).
- **Consecuencias.**
  - Si la API rechaza un envío, la página vuelve con lo que había guardado y el aviso, y lo escrito se pierde. Los atributos HTML frenan casi todos los rechazos antes de enviar.
  - Las fuentes que dejan de citarse se quedan en la tabla.
  - Lo que cambia por SQL o con `cargar-demo` sigue tardando unos minutos en verse: solo el panel invalida la caché.
  - Si dos personas tienen abierto a la vez el mismo registro, gana la última que guarda: el control de concurrencia solo cubre el instante del guardado, no el tiempo que el formulario está abierto («Pendiente»). Un cambio por SQL tiene que cambiar `UpdatedAt` para que lo cubra.
  - Los registros de demostración se pueden editar desde el panel, y nada impide quitarles «(ficticio)» del nombre hasta la siguiente carga de la demo. Lo frena el aviso de la página; va con los roles del panel («Pendiente»).
  - Un alta deja una fila aunque nunca se publique: retirar y borrar no entran en T08 («Pendiente»).

## D-25 · Citas desde el panel, con historial de cambios y retirada
*5 dic 2026 · T09*
- **Contexto.** T09 pide gestionar desde el panel el borrador, la publicación, la corrección y la retirada de las citas, con su autor, su fecha, su fuente y su localizador, y un historial de cambios autorizado. D-24 dejó para T09 el historial de correcciones de partidos y personas, el control de las ediciones con el formulario abierto y la decisión sobre los roles; `docs/arquitectura.md`, si separar casos de uso.
- **Decisión.**
  - **Rutas.** `/panel/statements`: listar, leer, crear un borrador, guardar, publicar y retirar. Exigen sesión (D-23) y siguen las reglas de D-24: errores por campo, textos normalizados, una fuente que ya existe no se edita, y publicar exige fuente, también en la API.
  - **Corrección.** Cambiar algo publicado (una cita, una persona o un partido) es una corrección: exige un motivo de hasta 500 caracteres y se ve en la web al guardarla. La persona de una cita publicada no cambia: si se le atribuyó por error, se crea otra con quien la dijo y se retira la primera, con el número de la nueva en el motivo.
  - **Retirada.** Solo de citas. Pasa a `Retired` con un motivo: deja de verse en la ficha, los listados y la búsqueda, y se queda en el panel con su historial. No tiene vuelta atrás: una cita retirada no se edita ni se vuelve a publicar, para que retirar y republicar no sirva para cambiar una cita sin que conste como corrección. Si hace falta, se crea otra.
  - **Historial.** Tabla `revisions`: cada alta, guardado con cambios, publicación, corrección y retirada de una cita, una persona o un partido, con la cuenta, el momento, la acción, el motivo y los campos que cambiaron, con su valor antes y después (JSON). Se escribe en el mismo `SaveChanges` que el cambio. Un guardado sin cambios no deja entrada ni cambia `updatedAt`. Una restricción exige que cada entrada sea de un solo registro y otra, el motivo en las correcciones y las retiradas.
  - **Qué ve el público.** Una cita corregida después de publicarse lleva en la web la fecha de su última corrección («Corregida en el archivo», para que no se lea como una rectificación de quien la dijo), que la API calcula del historial (`correctedOn`). Cuenta cualquier corrección guardada con la cita publicada, también la que solo renueva la consulta de la fuente o la hecha con su persona en borrador. El motivo y lo que cambió solo se ven en el panel. Resuelve la cuestión de `docs/fuentes-y-evidencias.md` sobre cómo se muestran las correcciones.
  - **Sin roles.** Cualquier cuenta crea, publica, corrige y retira; el historial registra cuál. Los roles siguen pendientes.
  - **Concurrencia.** `UpdatedAt` es ya el control de concurrencia de `statements`, como de `parties` y `people`. Además, los formularios envían el `updatedAt` que leyeron y la API responde 409 si ya no es el de la base: una edición no pisa otra hecha con el formulario abierto. «Guardar y publicar» publica con el `updatedAt` que devuelve el guardado. Para que las versiones coincidan, `MuninDbContext` trunca las fechas a microsegundos, lo que guarda `datetime(6)`. Resuelve el «Pendiente» de D-24.
  - **Demo.** Las citas de demostración son solo las que carga `cargar-demo` (`docs/fuentes-y-evidencias.md`): el panel no da citas a una persona de la demo ni cambia la persona de una cita de la demo. `cargar-demo` deshace los cambios del panel en los registros de la demo, también el texto, la fecha y el estado de sus citas (una retirada vuelve), y borra su historial: la carga sigue siendo repetible y no deja marcas de corrección. Reconoce cada cita por su texto, su fecha o, si cambiaron los dos, su orden de alta.
  - **Capas.** Sigue siendo una sola capa: las rutas validan y guardan, con las reglas comunes en `api/ArchivoMunin.Api/Panel/DirectoryEditing.cs` y el historial en `api/ArchivoMunin.Api/Panel/Revisions.cs`. Se volverá a valorar separar casos de uso cuando el importador de T10 y T11 escriba datos fuera del panel.
  - **Web.** `/panel/citas`: la lista por estado, el alta (quién la dijo, el texto y la fecha) y la página de cada cita, con su formulario, «Retirar» en un formulario aparte con su motivo, y el historial. La persona se elige en un `<select>` nativo y la fecha con `type="date"`; todo funciona sin JavaScript y React Aria sigue sin hacer falta (D-22). En personas y partidos publicados, «Guardar cambios» pasa a ser «Guardar corrección», con el campo del motivo, y su página muestra el historial.
- **Alternativas.**
  - Una tabla de historial por entidad: tres tablas iguales.
  - Guardar la versión completa en cada cambio: más fácil de leer, pero repite todos los campos y esconde qué cambió.
  - Una retirada reversible.
  - Mostrar en la web qué cambió y por qué: se deja en el panel, y la web muestra la fecha.
  - Enlazar en la base la cita nueva con la retirada a la que sustituye: por ahora basta el motivo de la retirada.
- **Consecuencias.**
  - El historial empieza con T09. Lo anterior, lo que cambia por SQL y lo que hace `cargar-demo` no consta, y un cambio por SQL tampoco cambia `correctedOn`.
  - Si la API rechaza un envío, lo escrito se pierde, también el motivo (como en D-24).
  - Las personas y los partidos no se retiran («Pendiente»).
  - Una cita que nunca se publica se queda como borrador o retirada: no se borra.
  - La revisión de cargos y pertenencias antes de publicarlas, la validación de solapes y el registro de los cambios de periodo, que `docs/modelo-de-datos.md` situaba en T09, pasan a T10 y T11.
  - Asignar temas desde el panel no entra en T09 («Pendiente»).

## D-26 · Diputados del Congreso por lotes de ficheros oficiales, con el `codParlamentario` como identificador
*8 dic 2026 · T10*
- **Contexto.** T10 pide elegir una legislatura según la disponibilidad oficial e importar por comando con el identificador de la institución, la URL y la fecha de consulta, empezando por una muestra reproducible. Los ficheros abiertos de diputados del Congreso no traen identificador. El `codParlamentario` solo está en el buscador de su web. Seguían pendientes las coaliciones, la fecha de comprobación de cada pertenencia y la skill de importación.
- **Decisión.**
  - **Legislatura.** La XV, la que los datos abiertos dan como actual (LEGISLATURAACTUAL «S» en el fichero de diputados de todas las legislaturas). La XVI no aparece en ellos. Su inicio sale de ese fichero, que no le da fecha de fin. El razonamiento y las columnas están en `docs/importacion.md`.
  - **Lote.** Una carpeta con los ficheros de diputados en activo y de baja (JSON), la respuesta del buscador para la legislatura y `lote.json`, que da la URL oficial, la última actualización y la fecha de consulta. `importar-diputados carpeta` lo lee y lo comprueba entero antes de tocar la base, y escribe en una transacción. Desde T11, en pasos separados (D-27).
  - **Identificador.** Cada fila de los ficheros se empareja con la del buscador que tiene el mismo nombre, la misma circunscripción y la misma fecha de alta, y toma su `codParlamentario`. Va en `positions.ExternalId`, único con la legislatura: por él, repetir un lote no duplica nada. Una fila que no casa con exactamente una del buscador, o que no dice lo mismo, se rechaza. No se empareja solo por el nombre. En el lote del 8 dic 2026 casan las 412.
  - **Qué crea.** Por cada fila nueva, una persona en borrador, su cargo («Diputada por Madrid», desde la condición plena hasta la baja), su grupo con sus fechas y una fuente: la ficha del diputado en congreso.es, con un título como el de la página (comprobado en tres fichas) y la fecha de consulta del lote. Esa fuente acredita el nombre, el cargo y el grupo, porque la ficha muestra los tres. Si no existen, crea también la institución, la legislatura y los grupos. Siguen sin fuente en la base, como en D-18: el inicio de la legislatura sale de `legislature.source` en `lote.json`, y los grupos, de los ficheros.
  - **Formación electoral.** La candidatura, tal como figura en FORMACIONELECTORAL (un partido, una federación o una coalición), se guarda tal cual en el cargo (`positions.ElectoralList`). No es una pertenencia a un partido: no se crean partidos ni se modelan las coaliciones. Resuelve ese «Pendiente» para el Congreso.
  - **Lo que ya está.** Una fila cuyo `codParlamentario` ya está en la legislatura no se toca. Una persona con el mismo nombre que otra de la base, o que otra fila nueva del lote, no se importa: queda retenida para la revisión de duplicados (T11, D-27).
  - **Muestra.** `datos/congreso/xv/muestra`: de cada fichero, la primera fila de cada grupo (18 diputados) y sin la biografía, que no se importa. `scripts/muestra-diputados.mjs` la rehace desde el lote completo, que no se guarda en el repositorio.
  - **Capas.** El importador va en `api/ArchivoMunin.Api/Import/`, aparte del panel. Comparte con él las reglas de texto y los enlaces, no los casos de uso: el panel valida un formulario y el importador, un fichero.
  - **Skill.** No se extrae `importar-fuente-oficial`: el importador solo lee el formato del Congreso. Se valorará en CAN04, con la segunda fuente.
- **Alternativas.**
  - Citar el fichero de datos abiertos en lugar de la ficha: su URL lleva la fecha y la hora en que se generó y cambia cada día, así que no sirve para comprobar el dato después.
  - Una legislatura cerrada, como la XIV, con todas las bajas: no es la actual, y las citas de T12 son de la XV.
  - Leer cada ficha para tener los grupos anteriores: 412 páginas HTML por lote. Fuera del alcance de T10.
  - Los ficheros CSV o XML: los mismos datos, y el JSON se lee sin dependencias.
- **Consecuencias.**
  - Los ficheros solo traen el grupo actual, o el último de quien causó baja. Una cita anterior a un cambio de grupo sale «Sin dato publicado» hasta que alguien añada el grupo anterior. Tampoco se importa a quién sustituye quien llegó por sustitución; su cargo sí, desde su condición plena.
  - No se importa ningún partido: la formación electoral va en el cargo y no es una pertenencia. Mientras no se decida de dónde sale el partido de un diputado («Pendiente»), sus citas salen con el partido «Sin dato publicado» y el filtro por partido de la búsqueda no las encuentra (D-20). Es el mismo criterio para todos.
  - La fecha de consulta de la ficha es la del lote: ese día se descargaron los ficheros abiertos, que dan el cargo y el último grupo de la ficha, no los anteriores. La ficha solo se abrió en tres filas (T10). Por eso una persona importada no se publica hasta que alguien abre su ficha, comprueba el nombre, el cargo y el grupo, y pone a su fuente la fecha de esa comprobación (`docs/fuentes-y-evidencias.md`). Desde T11 lo registra `importar-diputados comprobar` (D-27).
  - Cada persona importada tiene su propia fuente, así que renovar la consulta de una no alarga las pertenencias de otras (D-18). Para lo importado no hace falta una fecha de comprobación en cada pertenencia.
  - Un cambio entre dos lotes (una baja, un cambio de grupo o de nombre) no se aplica, porque la fila ya importada no se toca. Tampoco se renueva la fecha de consulta, así que una cita posterior a la del primer lote sale «Sin dato publicado» en el grupo aunque el nuevo lo confirme (D-18). Desde T11, la vista previa da esos cambios como conflictos y no los aplica (D-27).
  - El importador no escribe en el historial (`revisions`), que exige una cuenta del panel. Desde T11, cada ejecución queda en su propio registro (D-27).
  - Las personas importadas son borradores: no se ven en la web, ni su cargo ni su grupo. Desde T11, la API no las publica sin comprobar su ficha (D-27). El panel no muestra sus cargos ni sus grupos, y al publicar una persona aparecen a la vez, porque no tienen borrador.
  - El buscador no es un fichero de datos abiertos, sino la respuesta que usa su propia página. Si cambia su formato, el lote no se lee y el comando lo dice.
  - El orden de las fechas de cada fila se valida al importar: condición plena, grupo y baja, dentro de la legislatura. Lo que D-18 dejaba a la base sigue sin comprobarse en ella.

## D-27 · Lotes en pasos separados, con registro, y la ficha comprobada antes de publicar
*8 dic 2026 · T11*
- **Contexto.** T11 pide separar la vista previa, la revisión y la aplicación de un lote, registrar cada ejecución y sus errores, y distinguir altas, coincidencias y conflictos sin pisar las correcciones manuales. Quedan fuera sobrescribir en automático, las colas y el planificador. Seguían pendientes la revisión de cargos y pertenencias antes de publicar (D-18) y cómo renovar la fecha de consulta de una persona importada tras abrir su ficha (D-26).
- **Decisión.**
  - **Pasos.** `importar-diputados vista-previa carpeta` clasifica cada fila y solo escribe en el registro. `decidir N cod misma-persona enlace` u `otra-persona` guarda en la vista previa N la decisión sobre una retenida. `aplicar carpeta N` aplica esa vista previa. La orden de un solo paso de T10 desaparece.
  - **Clases.** Alta, coincidencia (ya importada, y la base dice lo mismo), conflicto (ya importada, y la base dice otra cosa), retenida (posible duplicado por el nombre) y rechazada. Un conflicto da cada campo con los dos valores y avisa si el nombre se cambió en el panel, según su historial. Las reglas están en `docs/importacion.md`.
  - **Aplicar lo revisado.** Solo una vez por vista previa, con el mismo lote (SHA-256 de `lote.json` y de los tres ficheros) y si la base da a cada fila la misma clase, frente a la misma persona. Comprueba y escribe en una transacción, y cambia la versión de la persona a la que añade un cargo, para que el panel no la publique a la vez. Crea las altas y las retenidas decididas, y no toca lo que ya estaba.
  - **Conflictos.** No se aplican: la base conserva lo suyo, también lo que se cambió en el panel, y el conflicto sale en cada vista previa mientras la base y el lote no coincidan. Aún no hay cómo resolverlo («Pendiente»). Mientras dure, `comprobar` no registra la ficha de ese cargo.
  - **Duplicados.** «La misma persona» añade el cargo y el grupo a un borrador con exactamente el mismo nombre (si solo difiere en tildes o mayúsculas, se corrige antes en el panel, para no dejar un conflicto en cada vista previa), que no sea de la demo ni tenga ya un cargo importado en la legislatura. «Otra persona» da de alta aparte. Sin decisión, la fila no se importa.
  - **Registro.** Cada vista previa, decisión, aplicación y comprobación con fecha, también la que no hace nada, queda en `import_runs` con su código de salida y su motivo, y cada fila en `import_run_items`, con su clase, su detalle, su persona y la decisión. Así, cambiar una decisión no borra la anterior. No pasa por el historial del panel, que exige una cuenta, no guarda quién ejecuta la orden y no se publica.
  - **Comprobación.** `importar-diputados comprobar legislatura cod fecha` registra que alguien abrió la ficha ese día y la comparó con lo importado: la fecha pasa a la fuente de la ficha y a `positions.CheckedOn`, y cambia la versión de la persona, para que un formulario del panel abierto antes no la pise. Antes revisa lo que D-18 dejaba para la revisión (que ningún otro registro cite esa fuente, que las pertenencias no se solapen y que el grupo no se salga de su legislatura) y que la última vista previa no dé un conflicto en ese cargo.
  - **Publicar.** La API no publica a una persona con un cargo importado sin comprobar (400 con la clave `positions`), y el panel lo avisa. La comprobación es necesaria, no suficiente: antes de publicar la primera persona importada falta decidir la fecha de última actualización que pide el aviso legal (D-26, «Pendiente»). Desde T12, la base la guarda y la web la muestra (D-28).
- **Alternativas.**
  - Un solo comando con una opción de ensayo: no deja decidir los duplicados entre la vista y la aplicación, ni garantiza que se aplique lo que se vio.
  - Una orden que resuelva conflictos sobrescribiendo: el calendario la deja fuera, y la corrección del panel se perdería sin rastro en su historial.
  - Revisar el lote en el panel: pediría pantallas de cargos y pertenencias que aún no existen.
  - Separar el importador en casos de uso compartidos con el panel: solo comparten la consulta de publicar, así que se mantiene la capa única (`docs/arquitectura.md`).
  - Renovar la fecha de consulta desde el panel: el panel no cambia una fuente que ya existe (D-24) y no edita cargos ni pertenencias.
- **Consecuencias.**
  - Importar pide al menos dos órdenes. Volver a aplicar un lote pide otra vista previa.
  - La comprobación la hace una persona: el comando no abre la ficha, y la fecha registrada es la declaración de quien ejecuta la orden, que el registro no identifica. El registro guarda la fecha que había antes.
  - Renovar la comprobación de una persona publicada cambia lo que se ve, sin motivo ni historial: su fecha de consulta y, por D-18, hasta dónde acredita su pertenencia abierta. Es una excepción a la regla de las correcciones (`docs/fuentes-y-evidencias.md`).
  - Una persona ya publicada no se une a una fila importada, porque su cargo y su grupo se verían sin comprobar: la fila se queda sin importar.
  - Un conflicto en un cargo o en un grupo no tiene aún cómo resolverse: el panel no los edita («Pendiente»).
  - El registro crece con cada ejecución: 412 filas por cada vista previa o aplicación de la XV. No se poda.

## D-28 · Citas del piloto: portavoces de los grupos, su primera intervención en el Diario de Sesiones y la fecha de actualización de lo importado
*8 dic 2026 · T12*
- **Contexto.** T12 pide preparar 20–30 citas de varios grupos entre los perfiles piloto, contrastadas con su original, con autor, fecha, fuente y página o sección, y anotar la cobertura por grupo y la regla de selección. Quedan fuera el OCR masivo, sacar citas de resúmenes y publicar el lote sin revisión. Antes de T12 había que decidir el criterio de los perfiles, los medios como fuente, el partido de los diputados importados, los temas, el orden por apellido y las siglas de dos letras. Antes de publicar la primera persona importada, la fecha de última actualización que pide el aviso legal del Congreso (D-26, D-27).
- **Decisión.**
  - **Perfiles.** 13, con la regla que eligió la persona responsable: el portavoz titular de cada uno de los nueve grupos de la XV y, en los cuatro con más diputados al disolverse la Cámara (Popular, Socialista, VOX y Plurinacional SUMAR), el primero de sus portavoces adjuntos en la lista de la Junta, que los ordena por apellido. Salen de la Junta de Portavoces de congreso.es, consultada el 8 dic 2026, con quien ocupaba el puesto el 6 oct 2026, el día de la disolución (Real Decreto 806/2026). Del Mixto, cuya portavocía rota, quien era titular ese día. La regla y la cobertura están en `docs/fuentes-y-evidencias.md`, y la lista, en `datos/congreso/xv/citas-piloto/LEEME.md`.
  - **Citas.** De cada perfil, los dos últimos días de Pleno antes de la disolución en que intervino, según los diarios de esas sesiones. De cada día, el primer párrafo con contenido de su primera intervención, recortado a 500 caracteres por frases completas. Es una regla mecánica, igual para todos: nadie elige las frases. Salen 26, dos por perfil.
  - **Fuente.** El texto íntegro del Diario de Sesiones en congreso.es, en HTML, con las páginas marcadas. Lleva el título del diario, «Congreso de los Diputados» como editor, la fecha de la sesión como fecha del documento y la de consulta. Los días salen de los diarios del Pleno del periodo (núms. 191 a 210, sin el 200, que es de la Diputación Permanente), y los expedientes y el texto, del diario de cada cita. Al principio, los días se tomaron de la lista de intervenciones de cada diputado, y a tres perfiles les faltaba el Pleno del 16 sep 2026 (núm. 205): la revisión editorial lo vio, y sus citas se cambiaron por las de ese día.
  - **Referencia.** La página o las páginas, lo que se debatía y el expediente. Lo que se debatía sale del epígrafe del diario: a quién se dirige una pregunta; quién comparece y sobre qué; o la fase y la iniciativa, sin fechas y sin los números de las normas que cita, con su objeto abreviado si no cabe en los 200 caracteres de la referencia. De una intervención en catalán, euskera o gallego se cita la traducción que publica el diario, y la referencia lo dice (5 de las 26).
  - **Contraste.** Un script comparó cada cita con el diario: el texto literal tras la etiqueta de quien habla, en las páginas de la referencia, en su primera intervención del día y con el corte de la regla; sus dos días, con los dos últimos diarios del Pleno en que aparece esa etiqueta; y lo que la referencia dice del debate, con el epígrafe. Coinciden las 26. El HTML pierde los guiones de algunas palabras compuestas, muestra las rayas como guiones y no distingue la traducción del original, así que esas citas se miran en el PDF antes de publicarse. El PDF solo confirma: la cita sigue literal al HTML, que es su fuente, aunque el PDF dé otro signo, y no se publica si da otras palabras. Cada traducción se compara, además, con el original de la misma página: si cambia el sentido, la cita no se publica.
  - **Borradores.** Las citas entran como borradores, sin temas, por las rutas del panel. Una persona las contrasta y las publica; antes publica a quien las dijo, con su ficha comprobada (D-27). El lote, con su comprobación, está en `datos/congreso/xv/citas-piloto/`.
  - **Fecha de actualización.** La nueva columna `sources.LastUpdatedOn` guarda la última actualización de los datos según quien los publica. El importador la toma del `lastModified` del fichero de diputados de cada fila, que pasa a ser obligatorio en `lote.json`, como el día en hora peninsular. La API pública la da en cada fuente (`lastUpdatedOn`), y la web la escribe tras la de consulta: «consultada el … · datos actualizados el …», porque es la fecha de los ficheros, no la de la ficha enlazada. El panel no la escribe ni la muestra. Resuelve el «Pendiente» de D-26.
  - **Lo demás que estaba pendiente.** El piloto solo cita el Diario de Sesiones, sin medios. El partido sigue «Sin dato publicado», como en D-26. Las citas no llevan temas hasta que haya un criterio escrito. El directorio sigue ordenado por nombre. Ninguna de las 26 citas lleva siglas de dos letras (sí VOX y BNG). Todo ello sigue en «Pendiente», con un plazo nuevo.
- **Alternativas.**
  - Elegir las citas por su interés o por tema: pide un criterio editorial que aún no existe y es difícil de aplicar igual a todos.
  - El mismo número de perfiles en cada grupo: con uno, el piloto se queda en nueve perfiles, y con dos, en dieciocho, fuera de los 10–15 que fija el calendario.
  - Dar en la referencia solo el tipo de iniciativa, la fase y el expediente: hay que buscar el expediente para saber a quién se preguntaba o qué se debatía.
  - El PDF del diario como fuente: es la edición oficial, con la misma paginación, pero congreso.es lo descarga en lugar de abrirlo, y el texto se contrastó en el HTML.
  - Traducir las intervenciones en lenguas cooficiales: sería un texto propio, no una cita.
  - Poner la fecha de actualización en el título o en la referencia de la fuente: se mezclaría con el título del documento y no sería un dato de la API.
  - Renovarla con cada lote: el importador no cambia lo que ya importó (D-26).
- **Consecuencias.**
  - Los cuatro grupos mayores tienen cuatro citas y los otros cinco, dos. La cobertura por grupo es pública.
  - Ninguna cita es posterior al 2 oct 2026: tras la disolución solo se reúne la Diputación Permanente, que la regla no cubre.
  - Mientras no se decida el partido, la búsqueda por partido no encuentra ninguna cita del piloto (D-20).
  - Las fuentes importadas antes de esta migración quedan sin fecha de actualización, y la web no la muestra. En `munin_t09` se rellenó con la del lote del 8 dic 2026; otra base con diputados importados antes de T12 necesita lo mismo. La API no lo comprueba al publicar: `munin_t09` es la única base con diputados importados antes de T12.
  - Para llevar las citas a otra base hay que crearlas en el panel una a una: no hay comando para un lote de citas («Pendiente»).

## D-29 · Catálogo de municipios desde la relación oficial del INE, con el código como identificador
*9 dic 2026 · MUN01*
- **Contexto.** MUN01, del [plan municipal](plan-cantabria-municipios.md), pide el catálogo de los municipios de Cantabria a partir del INE: código como texto, denominación, enlace estable, año de referencia y fuente, documentado con fecha, archivo de origen y método reproducible. La aceptación: 102 códigos únicos de la provincia 39, contrastados con el INE, una segunda importación sin duplicados y un dato mal formado rechazado. Sin cargos ni hechos políticos. MUN aún no está en el script del roadmap.
- **Decisión.**
  - **Fichero.** `diccionario26.xlsx`, la relación a 1 de enero de 2026: una hoja con todos los municipios y cabecera fija (CODAUTO, CPRO, CMUN, DC, NOMBRE). Se guarda sin alterar en `datos/ine/municipios/2026/`, con un `lote.json` que da la URL, la publicación, la última actualización, la consulta, el SHA-256 y el recuento esperado (102, de la página del INE de municipios por provincia). El formato y los pasos están en `docs/municipios.md`.
  - **Lectura.** El `.xlsx` es un zip con XML: se lee con `System.IO.Compression` y `System.Xml.Linq`, sin dependencias. Los códigos tienen que ser celdas de texto; uno guardado como número pierde los ceros y se rechaza.
  - **Comprobación.** Cada fila de la provincia se comprueba entera, también su dígito de control: la fórmula del INE da el DC de las 8.132 filas de la relación. Una sola fila mal formada, un recuento distinto del esperado o un fichero con otra huella paran el lote: un catálogo incompleto no se importa. `comprobar` lo hace sin abrir la base.
  - **Identidad.** El código INE de cinco cifras (`municipalities.IneCode`, único). Repetir un lote no duplica nada; una denominación o un año distintos salen como conflicto y no se cambian, como en el importador del Congreso (D-26, D-27).
  - **Enlace.** Sale de la denominación con el artículo delante, como se dice y se busca («Astillero, El» da `el-astillero`), y se fija en el alta. La denominación se guarda tal cual.
  - **Fuente.** Una por relación y día de consulta, compartida por los municipios, con la última actualización del fichero, que pide el aviso legal del INE.
  - **Pruebas.** Sin proyecto de pruebas (sería una dependencia nueva): la aceptación se comprobó con el comando contra una instancia MySQL desechable, con copias del lote alteradas a propósito.
- **Alternativas.**
  - El libro por provincias (`26codmun.xlsx`): una hoja por provincia, con el mismo contenido y una estructura menos fija.
  - Un CSV extraído a mano y guardado en el repositorio: se ve mejor en un diff, pero ya no es el fichero oficial y la extracción sería otro paso que comprobar.
  - Los datos con `HasData` en la migración: el catálogo cambia cada año y cada cambio sería una migración.
  - El enlace con la denominación tal cual (`astillero-el`): no es como se dice ni como se busca.
  - Importar las filas válidas y dejar fuera la mal formada: el catálogo quedaría incompleto sin que se viera.
- **Consecuencias.**
  - El catálogo no pasa por el registro de importaciones (`import_runs`), que es del Congreso: la evidencia es la salida del comando.
  - Una fusión o un cambio de nombre entre dos relaciones no tienen aún cómo aplicarse («Pendiente»).
  - La web no muestra el catálogo hasta MUN03, que citará la fuente como pide el INE.

## D-30 · Agrupación comarcal editorial contrastada entre dos fuentes y polígonos del IGN unidos por código INE
*9 dic 2026 · MUN02*
- **Contexto.** MUN02, del [plan municipal](plan-cantabria-municipios.md), pide versionar una agrupación comarcal editorial y vincular los polígonos municipales del CNIG, contrastar la agrupación con fuentes, dar a cada municipio una comarca o un estado de revisión explícito, validar la unión por código, las geometrías, la procedencia y la atribución, y no presentar la agrupación como división oficial. Pide verificar también la capa de municipios del Gobierno de Cantabria. Depende de MUN01 (D-29). MUN aún no está en el script del roadmap.
- **Decisión.**
  - **Ficheros, no base.** La agrupación y la cartografía son ficheros versionados en `datos/`, con un script de Node sin dependencias (`scripts/comarcas-cantabria.mjs`) que comprueba y prepara los derivados. Lee el catálogo del mismo fichero del INE de MUN01, comprobando su SHA-256, no de la base. MUN03 decidirá cómo llegan a la web.
  - **Cartografía.** El WFS INSPIRE de unidades administrativas del IGN y el CNIG, con licencia CC BY 4.0: una petición reproducible que devuelve solo Cantabria y da el código nacional, del que sale el código INE. Se guarda la respuesta sin alterar con su `lote.json`. La Comunidad de Campoo y Cabuérniga, sin código INE, se conserva como territorio sin municipio.
  - **Agrupación.** Las diez comarcas tradicionales del anexo de Wikipedia, en una revisión fija, contrastadas con las zonas turísticas del INE que publica el ICANE. Las listas se copian tal cual y el script asigna: un municipio solo tiene comarca si las dos fuentes coinciden según las equivalencias declaradas. Si no, queda `pendiente_revision` sin comarca, hasta una revisión con motivo, fecha y evidencia. Resultado: 81 contrastados y 21 pendientes.
  - **Versiones.** Un cambio de fuentes, equivalencias, revisiones o cartografía es una carpeta nueva (`v2`), y la anterior se conserva.
- **Alternativas.**
  - La capa del Gobierno de Cantabria: licencia no comercial (Decreto 87/2013), atribución contradictoria y código numérico.
  - La descarga del Centro de Descargas del CNIG: los mismos datos, pero detrás de un formulario y para toda España.
  - Tomar el anexo sin contraste: es una fuente secundaria que no cita su origen.
  - Tomar las zonas turísticas como comarcas: son zonas estadísticas de turismo y no tienen las dos comarcas costeras.
  - Asignar los casos dudosos por criterio propio: sería inventar la asignación.
  - Guardar la agrupación y los polígonos en MySQL ya: sería adelantar MUN03 sin saber qué necesita el mapa.
- **Consecuencias.**
  - Costa Occidental y Costa Oriental quedan vacías y 21 municipios sin comarca, entre ellos Cabezón de la Sal, uno de los pilotos («Pendiente»).
  - La web tendrá que mostrar la atribución del IGN y el aviso de que la agrupación es editorial.
  - El repositorio guarda 6,9 MB de la respuesta del IGN y 1,1 MB del derivado.
  - Las pruebas del script no están en la integración continua: se ejecutan con `node --test scripts/comarcas-cantabria.test.mjs`.

## D-31 · Instituciones con ámbito y fuente, y el Parlamento de Cantabria desde un lote revisable

- **Contexto.** CAN01 pide registrar el Parlamento de Cantabria y su XI legislatura con su ámbito y unas fechas documentadas, con el modelo que ya existe, y que una persona con cargos en el Congreso y en Cantabria se pueda separar por institución y periodo. `institutions` y `legislatures` no tenían ámbito ni fuente (D-18, «Pendiente»), y `GET /people` no tenía filtros.
- **Decisión.**
  - **Modelo.** Las mismas tablas para todas las cámaras: `institutions` gana el ámbito (`State` o `Regional`), el territorio de una autonómica, que la base exige, y la fuente con su referencia; `legislatures`, la fuente y la referencia de su nombre y sus fechas. La fuente queda opcional para no inventar la de las filas que ya había. La migración `AmbitoDeLasInstituciones` deja como estatales las que existían.
  - **Alta.** `registrar-institucion comprobar|aplicar carpeta` lee un `lote.json` con la institución, la legislatura y la fuente (`docs/instituciones.md`). Como `importar-municipios` (D-29), reconoce lo que ya está y nunca lo cambia: lo distinto sale como conflicto.
  - **Fuente de la XI.** La [página de la XI legislatura](https://parlamento-cantabria.es/actividad/legislaturas/xi-legislatura) del Parlamento, consultada el 9 dic 2026: da «Fecha inicio de la legislatura: 29 Mayo de 2023» y ninguna de fin. Se guarda esa fecha con su rótulo, sin interpretarla como la de la sesión constitutiva.
  - **Filtro.** `GET /people` acepta `institution` (el identificador) y `on` (un día). Un cargo cubre un día con la regla de las pertenencias (D-18). La ficha da en cada cargo el `institutionSlug`.
  - **Demo.** Un «Parlamento Autonómico Demo (ficticio)», autonómico, donde la Persona Demo fue diputada antes de su cargo en la Asamblea Demo. La demo no escribe en las instituciones reales.
- **Consecuencias.**
  - El Congreso sigue sin fuente en la institución y la legislatura: lo da de alta `importar-diputados` con las fechas del lote (D-26). Darle la suya queda en «Pendiente».
  - La web aún no usa el filtro: el apartado de Cantabria es de CAN03.
  - Los grupos siguen sin fuente ni periodo propios: son de CAN02.

## D-32 · Grupos con periodo y fuente, y el partido de su lista como vínculo con fuente

- **Contexto.** CAN02 pide registrar los partidos y grupos autonómicos con sus periodos y su fuente, vincular las organizaciones territoriales solo si están documentadas, y que un grupo regional y otro del Congreso vinculados al mismo partido no se fusionen. `parliamentary_groups` no tenía periodo ni fuente, y nada unía un grupo con un partido.
- **Decisión.**
  - **Fuente de los grupos.** Los escritos de constitución del [BOPCA nº 10, de 27 de junio de 2023](https://parlamento-cantabria.es/publicaciones/boletindelparlamento/bopca-no-1011) (11L/8420-0001 a 0004): los cuatro grupos de la XI, «con efectos de 22 de junio de 2023». Ninguno da fin.
  - **Periodo.** `parliamentary_groups` gana inicio, fin, fuente y referencia. Sin periodo propio, vale el de su legislatura. Una pertenencia a un grupo solo acredita fechas dentro del periodo del grupo.
  - **Grupo y partido.** Una tabla aparte, `parliamentary_group_parties`, con fuente obligatoria y referencia. Su significado es el de la fuente: el sumario del número dice «formado por 15 Diputados y Diputadas de la lista del Partido Popular». Es la lista de origen, no una afiliación (como `ElectoralList`, D-26), y no mezcla grupo y partido: cada grupo sigue siendo de su legislatura, y el grupo de una fecha se compara por nombre, institución y legislatura.
  - **Partidos.** `registrar-grupos` reconoce el partido por su `slug`, si el lote lo da, o por su nombre, y crea en borrador el que no está, con el nombre que da el boletín («Partido Vox») y sin fuente: publicarlo exige la del Registro de Partidos o el BOE (D-24), y quien lo publique puede corregir el nombre. Así lo decidió la persona responsable el 9 dic 2026. Para no duplicarlo, en un grupo que ya estaba no se añade ningún vínculo: sale como conflicto.
  - **Organizaciones territoriales.** No se vincula ninguna: las fuentes consultadas no nombran federaciones ni partidos territoriales.
  - **Demo.** Un grupo del Parlamento Autonómico Demo y el Grupo Demo Uno se vinculan al Partido Demo. Una cita de 2024 conserva el grupo autonómico y las de 2026, los de la Asamblea Demo.
- **Consecuencias.**
  - Los vínculos aún no salen en la API: el directorio de grupos es de CAN03.
  - Los grupos del Congreso siguen sin periodo, fuente ni partido.
  - El cuerpo del escrito del Grupo Popular dice «Grupo Parlamentario Socialista». Se toma el título, que coincide con el sumario y con los miembros, y la referencia lo anota.

## D-33 · El apartado regional: cámaras en `/autonomicos` y el filtro por fecha en Políticos

- **Contexto.** CAN03 pide la entrada regional y el directorio de diputados y grupos, reutilizando fichas y filtros, con navegación desde la portada, sin buscador nuevo ni otro frontend.
- **Decisión.**
  - **Rutas.** `/autonomicos` lista las cámaras de ámbito autonómico y `/autonomicos/{slug}` muestra una: la fuente de su nombre, sus diputados (las personas publicadas con un cargo en ella, solo con esos cargos) y sus legislaturas con sus grupos. No es una ruta por comunidad: sirve para cualquier cámara autonómica, también la de demostración. Una institución estatal da 404 ahí.
  - **API.** `GET /institutions` y `GET /institutions/{slug}`. El partido de la lista de un grupo solo sale si está publicado. Si está en borrador, la web dice «Pendiente de revisar», sin nombrarlo, también junto a los publicados si la lista tiene varios; si no consta ninguno, «Sin dato publicado» (D-24, D-32).
  - **Ficha estática.** La página de una cámara sigue el patrón de las fichas: un identificador que no existe da un 404 de verdad. Con el filtro por fecha en la misma página no era posible: leer la URL hace la página dinámica y la cabecera, con su `<Suspense>`, ya ha enviado el 200.
  - **Filtro.** El filtro por cámara y fecha va en el listado de Políticos (`?camara=…&fecha=…`), que ya era dinámico y usa el filtro de `GET /people` de CAN01. La cámara enlaza a él.
  - **Portada.** Un bloque «Apartados» con Políticos y Parlamentos autonómicos. La cabecera no cambia: un quinto enlace no cabe en una línea a 360 px.
- **Consecuencias.**
  - El Parlamento de Cantabria sale con sus grupos y sin diputados hasta CAN04, y sus grupos, sin partido hasta que se publiquen los partidos (D-32).
  - Los diputados se muestran sin el grupo de cada uno: las pertenencias de la XI llegan con CAN04 y CAN05.

## D-34 · Diputados del Parlamento de Cantabria desde una relación revisable del directorio

- **Contexto.** CAN04 pide importar los diputados de la XI desde el directorio oficial, con URL, identidad de origen y fecha de consulta. Si la fuente solo da HTML, pide una muestra revisable y reproducible con su método y su alcance, sin un rastreador general ni cargas periódicas. Además, repetir el lote no debe duplicar nada, y el directorio histórico no debe confundirse con los escaños activos.
- **Decisión.**
  - **Fuente.** La pestaña «Diputados» de la [página de la XI legislatura](https://parlamento-cantabria.es/actividad/legislaturas/xi-legislatura), en tres páginas (`?page=0` a `?page=2`, «Mostrando 1 - 15 de 43» … «31 - 43 de 43»), y la ficha de cada entrada, consultadas el 9 dic 2026. La web solo da HTML.
  - **Lote.** `datos/cantabria/parlamento/xi/diputados/` lleva un `lote.json` con la dirección, las páginas, las filas, la consulta y el día de las elecciones, y `diputados.tsv`, una fila por entrada, revisable a mano. El `LEEME.md` documenta el método. El importador exige todas las filas y alguna de cada página: un lote a medias no importa nada.
  - **Identidad.** El final del enlace de la ficha (`11l-iglesias-iglesias-mario`, `blanco-fomperosa-jose-luis`) es el identificador del cargo en la legislatura, como el `codParlamentario` en el Congreso (D-26). La ficha es la fuente del nombre y del cargo, con el título de su página.
  - **Fechas.** El cargo empieza en el alta en el «Pleno del Parlamento de Cantabria» de la pestaña «Cargos». Las fichas dan el 28 de mayo de 2023, día de las elecciones, y la legislatura, el 29 (D-31). Se guarda cada fecha como la da su fuente. La persona responsable lo decidió el 9 dic 2026, así que la XI sigue empezando el 29 de mayo, el que se registró. Esto resuelve ese «Pendiente».
  - **Entradas sin alta en el Pleno.** 9 entradas no tienen alta en el Pleno en su ficha: 8 que el [dossier de composición, p. 35](https://parlamento-cantabria.es/sites/default/files/5.%20Diputados%20y%20Mesas%20por%20Legislaturas_0.pdf#page=35) da como sustituidas, y Ana Obregón Abascal, cuya ficha da el alta sin nombre de órgano. Se importan sin inicio ni fin, con una referencia a lo que sí da la ficha (la credencial o el escrito de renuncia de «Expedientes») y la nota del dossier como contraste. Un cargo sin inicio no cubre ningún día (D-18): el filtro por fecha no las cuenta como diputadas en activo. Las bajas, sus fechas y las sustituciones son de CAN05.
  - **Sin grupo ni lista.** No se importan pertenencias a grupos. La ficha da una sola alta por fila en el grupo, que no siempre es la de entrada: Mario Iglesias figura en el Grupo Socialista desde el 1 abr 2025, como portavoz. Tampoco se importa la lista electoral.
  - **Importador.** `importar-diputados` lee los dos formatos y elige por el «institution» de `lote.json`. La institución y la legislatura de Cantabria tienen que estar ya registradas con su fuente: el importador no las crea. `import_runs.InstitutionSlug` guarda la institución de cada ejecución, y `comprobar` la recibe delante del número de legislatura. Sin institución, `comprobar` sigue siendo del Congreso.
- **Consecuencias.**
  - Las 43 entradas se importan en borrador. Repetir el lote da 43 coincidencias.
  - Las fichas no dan fecha de actualización: la fuente queda sin `LastUpdatedOn`.
  - El directorio escribe «Salmón Calva, Eva» y el dossier, «Eva Salmón Cava». Se sigue la ficha.
  - No se extrae una skill de importación: dos formatos aún no dicen qué es común.

## D-35 · Síntesis por evidencia (T14)

Cada síntesis utiliza un programa, una cita o un voto. Se deriva el titular de la evidencia y se comprueba de nuevo en cada lectura pública. La revisión de una cita invalida el enlace editorial hasta documentar otra síntesis. Los criterios de autoría y temas están en [fuentes y evidencias](fuentes-y-evidencias.md#posiciones-y-selección-de-temas).

## D-36 · Un equipo de proyecto para Claude Code y Codex
*13 dic 2026*

Se sustituye el catálogo anterior por [cinco responsabilidades y cuatro procedimientos](equipo.md) centrados en el propósito de Munin. Claude Code usa Markdown y Codex TOML. La sincronización genera el segundo a partir del primero y copia las entradas de skills desde `.agents/skills/`. La verificación de documentación detecta diferencias sin instalar dependencias. Se mantiene la decisión de no generalizar formatos de importación sin evidencia.

## D-37 · El círculo como entrada al archivo
*13 dic 2026*

La portada usa componentes React del frontend actual y comparte estado con una lista accesible. Para que las fuentes institucionales se puedan consultar incluso sin datos personales publicados, se seleccionan [referencias institucionales](fuentes-y-evidencias.md#referencias-del-círculo) en el servidor desde los lotes existentes. La raíz de Turbopack incluye el repositorio para resolver esos ficheros al compilar. El navegador solo recibe las entradas seleccionadas. La API sigue siendo el origen de fichas y votos personales. Las maquetas ficticias permanecen separadas. No se crea una nueva dependencia ni un canal de escritura.

## D-38 · Conceptos económicos: la naturaleza de la cifra decide a quién se refiere
*13 dic 2026 · T16*
- **Contexto.** T16 pide guardar retribuciones, dietas e indemnizaciones con importe, moneda, periodicidad, vigencia, fuente y alcance. Un baremo y un pago con el mismo importe deben seguir siendo datos distintos, y una cuantía que no consta no puede quedar en 0 ([datos económicos](fuentes-y-evidencias.md#datos-económicos)).
- **Decisión.**
  - **Una tabla.** `economic_concepts` guarda los tres tipos de cifra, separados por `Nature`: baremo, cifra declarada o pago documentado. El concepto conserva el nombre que le da la fuente.
  - **Alcance por naturaleza.** Un baremo corresponde a un cargo según la norma, así que lleva la institución y el cargo como lo nombra la norma, sin persona. Lo declarado y lo pagado son de una persona por su cargo, así que llevan la fila de `positions`, que ya da persona, legislatura e institución (T04). La base lo comprueba (`ck_economic_concepts_scope`): un importe no puede pasar de baremo a pago sin cambiar también a quién se refiere.
  - **Importe ausente.** `Amount` es `decimal(12,2)` nulo y sin valor por defecto. Con importe, la moneda (ISO 4217) y la unidad son obligatorias. Sin importe, no hay moneda, y la unidad se guarda si la fuente la da.
  - **Unidad.** Una lista cerrada: mensual, anual, diaria, por sesión, por kilómetro o puntual. Así no se suman ni se comparan importes de distinta unidad.
  - **Vigencia.** `StartsOn` y `EndsOn`, nulas si no constan, como en los cargos. En un baremo marcan cuándo rige; en lo declarado o pagado, el periodo al que se refiere.
  - **Sin publicación.** T16 no añade estado ni rutas. El borrador, la edición y la lectura pública son de T17. La demo carga un baremo y un pago de 1.000,00 EUR mensuales, una cifra declarada y una dieta sin cuantía publicada.
- **Consecuencias.**
  - Que un pago documentado corresponda a un baremo no se guarda ni se deduce: son filas independientes.
  - La base no comprueba que el periodo de lo pagado caiga dentro del cargo: MySQL no admite restricciones entre tablas. Lo comprobará quien edite (T17).
  - Un total pagado por una institución sin desglose por persona no cabe hoy en la tabla. Queda «Pendiente».

## D-39 · Publicar importes: versión, fuente real y una ficha de baremos por institución
*17 dic 2026 · T17*
- **Contexto.** T17 pide editar y publicar los conceptos de T16 sin perder periodo, alcance ni fuente, y mostrarlos con su naturaleza. Los baremos del Congreso y de la demo son de instituciones estatales, que no tenían ficha pública: solo existía la de las cámaras autonómicas.
- **Decisión.**
  - **Estado y versión.** `economic_concepts` gana `Status` (borrador, publicado o retirado) y `Version`, un entero que sube con cada cambio y es el control de concurrencia, como en las posiciones (T14). El formulario envía la versión que leyó; sin ella, 400, y distinta, 409.
  - **Historial.** Los cambios van a `revisions`, con una columna `EconomicConceptId`, y se escriben con `Revisions.Add` en el mismo guardado (D-25): alta, cambios en el borrador, publicación, corrección con motivo y retirada con motivo y sin vuelta atrás.
  - **Publicar exige una fuente real.** El panel no publica un concepto cuya fuente sea de demostración. La demo publica sus conceptos con `cargar-demo`, como los partidos y personas de D-24, y deja uno en borrador («… (demo, borrador)») que no puede salir.
  - **Lo publicado no cambia de naturaleza ni de alcance.** En un concepto publicado, la naturaleza, la institución y el cargo de la persona no se corrigen: se crea otro y se retira este. El periodo de lo declarado o pagado tiene que caer dentro del cargo; la API lo comprueba, porque la base no puede (D-38).
  - **Lectura pública.** `GET /economic-concepts` con `institution` (baremos) o `person` (lo declarado y lo pagado, si la persona está publicada). Solo lo publicado, sin sumar.
  - **Ficha de baremos.** `/instituciones/{slug}/retribuciones` muestra los baremos de cualquier institución, estatal o autonómica, como «lo que corresponde al cargo según la norma». La ficha de la persona muestra lo declarado y lo pagado por su cargo y enlaza a ella; la ficha autonómica también. No es una ficha general de la institución.
- **Consecuencias.**
  - Las instituciones estatales tienen una página pública solo para sus baremos. Una ficha general (diputados y legislaturas) del Congreso queda fuera de T17.
  - Un concepto de la demo corregido en el panel sigue publicado; uno en borrador no se puede publicar hasta que tenga una fuente real, que el panel no le deja poner sin crear otra fuente. La siguiente carga de la demo lo deja como estaba y borra su historial.
  - Bajar la migración `PublicacionDeConceptosEconomicos` borra el historial de los conceptos.

## D-40 · Muestra económica del piloto: baremos del Congreso y lo que no publica
*17 dic 2026 · T18*
- **Contexto.** T18 pide una muestra revisada de asignaciones, dietas o indemnizaciones del piloto, contrastada con su periodo, su unidad y el documento oficial, y que registre lo que no está publicado. No se pueden estimar pagos ni completar fichas con fuentes sin verificar.
- **Decisión.**
  - **Fuente.** La página [Régimen económico y ayudas de los miembros de la Cámara](https://www.congreso.es/es/cem/regecodip), «actualizada el 1 de diciembre de 2026», con las retribuciones del año 2026. Ante la discrepancia con la página de consultas frecuentes, que no tiene fecha, prevalece esa página, porque está fechada y la propia FAQ remite a ella.
  - **Solo baremos.** El Congreso no publica cifras declaradas ni pagos por persona, así que la muestra no tiene ninguno. Las fichas de los perfiles siguen sin importes y enlazan a la ficha de baremos del Congreso.
  - **Regla.** Se cargan los conceptos de cualquier diputado y los complementos de Portavoz y Portavoz adjunto, que son los cargos de los 13 perfiles (D-28). Hay una fila por concepto y cargo, con el nombre que usa la página. Cuando el importe cambia según el lugar de elección, el cargo lo distingue. La unidad y la vigencia se toman de la página, y una vigencia que no consta queda vacía. Un concepto sin cifra se registra sin importe.
  - **Fuera.** La tarjeta de taxi es un tope anual, no un importe que corresponda al cargo. La subvención a los grupos va al grupo y no a la persona, y sigue pendiente cómo registrar un importe sin desglose por persona. También quedan fuera los complementos de cargos que no tiene ningún perfil.
  - **Carga.** El lote y su comprobación están en `datos/congreso/xv/retribuciones-piloto/`. Los conceptos entran por el panel como borradores, uno por fila, igual que las citas de T12, y una persona los publica después de comprobarlos en la página.
- **Alternativas.**
  - Incluir la tarjeta de taxi como baremo anual: en la ficha parecería una cantidad cobrada cada año.
  - Dar a la indemnización el año 2026 de las retribuciones: la página no lo dice, porque esa fecha solo acompaña al apartado de retribuciones.
  - Cargar la tabla completa de complementos: no sirve a ningún perfil del piloto y alarga la revisión. Se puede añadir después con la misma regla.
- **Consecuencias.**
  - La ficha de retribuciones del Congreso muestra importes mensuales, diarios y por kilómetro, y un concepto sin cuantía, cada uno con su unidad y sin sumarlos.
  - La copia del HTML no se conserva, porque congreso.es rechaza la descarga desde la terminal con un 403. La comprobación depende de volver a abrir la página, que puede cambiar.
  - Cuando el Congreso publique las retribuciones de 2027, se crearán conceptos nuevos con su vigencia. Los de 2026 no se corrigen, porque siguen siendo lo que regía ese año.

## D-41 · Declaraciones de bienes: un documento por fecha y partidas sin identificadores
*17 dic 2026 · T19*
- **Contexto.** T19 pide modelar el documento patrimonial versionado por persona y fecha, con categoría y alcance de lo declarado, sin añadir números que no consten. El esquema público no puede necesitar direcciones ni identificadores personales. El precedente es D-38: importe opcional, nunca 0 por defecto, y naturaleza separada del alcance.
- **Decisión.**
  - **Dos tablas.** `asset_declarations` guarda cada documento: persona, fecha, motivo (inicio, modificación o cese, si consta), fuente obligatoria y referencia. Cada documento es una fila y no sustituye al anterior. Una persona tiene uno por fecha (índice único). `asset_declaration_items` guarda sus partidas, en el orden del documento.
  - **Categoría y alcance por separado.** La categoría es el apartado del formulario: inmuebles, depósitos, valores (también acciones, fondos y seguros), vehículos, deudas u otros. El alcance es el derecho (pleno dominio, nuda propiedad, usufructo u otro) y el porcentaje de titularidad, mayor que 0 y hasta 100. Los dos son opcionales porque no siempre constan. Las listas son cerradas y la base las comprueba.
  - **Valor informado o no consta.** `ValueStatus` es obligatorio y no tiene valor por defecto. Con `NotStated` no hay valor ni moneda. Con `Reported` hay valor, no negativo, con su moneda ISO 4217. Así un 0 solo entra si alguien dice que la fuente lo informa, y una fila sin estado no se guarda. Distinguirlo con una columna, y no solo con el nulo, deja la intención escrita y la base la exige.
  - **Sin identificadores.** No hay columnas de dirección, situación, referencia catastral, matrícula, marca o modelo, número de cuenta, entidad ni identificador personal, ni un campo descriptivo libre donde escribirlos. La referencia solo localiza la línea en el documento. Si la revisión interna necesita alguno de esos datos, queda fuera de este esquema.
  - **Estado y versión.** El documento tiene borrador, publicado o retirado y una versión entera, como los conceptos económicos (D-39). Las partidas no tienen estado propio: se publican y se retiran con su documento.
  - **Sin rutas.** T19 no abre rutas públicas ni del panel, ni guarda historial de cambios. La demo carga dos declaraciones publicadas de la Persona Demo con fuentes `example.org` distintas: la de 2025 con valores informados y la de 2026 con sus partidas como «no consta».
- **Alternativas.**
  - Un valor nulo sin estado: no distingue un olvido de una ausencia en la fuente. Una carga podría escribir 0 sin que la base lo notara.
  - Una sola tabla con una fila por partida y la fecha repetida: obliga a copiar la fuente y el motivo en cada línea, y retirar un documento exigiría tocar todas.
  - Texto libre para describir el bien: es lo que suele llevar la dirección o la matrícula.
- **Consecuencias.**
  - La base no comprueba que la fecha de la declaración caiga en un cargo de la persona: MySQL no admite restricciones entre tablas. Lo comprobará quien cargue (T20).
  - Bajar la migración `DeclaracionesDeBienes` borra las dos tablas y sus filas.
  - Los apartados del formulario oficial del Congreso se contrastan en T20 con los documentos reales. Si alguno no cabe en las categorías, se añade con una migración nueva.

## D-42 · Primeras declaraciones de bienes oficiales: lote revisado, publicación en el panel y ficha mínima
*17 dic 2026 · T20*
- **Contexto.** T20 pide cargar a mano de 3 a 5 declaraciones oficiales del piloto, siempre como borrador, con lo pertinente y sin identificadores, y mostrar en la ficha la fecha, el alcance y la fuente. Antes había que comprobar si el Congreso permite reutilizarlas. D-41 dejó pendiente cómo se cargan, qué lectura pública tienen y qué pasa con las rentas.
- **Decisión.**
  - **Reutilización.** El aviso legal del Congreso permite reutilizar sin alterar ni desnaturalizar, citando la fuente y la fecha. Se enlaza al PDF oficial y no se copia (`docs/fuentes-y-evidencias.md`).
  - **Carga con un lote.** `cargar-bienes comprobar|aplicar carpeta` lee `lote.json`, crea en borrador las declaraciones que faltan y nunca cambia las que ya están: una diferencia es un conflicto y no se guarda nada. Encuentra a la persona por su código del Congreso en la legislatura y exige que el nombre coincida. Es la vía de D-28 para las citas llevada a un comando: el lote se revisa en Git antes de cargarlo.
  - **Publicar y retirar en el panel.** `/panel/bienes` lista las declaraciones y, en cada una, muestra lo que se verá en la web, «Publicar» y «Retirar» con motivo. Las partidas no se editan en el panel: un error se corrige retirando la declaración y cargando el lote corregido. Para el historial, `revisions` tiene la columna `AssetDeclarationId` (migración `HistorialDeBienes`). Publicar exige una fuente que no sea de demostración, como en D-39.
  - **Lectura pública.** `GET /asset-declarations?person=slug` da las publicadas de una persona publicada, con sus partidas. La ficha de la persona las muestra en «Bienes declarados»: fecha, motivo, fuente, y por partida la categoría, el alcance y el valor o «Sin dato publicado», sin sumas.
  - **Criterios de transcripción**, sin migración:
    - En una deuda se guarda solo el saldo pendiente, que es lo que se debe en la fecha. El importe concedido no se recoge.
    - Las rentas y la cuota del IRPF no se cargan.
    - «Otra causa» se guarda sin motivo; la web dice «otra causa o sin indicar en el documento».
    - Los bienes gananciales o una «propiedad por compraventa» sin más se guardan como «otro derecho».
    - Inmuebles y vehículos no tienen valor en el formulario: «no consta».
    - Un apartado vacío no se registra.
- **Alternativas.**
  - Crear y editar las partidas en el panel: un formulario por partida para cuatro documentos, sin la revisión que da un lote en Git.
  - Guardar también el importe concedido como otra partida: se leería como una segunda deuda.
  - Una migración para las rentas o para «otra causa»: amplía T20 más allá de lo que pide.
- **Consecuencias.**
  - La ficha no distingue «no declara nada» de «no se ha cargado». Lo avisa su entradilla, que también dice que un documento puede remitir a uno anterior (lo hace la declaración de Ester Muñoz de la Iglesia).
  - Bajar `HistorialDeBienes` borra el historial de las declaraciones antes de quitar la columna.
  - El enlace de una página del panel a la ficha de la persona va sin precarga: la precarga generaba la ficha antes de publicar y podía guardarla en caché después de invalidarla, y la ficha seguía sin la declaración unos minutos.

## D-43 · Solicitudes de rectificación: vía pública sin sesión, contacto privado que se borra al resolver y aceptación enlazada al historial
*17 dic 2026 · T21*
- **Contexto.** T21 pide una vía visible para pedir la rectificación de un dato publicado y una gestión privada con el rastro de recepción, resolución y cambio aplicado. Es la primera escritura sin sesión desde D-23, y la primera que guarda datos de alguien de fuera del equipo.
- **Decisión.**
  - **Qué admite una solicitud.** Las citas, las posiciones, los conceptos económicos (importes), las declaraciones de bienes y las fichas de persona y de partido. Son los datos que el panel sabe corregir o retirar. Las fichas de institución, de cámara y de votación no llevan el enlace: hoy llegan por lotes y el panel no las corrige, así que una aceptación no podría pasar por el flujo existente. Sus importes sí lo llevan.
  - **Ruta pública de escritura.** `POST /rectifications` se abre con `AllowAnonymousWrite`, como entrar (D-23), y es la única escritura sin sesión además de esa. Se protege sin dependencias nuevas:
    - un cuerpo de hasta 8 KB (413);
    - 20 envíos por dirección de origen cada hora, con el limitador de ASP.NET Core (429 con `Retry-After`);
    - un campo trampa, `website`, oculto en el formulario: si llega relleno, la API responde 202 y no guarda nada.
    Solo admite un dato que se vea en la web y responde 404 igual si no existe o está en borrador.
  - **Qué vuelve.** Nada de lo enviado. La respuesta es `{"status":"received"}`. La web avisa con un código en la URL, nunca con el motivo ni el contacto. Ninguna ruta pública devuelve el texto, la evidencia ni el contacto, y el registro de la API solo anota el número de la solicitud y el dato.
  - **Retención y privacidad del contacto.** El contacto es opcional y se guarda en una columna aparte (`Contact`) que solo devuelve la página de la solicitud en el panel. Se borra en el mismo guardado que acepta o rechaza la solicitud, y `ck_rectification_requests_resolution` impide en la base una solicitud resuelta con contacto. El motivo y la URL de la evidencia se conservan, porque explican la resolución, pero siguen siendo privados.
  - **Estados.** La solicitud está recibida o en revisión mientras sigue abierta, y queda aceptada o rechazada al resolverse. Cada paso deja una entrada en `rectification_events`, con la cuenta (ninguna en la recepción) y la nota. Una solicitud resuelta no cambia. Aceptar o rechazar exige una nota editorial. `Version` controla la concurrencia: con otra versión, la API responde 409.
  - **Aceptar pasa por el flujo de siempre.** Aceptar no cambia el dato. Antes se corrige o se retira desde su página del panel, con su motivo, su historial y la invalidación de la caché de la web. Al aceptar, se elige ese cambio de `revisions` (o de `policy_revisions`, en una posición): tiene que ser del mismo dato, una corrección o una retirada, posterior a la recepción, y no responder ya a otra solicitud (índice único). El historial del dato lo muestra enlazado («Responde a la solicitud de rectificación n.º 7»).
  - **Demo.** Una solicitud sobre un dato de demostración se admite y lo avisa. `cargar-demo` la borra con su rastro, igual que borra el historial de esos registros.
- **Alternativas.**
  - Pasar el número de la solicitud a cada ruta de corrección y retirada para que acepte en el mismo guardado. Exige cambiar seis rutas y seis formularios y mezcla dos decisiones editoriales.
  - Un CRM o avisos por correo: quedan fuera de T21.
  - Un captcha de terceros: sería una dependencia nueva y enviaría datos fuera.
  - Borrar el contacto pasado un plazo con una tarea programada: añade un proceso y deja el contacto más tiempo del necesario.
- **Consecuencias.**
  - Detrás de la web, todas las peticiones llegan a la API desde la misma dirección: el límite de 20 por hora es, en la práctica, para toda la web. Basta para la beta, pero una ráfaga de envíos lo agota para todos.
  - Una persona que envía y quiere saber cómo acabó no tiene seguimiento público. El equipo solo puede escribirle mientras la solicitud está abierta.
  - Bajar `SolicitudesDeRectificacion` borra las solicitudes y su rastro.
  - Desde T21, los enlaces del panel a una ficha pública van sin precarga también en citas, personas y partidos. Con precarga, la ficha de una cita retirada seguía mostrándola, el mismo fallo que D-42 corrigió en bienes.

## Pendiente
- Si el límite de envíos de `POST /rectifications` se aplica por la dirección real de quien envía, con una cabecera de confianza entre la web y la API, en lugar de por la de la web (D-43). Antes de abrir la beta (T23).
- Si una persona que pide una rectificación puede consultar cómo se resolvió sin dar un contacto, por ejemplo con un número de solicitud (D-43).
- Si las fichas de institución, cámara y votación admiten solicitudes de rectificación, y cómo se aceptan sin un flujo de corrección en el panel (D-43).
- Si una declaración de bienes guarda también las rentas y la cuota del IRPF, que trae la página 1 del formulario del Congreso, y con qué naturaleza (D-41, D-42). T20 no las carga.
- Si se registra el importe concedido de un préstamo junto al saldo pendiente, y cómo, para que no se lea como otra deuda (D-42).
- Cómo se registra que una declaración dice «no tiene» en un apartado, o que remite a una declaración anterior (D-42). Hoy la ficha solo lo avisa en su entradilla.
- Qué se hace con las declaraciones enlazadas cuando el Congreso las quite de su web tras unas elecciones generales: buscar la versión del BOCG o marcar el enlace como roto (D-42).
- Una revisión de protección de datos de las declaraciones de bienes antes de publicar más que las cuatro del piloto (D-42).
- Cómo se registra un total económico de una institución sin desglose por persona (D-38): hoy un pago exige el cargo de una persona. T18 no registra ninguno; la subvención a los grupos del Congreso queda fuera de su muestra (D-40). Antes de registrarla.
- Si un concepto económico admite importes negativos, como un reintegro (D-38). Hoy `ck_economic_concepts_amount` los rechaza.
- Cómo se resuelven los 21 municipios pendientes de la agrupación comarcal y si Costa Occidental y Costa Oriental se mantienen sin municipios (D-30): una revisión en `reviews` con fuente que lo justifique, o un aviso en la web. Antes de publicar el mapa (MUN03).
- Si las pruebas del script de comarcas entran en la integración continua (D-30). Con MUN03.
- Cómo se aplica una relación del INE de otro año: un cambio de denominación, una fusión o un municipio nuevo, sin perder el enlace ni lo que dependa del municipio (D-29). Hoy sale como conflicto o como municipio que no está en el lote. Antes de importar la relación a 1 de enero de 2027.
- Si cada pertenencia necesita su propia fecha de comprobación, en lugar de la de consulta de su fuente, que es compartida (D-18). Las importadas tienen una fuente por persona (D-26). Queda para cuando el panel edite pertenencias.
- Cómo se resuelve un conflicto de cargo o de grupo entre dos lotes (una baja, un cambio de grupo), y cómo se registran esos cambios de periodo, que cambian el grupo de citas ya publicadas (D-18). El importador no sobrescribe y el panel no edita cargos ni pertenencias (D-27). Antes de aplicar un segundo lote de la XV.
- Dar fuente a la institución y la legislatura del Congreso, y a los grupos, que D-18 esperaba de T10. Desde CAN01 las columnas existen y el Parlamento de Cantabria la tiene (D-31); las del Congreso siguen vacías, porque su origen solo consta en `lote.json` y en D-26, y la URL del fichero de legislaturas cambia cada día. Para el inicio de la XV, una fuente estable sería el Diario de Sesiones de la sesión constitutiva. Los grupos de Cantabria la tienen desde CAN02 (D-32); los del Congreso, no.
- Publicar los partidos que `registrar-grupos` dejó en borrador (Partido Popular, Partido Socialista Obrero Español, Partido Regionalista de Cantabria y «Partido Vox»), con la fuente de su nombre en el Registro de Partidos o el BOE, que puede escribirlo de otra forma (D-32). Antes de que la web muestre el partido de un grupo (CAN03).
- Cómo se cierra una legislatura o se renueva la consulta de su fuente: `registrar-institucion` no cambia lo que ya está (D-31). Al terminar la XI del Parlamento de Cantabria.
- Cómo se registra que una persona no tiene grupo (no adscrita) o no tiene partido, con su fuente. Hoy una pertenencia es siempre a un partido o a un grupo, así que esas citas salen «Sin dato publicado». En la XV del Congreso todas las filas traen grupo (D-26). En la XI de Cantabria, Cristóbal Palacio Ruiz figura como «Diputado no adscrito» desde el 8 nov 2024, y CAN04 no importa grupos (D-34). Antes de importar las pertenencias de la XI (CAN05).
- Si el directorio se ordena por apellido, lo que exigiría separarlo del nombre en el modelo (D-19). Con los 13 perfiles del piloto sigue el orden por nombre (D-28); los ficheros del Congreso dan el nombre como «Apellidos, Nombre». Antes de publicar más perfiles que los del piloto.
- Si se admiten medios como fuente secundaria (`docs/fuentes-y-evidencias.md`). El piloto solo cita el Diario de Sesiones (D-28). Antes de admitir una cita que no salga de una fuente oficial.
- Si se extrae una skill importar-fuente-oficial, con la trazabilidad del origen y la validación del lote. Ni T10 ni CAN04 la extraen (D-26, D-34). Con una tercera fuente de cargos.
- Dónde se despliega la preproducción y la beta (T23).
- Si se añaden tests automáticos de la API antes de T22, y con qué base de pruebas.
- Si un lote de citas, como el del piloto, se carga con un comando, como los diputados, en lugar de crear cada borrador en el panel (D-28). Antes de llevar las citas del piloto a otra base.
- Cómo se buscan las siglas de dos letras (D-20): bajar `innodb_ft_min_token_size` a 2 y reconstruir el índice, o buscar los términos cortos de otra forma. Ninguna de las 26 citas del piloto las lleva (D-28). Antes de T22, que prueba los recorridos de la beta.
- Quién declara una comprobación o ejecuta una importación, y si renovar la comprobación de una persona publicada exige un motivo, como una corrección (D-27). Hoy el registro de importaciones no guarda la cuenta. Con los roles del panel.
- Roles en el panel (quién prepara, quién revisa y quién publica) y si cada ruta de escritura exige uno (D-23). T09 se cerró sin roles: cualquier cuenta publica, corrige y retira, y el historial registra cuál (D-25). Antes de dar cuentas del panel a más personas.
- Cómo se desactiva una cuenta sin tocar la base, y si se limpian las sesiones caducadas y cerradas (D-23).
- Cómo se sirve el panel en producción: HTTPS obligatorio para la cookie, la API en modo `Production` (en `Development` responde a un JSON roto con la traza del error) y si la API queda accesible solo desde la web (D-23). En T23.
- Retirar o borrar un partido o una persona, y qué pasa con sus pertenencias y sus citas (D-24). T09 solo retira citas (D-25).
- Si los registros de demostración se bloquean en el panel o se les exige conservar «(ficticio)» en el nombre (D-24). Con los roles del panel.
- Cómo se registra un cambio de denominación de un partido, o de nombre de una persona, para que las citas y pertenencias anteriores conserven el nombre de entonces (D-24). Hoy el panel solo corrige, y el importador no cambia lo que ya importó: un cambio de nombre entre dos lotes sale como conflicto (D-27). Cuando el panel edite cargos y pertenencias.
- Pruebas de accesibilidad en la CI con MySQL, la API y `cargar-demo` (D-21), para cubrir las fichas con citas, el formulario, los resultados y el error de fechas de la búsqueda, y las páginas del panel con sesión. Antes de T22.

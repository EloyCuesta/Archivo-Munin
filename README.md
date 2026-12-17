# Archivo Munin

**¿De dónde viene el dinero de cada partido? ¿Qué organizaciones pagan directamente a representantes públicos? ¿Qué otros vínculos constan en documentos públicos?** Munin quiere que cualquier persona pueda comprobarlo, empezando en Cantabria y ampliando la cobertura a toda España.

El objetivo es poder elegir una persona, partido, empresa, organización o institución y acotar el territorio, el periodo y el tipo de dato. La ficha debe permitir distinguir un ingreso del partido, un pago personal y una reunión, abrir la fuente y saber qué información falta. Así se pueden estudiar las relaciones de poder sin atribuir favores ni irregularidades por cercanía. Solo interesa la actividad pública documentada.

**[Arrancar la aplicación](#arranque-en-local)** · [Abrir el círculo local](http://localhost:3000/) · [Trabajar con los cinco agentes](docs/equipo.md)

La portada en React permite explorar las referencias institucionales y los datos publicados por la API. Empieza por **Parlamento → XI legislatura** para ver la fecha, la fuente y sus límites. El ojo del cuervo abre la lista. Busca por nombre o título y filtra por ámbito, tipo de dato y año. **Dinero y vínculos** explica qué falta por documentar.

Los casos de financiación y reuniones de [la maqueta circular](docs/circulo.html) y [la primera propuesta](docs/prototipo.html) son ficticios. Se abren sin servicios, separados de la aplicación. [Cómo evaluar el diseño](docs/diseno.md#el-círculo-de-munin).

## Qué se puede consultar hoy

| Ámbito | Qué existe en el proyecto | Qué queda por cubrir |
| --- | --- | --- |
| Municipal | Catálogo del INE de [102 municipios de Cantabria](docs/municipios.md) y trabajo de cartografía | Directorio público y [actividad de los ayuntamientos](docs/plan-cantabria-municipios.md) |
| Autonómico | [Parlamento de Cantabria](web/app/autonomicos/page.tsx), XI legislatura, grupos y fichas publicadas | El Gobierno de Cantabria tiene competencias y fuentes propias. El piloto parlamentario no lo cubre. |
| Nacional | Muestras del Congreso, fichas, [declaraciones](web/app/buscar/page.tsx), votos y comparación de programas | Gobierno de España y ampliación de las muestras |

La cobertura efectiva depende de los registros cargados, revisados y publicados. Los filtros actuales de personas son cámara y fecha. «Buscar citas» consulta declaraciones. El círculo excluye la demo y utiliza solo los resultados más recientes de esa búsqueda. Una búsqueda vacía no demuestra que algo no ocurriera.

## Qué construir primero

1. **Seguir el dinero en Cantabria.** Probar de principio a fin un ingreso documentado de un partido, un pago a un representante y un agregado sin desglose. Mostrar el origen solo cuando se pueda acreditar y publicar.
2. **Entender los vínculos.** Registrar cargos y reuniones de interés público entre representantes, organizaciones, empresas y otras personas. Cada relación ha de poder explicarse por sí sola, sin suponer un pago.
3. **Seguir la actividad pública.** Conectar objetivos, compromisos, propuestas, declaraciones, quién votó qué y qué se ejecutó. Ampliar a retribuciones, bienes y otros datos institucionales conforme haya fuentes. Cada paso necesita [evidencia propia](docs/fuentes-y-evidencias.md#financiación-y-relaciones-de-interés-público).

Esta prioridad de producto orienta el siguiente encargo. Los [planes vigentes](#roadmap) mantienen sus dependencias. El trabajo sobre retribuciones de cargos cubre una parte distinta de la financiación política.

## Mapa del proyecto

| Carpeta | Qué contiene |
| --- | --- |
| `web/` | Next.js 16 (App Router), React 19 y TypeScript. La [portada](web/app/page.tsx) monta el [círculo](web/app/_circle/) |
| `api/` | La API, con ASP.NET Core 10 y Entity Framework Core sobre MySQL (proveedor `MySql.EntityFrameworkCore`) |
| `scripts/crear-base-local.sql` | La base y el usuario de desarrollo en un MySQL local, para ejecutarlo en MySQL Workbench |
| `scripts/roadmap.mjs` | Consulta y actualiza el estado de las tareas que muestran `/roadmap` y `/roadmap/cantabria` (consulta [Roadmap](#roadmap)) |
| `datos/` | Datos oficiales con su origen: la muestra del importador, `datos/congreso/xv/muestra` (consulta [docs/importacion.md](docs/importacion.md)), las citas del piloto, `datos/congreso/xv/citas-piloto` (consulta su [LEEME](datos/congreso/xv/citas-piloto/LEEME.md)), los baremos económicos del piloto, `datos/congreso/xv/retribuciones-piloto` (consulta su [LEEME](datos/congreso/xv/retribuciones-piloto/LEEME.md)), cuatro declaraciones de bienes del piloto, `datos/congreso/xv/bienes-piloto` (consulta su [LEEME](datos/congreso/xv/bienes-piloto/LEEME.md)), la relación de municipios del INE, `datos/ine/municipios/2026`, y su agrupación comarcal editorial con los polígonos del IGN, `datos/cantabria/comarcas/v1` (consulta [docs/municipios.md](docs/municipios.md)), y el lote del Parlamento de Cantabria y su XI legislatura, `datos/cantabria/parlamento/xi`, con sus grupos en `datos/cantabria/parlamento/xi/grupos` (consulta [docs/instituciones.md](docs/instituciones.md)) y sus diputados en `datos/cantabria/parlamento/xi/diputados` (consulta su [LEEME](datos/cantabria/parlamento/xi/diputados/LEEME.md)) |
| `scripts/muestra-diputados.mjs` | Rehace esa muestra a partir del lote completo |
| `scripts/comarcas-cantabria.mjs` | Comprueba y prepara la agrupación comarcal y su cartografía |
| `docker-compose.yml` | Un MySQL 8.4 en Docker, como alternativa al MySQL local |
| `AGENTS.md` y `docs/` | Cómo se trabaja en el proyecto (consulta [Documentación](#documentación)) |

## Requisitos

- Node.js 20.9 o posterior (probado con 24).
- SDK de .NET 10.
- MySQL 8 instalado en el equipo, con MySQL Workbench, o Docker Desktop (consulta [Con Docker](#con-docker)).

## Arranque en local

Ejecuta los comandos desde la raíz del repositorio y cada servicio en su propia terminal.

1. Crea tu configuración local y escribe en `MYSQL_PASSWORD` una clave nueva, solo para este proyecto:

   ```bash
   cp .env.example .env
   ```

2. Crea la base y el usuario. Abre [scripts/crear-base-local.sql](scripts/crear-base-local.sql) en MySQL Workbench conectado como `root`. Pon en las dos líneas de la clave la misma que escribiste en `MYSQL_PASSWORD` y ejecuta el script entero (con el rayo). Puedes repetirlo: no borra nada.

3. Crea las tablas y carga los datos de demostración (consulta [Base de datos](#base-de-datos)):

   ```bash
   dotnet run --project api/ArchivoMunin.Api -- cargar-demo
   ```

4. Arranca la API en `http://localhost:5080`. Lee el `.env` de la raíz:

   ```bash
   dotnet run --project api/ArchivoMunin.Api
   ```

5. Arranca la web en `http://localhost:3000`:

   ```bash
   cd web
   npm ci
   npm run dev
   ```

   En la misma copia de trabajo, reutiliza las dependencias instaladas mientras el manifiesto y el lockfile sigan iguales.

## Comprobar que funciona

```bash
curl http://localhost:5080/health
```

En Windows PowerShell 5.1, escribe `curl.exe` en lugar de `curl`.

| Respuesta | Significado |
| --- | --- |
| `200 {"status":"ok","database":"ok"}` | La API responde y se conecta a MySQL. |
| `503 {"status":"degraded","database":"unreachable"}` | La API responde, pero no llega a la base de datos. Revisa que MySQL esté en marcha, que hayas ejecutado el script del paso 2 y que la clave coincida con la del `.env`. |

La portada de la web (`http://localhost:3000`) consulta ese mismo endpoint en cada visita y muestra el estado de la API y de MySQL en «Estado del servicio».

Con la demo cargada (`cargar-demo`), el directorio está en `http://localhost:3000/politicos` y `http://localhost:3000/partidos`, enlazado desde la cabecera. Solo muestra las personas y los partidos publicados. Cada listado lleva a su ficha, que dice bajo el título de qué fuente salen el nombre y las siglas. La de un partido, como `http://localhost:3000/partidos/partido-demo`, muestra las personas cuya pertenencia consta, con su periodo y su fuente.

La ficha de ejemplo de una persona está en `http://localhost:3000/politicos/persona-demo`. Muestra sus dos cargos y sus grupos y partidos, cada uno con su periodo y su fuente. Después vienen las dos citas publicadas con su fecha, su fuente y su referencia. Junto a cada una aparecen el grupo parlamentario y el partido que tenía la persona ese día, con la fuente que lo acredita, y sus temas. La primera cita es anterior a su cambio de grupo y conserva el grupo de entonces. El borrador no aparece. Un identificador que no existe, como `http://localhost:3000/politicos/no-existe`, devuelve la página 404. Desde la portada, «Parlamentos autonómicos» (`http://localhost:3000/autonomicos`) lleva a cada cámara autonómica, con sus diputados y sus grupos: la de demostración, con la persona de ejemplo, y el Parlamento de Cantabria, con los diputados de la XI que se hayan importado, comprobado y publicado (CAN04). El listado de políticos filtra por cámara y por fecha. En la ficha de la persona, «Retribuciones y pagos» muestra lo declarado y lo pagado por su cargo y enlaza a `http://localhost:3000/instituciones/asamblea-demo/retribuciones`, los baremos de su institución: lo que corresponde al cargo según la norma, no lo cobrado. La dieta sin cuantía dice «Sin dato publicado», y el baremo en borrador no aparece. El contrato de la API está en [docs/api.md](docs/api.md).

La búsqueda está en `http://localhost:3000/buscar`, también enlazada desde la cabecera. Filtra las declaraciones publicadas por texto, persona, partido, tema y fechas, y los filtros se combinan. El partido es el que tenía la persona el día de la cita. La dirección guarda la búsqueda, así que se puede compartir: por ejemplo, `http://localhost:3000/buscar?tema=vivienda&partido=partido-demo` da solo la cita de la Persona Demo con el tema Vivienda. Y `http://localhost:3000/buscar?persona=otra-persona-demo&partido=partido-demo` da solo la cita de la Otra Persona Demo posterior a su cambio de partido: la anterior era de otro partido. Si nada coincide, la página lo dice y ofrece quitar los filtros. Funciona también sin JavaScript.

En [/votaciones](web/app/votaciones/page.tsx) se consulta una muestra nominal de la XV. La [carga de actas](docs/importacion.md#votaciones-nominales-del-congreso) se hace después de importar diputados.

En [/temas](web/app/temas/page.tsx) se distinguen los programas de las evidencias personales. El [panel de posiciones](web/app/panel/posiciones/page.tsx) permite revisar la [muestra de vivienda](docs/fuentes-y-evidencias.md#muestra-de-vivienda).

### Comparar partidos

Abre [/comparador](web/app/comparador/page.tsx) desde la portada o desde un tema. Elige dos partidos, tema y periodo electoral. La URL conserva los cuatro filtros. La web cruza las síntesis de programas publicadas por la API para la misma convocatoria y excluye las atribuciones personales. Si falta información, se mantiene el partido elegido con «Sin posición documentada». Consulta la [preparación de la muestra](docs/verificacion.md#comprobación-del-comparador).

### Pedir una rectificación

Cada cita, posición, importe y declaración de bienes, y cada ficha de persona o de partido, lleva el enlace «Solicitar rectificación». Abre un formulario que identifica el dato y pide qué está mal, una URL de evidencia (opcional) y un contacto (opcional). Nada de lo que se escribe se publica: el contacto solo lo ve el equipo en el panel y se borra al resolver la solicitud. El equipo la revisa en «Solicitudes de rectificación» y, si la acepta, corrige o retira el dato desde su página, como cualquier otra corrección, y la solicitud queda enlazada al historial (D-43 en [decisiones](docs/decisiones.md)).

### El panel

El panel es la parte privada de la web, donde se preparan, revisan, publican, corrigen y retiran los datos: partidos, personas y citas. No se enlaza desde la web pública.

1. Crea una cuenta. El comando pide la contraseña dos veces, sin mostrarla, y guarda solo su hash:

   ```bash
   dotnet run --project api/ArchivoMunin.Api -- crear-cuenta tu-nombre
   ```

   Pide al menos 12 caracteres. Si la cuenta ya existe, cambia su contraseña, la desbloquea y cierra sus sesiones abiertas. La contraseña no va en el `.env` ni en ningún archivo.
2. Entra en `http://localhost:3000/panel`. Sin sesión, la web te lleva a «Entrar». La sesión dura 8 horas; «Cerrar sesión» la anula antes.
3. En «Partidos» o «Personas», crea uno nuevo: se guarda como borrador, que no se ve en la web. En su página, añade la fuente de su nombre (y de las siglas, en un partido) y pulsa «Guardar y publicar». Aparece en el directorio en la siguiente visita.
4. En «Citas», crea una nueva: elige quién la dijo (las personas de la demo no salen) y escribe el texto literal y la fecha. En su página, añade la fuente que la recoge y pulsa «Guardar y publicar»: si la persona está publicada, aparece en su ficha y en la búsqueda. «Retirar la cita», con su motivo, la quita de la web sin vuelta atrás.

Valen como fuente el Registro de Partidos Políticos del Ministerio del Interior o el BOE para un partido, y la ficha oficial del cargo o el BOE para una persona ([docs/fuentes-y-evidencias.md](docs/fuentes-y-evidencias.md)). Sin fuente no se publica. El enlace de la ficha se genera del nombre y se puede cambiar mientras es borrador; desde que se publica, ya no cambia. Corregir algo publicado pide un motivo y se ve en la web al guardarlo; una cita corregida indica en la web la fecha de la corrección. Cada cambio queda en el historial de su página, con la cuenta que lo hizo.

Tras 5 contraseñas incorrectas seguidas, la cuenta se bloquea 15 minutos. Fuera de las lecturas públicas, la API rechaza con 401 cualquier petición sin sesión: por ejemplo, `curl -i -X POST http://localhost:5080/panel/people`. Los detalles están en [docs/api.md](docs/api.md#autenticación).

## Configuración

| Variable | Dónde | Para qué |
| --- | --- | --- |
| `MYSQL_HOST`, `MYSQL_PORT`, `MYSQL_DATABASE`, `MYSQL_USER`, `MYSQL_PASSWORD` | `.env` de la raíz | La API los usa para conectarse. Con Docker, Compose crea la base y el usuario con estos mismos valores. |
| `ConnectionStrings__Default` | `.env` de la raíz | Es opcional. Si la defines, la API usa esta cadena completa en lugar de las variables `MYSQL_*`. |
| `API_URL` | `web/.env.local` | Indica dónde busca la web la API. Por defecto es `http://localhost:5080`. |

Las variables de entorno que ya estén definidas tienen prioridad sobre el `.env`. Ni el `.env` ni el `web/.env.local` se suben a Git.

## Base de datos

Las tablas se crean con migraciones de Entity Framework Core (`api/ArchivoMunin.Api/Migrations/`). La herramienta `dotnet-ef` está fijada en `dotnet-tools.json`; instálala una vez con:

```bash
dotnet tool restore
```

| Para… | Ejecuta |
| --- | --- |
| Crear o poner al día las tablas | `dotnet ef database update --project api/ArchivoMunin.Api` |
| Lo mismo y, además, cargar la demo | `dotnet run --project api/ArchivoMunin.Api -- cargar-demo` |
| Lo mismo y, además, crear una cuenta del panel o cambiar su contraseña | `dotnet run --project api/ArchivoMunin.Api -- crear-cuenta tu-nombre` |
| Lo mismo y, además, comparar un lote de diputados del Congreso con la base, sin importar nada todavía ([docs/importacion.md](docs/importacion.md)) | `dotnet run --project api/ArchivoMunin.Api -- importar-diputados vista-previa datos/congreso/xv/muestra` |
| Importar como borradores lo que revisó esa vista previa, con el número que dio | `dotnet run --project api/ArchivoMunin.Api -- importar-diputados aplicar datos/congreso/xv/muestra número-de-vista-previa` |
| Lo mismo y, además, importar el catálogo de municipios de Cantabria del INE ([docs/municipios.md](docs/municipios.md)); con `comprobar` en lugar de `aplicar`, solo lo comprueba, sin abrir la base | `dotnet run --project api/ArchivoMunin.Api -- importar-municipios aplicar datos/ine/municipios/2026` |
| Lo mismo y, además, registrar el Parlamento de Cantabria y su XI legislatura ([docs/instituciones.md](docs/instituciones.md)); con `comprobar`, solo lo comprueba | `dotnet run --project api/ArchivoMunin.Api -- registrar-institucion aplicar datos/cantabria/parlamento/xi` |
| Lo mismo y, además, registrar los grupos de la XI y el partido de su lista, tras la institución; con `comprobar`, solo lo comprueba | `dotnet run --project api/ArchivoMunin.Api -- registrar-grupos aplicar datos/cantabria/parlamento/xi/grupos` |
| Lo mismo y, además, comparar con la base los diputados de la XI del Parlamento de Cantabria, tras registrar la institución; se aplica como los del Congreso | `dotnet run --project api/ArchivoMunin.Api -- importar-diputados vista-previa datos/cantabria/parlamento/xi/diputados` |
| Lo mismo y, además, cargar como borradores las declaraciones de bienes del piloto, tras importar a sus diputados ([su LEEME](datos/congreso/xv/bienes-piloto/LEEME.md)); se publican en el panel, y con `comprobar` solo se comprueba el lote | `dotnet run --project api/ArchivoMunin.Api -- cargar-bienes aplicar datos/congreso/xv/bienes-piloto` |
| Ver qué migraciones están aplicadas | `dotnet ef migrations list --project api/ArchivoMunin.Api` |
| Añadir una migración tras cambiar el modelo | `dotnet ef migrations add NombreDelCambio --project api/ArchivoMunin.Api --output-dir Migrations` |
| Vaciar la base (quita todas las tablas y sus datos) | `dotnet ef database update 0 --project api/ArchivoMunin.Api` |

Hay veinticinco tablas:
- `parties` (partidos), `people` (personas), `sources` (fuentes, con su URL y la fecha de consulta) y `statements` (declaraciones, con la fecha del hecho y la referencia a página, minuto o sección);
- `topics` (temas) y `statement_topics` (los temas de cada declaración). La migración crea tres temas: vivienda, sanidad e impuestos;
- `institutions`, `legislatures`, `parliamentary_groups` y `parliamentary_group_parties` (el partido de la lista de un grupo, con su fuente);
- `positions` (cargos) y `memberships` (pertenencias a un partido o a un grupo), con su periodo y su fuente;
- `accounts` (cuentas del panel, con el hash de la contraseña) y `account_sessions` (sus sesiones, con el hash del token);
- `revisions` (el historial de cambios del panel: qué cuenta cambió qué, cuándo y por qué);
- `import_runs` e `import_run_items` (el registro de cada importación de diputados y de sus filas);
- `municipalities` (el catálogo de municipios del INE, con su código, su denominación y su fuente);
- `votings` e `individual_votes` (votaciones nominales de la XV y el voto de cada cargo);
- `policies` y `policy_revisions` (posiciones por tema y su historial);
- `economic_concepts` (retribuciones, dietas e indemnizaciones: baremo, cifra declarada o pago documentado, con importe, moneda, unidad, vigencia y fuente);
- `asset_declarations` y `asset_declaration_items` (declaraciones de bienes por persona y fecha, con su fuente, y sus partidas por categoría, con alcance y valor informado o «no consta»).

Una declaración, una persona o un partido pueden estar en borrador o publicados, y la base impide publicarlos sin fuente. Una declaración, además, puede estar retirada. El detalle está en [docs/modelo-de-datos.md](docs/modelo-de-datos.md).

`cargar-demo` añade datos ficticios marcados con `IsDemo`:
- dos partidos y dos personas, publicados con la fuente de su nombre;
- trece fuentes en `example.org`;
- seis declaraciones, cinco publicadas y una en borrador, con sus temas;
- dos instituciones, una estatal y una autonómica, con tres legislaturas, tres grupos parlamentarios y dos vínculos de grupo y partido;
- cuatro cargos: tres de la Persona Demo (uno autonómico) y uno de la Otra Persona Demo;
- siete pertenencias: la Persona Demo, a su partido y a tres grupos sucesivos (uno autonómico); la otra persona, a un grupo y a dos partidos sucesivos (cambia de partido el 1 de marzo de 2026);
- cuatro conceptos económicos (D-38): un baremo y un pago con el mismo importe mensual, una cifra declarada y una dieta sin cuantía publicada;
- dos declaraciones de bienes de la Persona Demo, de 2025 y 2026, con fuentes distintas: la primera con valores informados y la segunda con sus partidas como «no consta» (D-41).

Se puede repetir: actualiza esos registros en lugar de duplicarlos, deshace lo que se haya cambiado en ellos desde el panel y borra su historial. Al terminar muestra cuántas filas hay en cada tabla.

## Roadmap

La [beta del Congreso](Calendario_Claude_Code_Transparencia.md) y el [piloto del Parlamento de Cantabria](Calendario_Cantabria.md) tienen roadmaps separados. Cada uno muestra el porcentaje global, el de cada semana y el estado de cada tarea. Se pasa de uno a otro con los enlaces de arriba de la página.

| Roadmap | Dirección | Tareas | Estado |
| --- | --- | --- | --- |
| Beta del Congreso | `http://localhost:3000/roadmap` | 25 (TXX): cada una suma 4 puntos | `web/app/roadmap/roadmap.json` |
| Piloto de Cantabria | `http://localhost:3000/roadmap/cantabria` | 12 (CANXX): cada una suma unos 8 puntos | `web/app/roadmap/cantabria/roadmap.json` |

El estado se consulta y se cambia desde la raíz con el script. El identificador indica qué roadmap cambia:

```bash
node scripts/roadmap.mjs next beta      # recomienda qué retomar o planificar, sin cambiar el estado
node scripts/roadmap.mjs next cantabria # lo mismo para el piloto regional
node scripts/roadmap.mjs show T07       # entregable, dependencias, exclusiones y criterio de cierre
node scripts/roadmap.mjs start T04      # en curso, si sus dependencias están terminadas
node scripts/roadmap.mjs complete T04   # terminada, con la fecha de hoy, si estaba en curso
node scripts/roadmap.mjs reopen T04     # de nuevo pendiente
node scripts/roadmap.mjs start CAN01    # lo mismo en el roadmap de Cantabria
node scripts/roadmap.mjs check          # valida los dos planes y muestra su avance
```

Las dependencias y el criterio de aceptación de cada tarea están en su fila del calendario, en las columnas «Depende de» y «Se puede cerrar cuando». Una tarea de Cantabria puede depender de una de la beta: `start CAN01` no la empieza mientras T04 no esté terminada.

En desarrollo, el cambio se ve al recargar la página. En la web publicada, cuando se despliega el commit con el JSON.

## Documentación

| Para saber… | Lee |
| --- | --- |
| Qué leer para un cambio y cómo trabajar en el repositorio | [AGENTS.md](AGENTS.md) |
| Qué se publica, de dónde sale y cómo se cita | [docs/fuentes-y-evidencias.md](docs/fuentes-y-evidencias.md) |
| Qué significa cada término | [docs/glosario.md](docs/glosario.md) |
| Cómo encajan la web, la API y la base | [docs/arquitectura.md](docs/arquitectura.md) |
| Qué tablas hay y sus reglas | [docs/modelo-de-datos.md](docs/modelo-de-datos.md) |
| Cómo se importan los diputados del Congreso | [docs/importacion.md](docs/importacion.md) |
| Cómo se importa el catálogo de municipios | [docs/municipios.md](docs/municipios.md) |
| Cómo se registran una institución, su legislatura y sus grupos | [docs/instituciones.md](docs/instituciones.md) |
| Colores, tipografía, textos y accesibilidad | [docs/diseno.md](docs/diseno.md) |
| Cómo se escribe el código y se usa Git | [docs/convenciones.md](docs/convenciones.md) |
| Qué comprobar durante la implementación y al cerrar | [docs/verificacion.md](docs/verificacion.md) |
| Por qué se decidió cada cosa | [docs/decisiones.md](docs/decisiones.md) |
| Cómo se hace una tarea del calendario o una migración | [docs/procedimientos/](docs/procedimientos/) |

Consulta el [equipo y sus skills](docs/equipo.md) para usar Claude Code o Codex en el proyecto.

Las [comprobaciones de cierre](docs/verificacion.md#al-cerrar) reproducen los bloques de GitHub Actions en local.

## Con Docker

Si no tienes MySQL instalado, Docker Compose levanta un MySQL 8.4 que crea la base y el usuario con los valores del `.env`. Sustituye el paso 2 del arranque por:

```bash
docker compose up -d db
docker compose ps        # espera a que el estado sea healthy
```

Si ya tienes un MySQL local en el 3306, pon otro puerto en `MYSQL_PORT`, por ejemplo el 3310.

Para pararlo:

```bash
docker compose down      # para MySQL y conserva los datos
docker compose down -v   # para MySQL y borra los datos
```

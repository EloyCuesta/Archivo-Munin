# Importación de diputados

Cómo entran en el archivo los diputados del Congreso: de qué legislatura y de qué ficheros, qué se lee de cada uno, cómo se revisa un lote antes de aplicarlo y qué se guarda (T10 a T12; D-26, D-27 y, para la fecha de actualización, D-28 en `docs/decisiones.md`). Desde CAN04, el mismo comando y los mismos pasos importan los diputados del Parlamento de Cantabria desde una relación revisable de su directorio: su formato está en «[Lotes del Parlamento de Cantabria](#lotes-del-parlamento-de-cantabria)» (D-34). Cómo se cita lo importado está en [fuentes y evidencias](fuentes-y-evidencias.md).

## Legislatura

La XV, la que los datos abiertos dan como actual: LEGISLATURAACTUAL «S» en el fichero de diputados de todas las legislaturas. Los ficheros de diputados en activo y de baja son de la XV, y la XVI no aparece en los datos abiertos (consulta del 8 de diciembre de 2026). El inicio, el 17/08/2023, sale del fichero de diputados de todas las legislaturas: columna FECHAINICIOLEGISLATURA de las filas de la «Leg. XV». Su FECHAFINLEGISLATURA está vacía, así que la legislatura se guarda sin fecha de fin.

## Ficheros

| Fichero | Dónde | Qué trae |
| --- | --- | --- |
| DiputadosActivos__AAAAMMDDhhmmss.json | [Datos abiertos del Congreso: diputados](https://www.congreso.es/es/opendata/diputados) | Una fila por diputado en activo |
| DiputadosDeBaja__AAAAMMDDhhmmss.json | La misma página | Una fila por diputado que causó baja en la legislatura actual |
| La respuesta del buscador | [Buscador de diputados](https://www.congreso.es/es/busqueda-de-diputados) | Una fila por diputado de la legislatura, en activo o de baja, con su `codParlamentario` |

Los ficheros de datos abiertos no traen identificador. El `codParlamentario`, que identifica al diputado en la legislatura y forma la dirección de su ficha, solo está en el buscador. El Congreso publica los mismos datos en CSV y XML; se usa el JSON, que se lee sin dependencias. El nombre de cada fichero lleva la fecha y la hora en que se generó, y cambia cada día.

En el lote del 8 de diciembre de 2026 hay 137 diputados en activo y 275 de baja, 412 en el buscador. 213 de esas bajas comparten la fecha 06/10/2026.

### Columnas de los ficheros de diputados

| Columna | Formato | Qué se hace con ella |
| --- | --- | --- |
| NOMBRE | «Apellidos, Nombre» | El nombre de la persona, como «Nombre Apellidos». Parte de la clave con el buscador |
| CIRCUNSCRIPCION | Texto | El cargo: «Diputado por …» o «Diputada por …». Parte de la clave |
| FORMACIONELECTORAL | Siglas | La formación electoral del cargo, tal cual |
| FECHACONDICIONPLENA | DD/MM/AAAA | Inicio del cargo |
| FECHAALTA | DD/MM/AAAA | Parte de la clave con el buscador. No se guarda |
| FECHABAJA | DD/MM/AAAA, solo en el de bajas | Fin del cargo |
| GRUPOPARLAMENTARIO | Nombre completo | El grupo de la pertenencia |
| FECHAALTAENGRUPOPARLAMENTARIO | DD/MM/AAAA | Inicio de la pertenencia al grupo |
| FECHABAJAENGRUPOPARLAMENTARIO | DD/MM/AAAA, solo en el de bajas | Fin de la pertenencia al grupo |
| BIOGRAFIA | HTML | No se importa |

### Columnas del buscador

La página del buscador pide los diputados con un formulario (`POST`) y recibe `{"data": [...]}`. La dirección y el cuerpo de la petición para la XV, en activo y de baja (`tipo=2`), están en el `lote.json` de la muestra. Se guarda la respuesta tal cual, por ejemplo desde las herramientas de desarrollo del navegador con la página del buscador abierta.

| Columna | Qué se hace con ella |
| --- | --- |
| `apellidosNombre`, `nombreCircunscripcion`, `fchAlta` | La clave con los ficheros: tienen que coincidir con NOMBRE, CIRCUNSCRIPCION y FECHAALTA |
| `codParlamentario` | El identificador del cargo |
| `genero` | 1, «Diputado»; 2, «Diputada» |
| `idLegislatura` | Tiene que ser la del lote |
| `grupo`, `formacion`, `fchBaja` | Tienen que decir lo mismo que los ficheros |

Las demás columnas (`nombre`, `apellidos`, `idCircunscripcion`) no se leen.

## El lote

Una carpeta con los tres ficheros y `lote.json`, que dice de dónde sale cada uno. Por ejemplo, [el de la muestra](../datos/congreso/xv/muestra/lote.json):

| Campo | Qué es |
| --- | --- |
| `institution` | «Congreso de los Diputados»: el comando solo lee ese formato |
| `legislature` | Su número, su inicio (AAAA-MM-DD) y de dónde sale el inicio (`source.url` y una nota) |
| `accessedOn` | El día en que se descargaron los ficheros. Es la fecha de consulta de las fuentes que se crean, aunque la ficha no se abra al importar, hasta que alguien la compruebe (ver «Comprobar la ficha») |
| `files` | Cada fichero: `kind` (`active`, `left` o `search`), `path` (su nombre en la carpeta, de hasta 150 caracteres), `url` (la oficial) y, si constan, `lastModified`, `retrievedAt`, `method`, `body` y `note` |
| `files[].lastModified` | La última actualización del fichero: la cabecera `Last-Modified` de su descarga, en ISO 8601 (`2026-12-08T04:00:06Z`). Obligatoria en los ficheros de diputados (`active` y `left`). En cualquier fichero, no puede ser de un día posterior a `accessedOn`. Es la fecha de actualización de las fuentes que se crean (ver «Qué se guarda»). La respuesta del buscador no la da |

Un campo desconocido en `lote.json`, un fichero que falta, un fichero de diputados sin `lastModified` o una URL que no es de `https://www.congreso.es` paran el lote entero.

## Revisar e importar un lote

Un lote se importa en pasos separados (D-27): la vista previa no cambia ningún dato, las decisiones resuelven los posibles duplicados y la aplicación crea solo lo que se revisó.

```bash
# 1. Vista previa: clasifica cada fila frente a la base y da su número.
dotnet run --project api/ArchivoMunin.Api -- importar-diputados vista-previa datos/congreso/xv/muestra
# 2. Decisiones: una por cada retenida, en esa vista previa.
dotnet run --project api/ArchivoMunin.Api -- importar-diputados decidir número-de-vista-previa codParlamentario misma-persona enlace-de-la-persona
dotnet run --project api/ArchivoMunin.Api -- importar-diputados decidir número-de-vista-previa codParlamentario otra-persona
# 3. Aplicación de esa vista previa.
dotnet run --project api/ArchivoMunin.Api -- importar-diputados aplicar datos/congreso/xv/muestra número-de-vista-previa
```

La carpeta se busca desde la carpeta actual y, si no está, desde la raíz del repositorio, porque `dotnet run` arranca la API en la carpeta del proyecto. Cada orden aplica antes las migraciones pendientes. Para usar otra base, pon `MYSQL_DATABASE` en el entorno o como argumento después de la orden (`--MYSQL_DATABASE=nombre`): lo que empieza por «--» es del host (consulta la [configuración](../README.md#configuración)).

### Vista previa

Lee y comprueba el lote entero (la salida da primero cada fichero, con sus filas, su última actualización y su URL), y clasifica cada fila:

| Clase | Cuándo | Al aplicar |
| --- | --- | --- |
| Alta | Su `codParlamentario` no está en la legislatura y nadie de la base tiene su nombre | Se crea en borrador |
| Coincidencia | Ya importada, y la base dice lo mismo: nombre, cargo, formación electoral, inicio y fin del cargo, grupo y sus fechas | Nada |
| Conflicto | Ya importada, y la base dice otra cosa: un cambio oficial entre dos lotes o una corrección del panel. La salida da cada campo, los dos valores y, si el nombre se cambió en el panel, lo dice | Nada: la base conserva lo suyo |
| Retenida | Una persona de la base, u otra fila nueva del lote, tiene su nombre, sin distinguir tildes ni mayúsculas. No se empareja solo por el nombre | Lo que decida la revisión; sin decisión, nada |
| Rechazada | Tiene algún problema («Cuándo se rechaza una fila») | Nada |

La vista previa dice también si faltan en la base la institución, la legislatura o algún grupo, que se crean al aplicar si se importa alguna fila. Solo escribe en el registro de importaciones.

### Decidir las retenidas

Cada retenida espera una decisión, que se guarda en la vista previa y se puede cambiar antes de aplicarla. Cada decisión queda además en el registro, también la que no se guarda:
- `misma-persona enlace-de-la-persona`: la fila es de esa persona, que tiene que llamarse exactamente igual que en la ficha, con las mismas tildes y mayúsculas (si solo difiere en eso, corrige antes su nombre en el panel y vuelve a decidir), estar en borrador, no ser de la demo ni tener ya un cargo importado en la legislatura. Al aplicar, se le añaden el cargo y el grupo, con la ficha como fuente; su nombre y la fuente de su nombre no cambian.
- `otra-persona`: es otra persona con el mismo nombre. Al aplicar, se da de alta aparte, con otro enlace.

Una persona ya publicada no se une a una fila importada: su cargo y su grupo se verían antes de comprobar la ficha. Esa fila se queda sin decidir y sin importar.

### Aplicación

Aplica la vista previa si no se ha aplicado ya, si el lote es el mismo (la huella SHA-256 de `lote.json` y de los tres ficheros) y si la base da a cada fila la misma clase, frente a la misma persona. Si no, no hace nada y pide otra vista previa; tampoco si, mientras aplica, el panel cambia una persona a la que se añade un cargo. Crea las altas y las retenidas decididas en una transacción, y nunca cambia lo que ya estaba: un conflicto se queda como está y sigue saliendo en cada vista previa mientras la base y el lote no coincidan. Si la base tiene razón (un cambio deliberado en el panel), no desaparece; un cambio oficial de nombre, cargo o grupo entre dos lotes aún no tiene cómo aplicarse («Pendiente» en `docs/decisiones.md`).

| Código de salida | Vista previa y aplicación |
| --- | --- |
| 0 | No queda nada por revisar |
| 2 | Quedan conflictos, retenidas sin decidir o rechazadas: la salida dice cuáles y por qué. En la aplicación, lo demás ya está creado |
| 1 | No se ha hecho nada: el lote no se puede leer, no encaja con la base (la legislatura ya está con otro inicio), la vista previa no vale o la base ha cambiado. Las migraciones pendientes sí quedan aplicadas |

`decidir` y `comprobar` devuelven 0 si han hecho lo pedido y 1 si no.

### Registro de importaciones

Cada vista previa, decisión, aplicación y comprobación con fecha queda en `import_runs`, con su institución (`InstitutionSlug`, desde CAN04), también la que no hizo nada, con el motivo; `comprobar` sin fecha solo muestra y no queda. Cada fila, con su clase y su detalle, queda en `import_run_items` (`docs/modelo-de-datos.md`). El importador no escribe en el historial de cambios del panel, que exige una cuenta, y el registro no guarda quién ejecutó la orden («Pendiente» en `docs/decisiones.md`).

### Comprobar la ficha

```bash
dotnet run --project api/ArchivoMunin.Api -- importar-diputados comprobar 15 codParlamentario
dotnet run --project api/ArchivoMunin.Api -- importar-diputados comprobar 15 codParlamentario AAAA-MM-DD
```

Sin fecha, muestra la dirección de la ficha y lo importado: nombre, cargo, formación electoral y grupo, con sus fechas. Quien abre la ficha y ve que coincide registra la comprobación con la fecha en que la abrió, que no puede ser posterior a hoy ni anterior a la consulta que ya consta. Si no coincide, no registra nada: la diferencia queda pendiente, como un conflicto. El comando no abre la ficha: la comprobación la hace una persona.

Antes de registrarla, el comando revisa lo que D-18 dejaba para la revisión (que ningún otro registro cite esa fuente, que las pertenencias de la persona no se solapen y que su grupo no se salga de la legislatura) y que la última vista previa que trae ese cargo no dé un conflicto. La fecha pasa a ser la de consulta de la fuente de la ficha, que en una persona creada por el importador es también la de su nombre, y queda en `positions.CheckedOn`. También cambia la versión de la persona: un formulario del panel abierto antes no la pisa, sino que avisa de que ha cambiado. En una persona ya publicada, la nueva fecha se ve en la web en cuanto se registra, sin motivo ni historial: es la excepción a la regla de las correcciones (D-27).

Con la ficha comprobada, la persona ya se puede publicar desde el panel. La web muestra entonces su nombre, su cargo y su grupo con la fuente, la fecha de consulta y la de actualización de los ficheros (ver «Condiciones de reutilización»), que el importador guarda desde T12 (lo importado antes, en «Límites»).

### Cuándo se rechaza una fila

Una fila rechazada no se importa: solo queda en el registro. La salida da su fichero, su número de fila y cada problema:
- falta NOMBRE, CIRCUNSCRIPCION, FECHACONDICIONPLENA o FECHAALTA, o NOMBRE no tiene la forma «Apellidos, Nombre»;
- un texto lleva saltos de línea, tabuladores o caracteres invisibles, o no cabe en su columna;
- una fecha no es DD/MM/AAAA, es posterior a `accessedOn` o el orden no cuadra: condición plena antes del inicio de la legislatura, baja antes de la condición plena, alta en el grupo antes de la condición plena, o baja en el grupo antes del alta en el grupo o después de la baja;
- el fichero de activos trae fecha de baja o de baja en el grupo, o el de bajas no trae la de baja;
- trae grupo sin su fecha de alta en el grupo o, en el de bajas, sin su fecha de baja en el grupo; o trae fechas de grupo sin grupo. La fecha que falta no se deja vacía: se rechaza la fila;
- no casa con exactamente una fila del buscador, o el buscador da otro grupo, otra formación, otra baja u otra legislatura, o no da `codParlamentario` o `genero`. No se empareja solo por el nombre;
- su `codParlamentario` se repite en el lote. Si las filas tienen el mismo nombre, la salida lo dice: parecen etapas de la misma persona.

### Qué se guarda

| Registro | De dónde sale |
| --- | --- |
| Persona, en borrador | «Nombre Apellidos» de NOMBRE. El enlace se propone a partir del nombre, como en el panel |
| Cargo | «Diputado por …» o «Diputada por …», desde la condición plena hasta la baja, con el `codParlamentario` (`ExternalId`) y la formación electoral (`ElectoralList`) |
| Pertenencia al grupo | El grupo del fichero, con sus fechas de alta y baja |
| Fuente | La ficha del diputado en congreso.es, con un título como el de la página (comprobado en tres fichas), «Congreso de los Diputados» como editor y `accessedOn` como fecha de consulta, hasta que `comprobar` la renueva: la ficha no se abre al importar. Su fecha de actualización (`LastUpdatedOn`) es el día, en hora peninsular, del `lastModified` del fichero del que sale la fila (D-28). Acredita el nombre, el cargo y el grupo |
| Institución, legislatura y grupos | Se crean si no existen, sin fuente en la base (D-18): el inicio de la legislatura sale de `legislature.source` en `lote.json`, y los grupos, de los ficheros |

La API no publica a una persona con un cargo importado sin la comprobación de su ficha («Comprobar la ficha»), y el panel lo avisa al publicar.

Al repetir un lote, una fila cuyo `codParlamentario` ya está en la legislatura no se toca: es una coincidencia o un conflicto. Una persona con el mismo nombre que otra de la base, o que otra fila nueva del lote, queda retenida hasta que se decida.

## Límites

- Los ficheros solo traen el grupo actual, o el último de quien causó baja. Los anteriores salen en la ficha y no se importan: quien cambió de grupo durante la legislatura solo tiene el último, desde su alta en él, y una cita anterior saldrá «Sin dato publicado» en el grupo. En el lote del 8 dic 2026, 8 de las 412 filas tienen el alta en su grupo más de 30 días después de la condición plena: en ellas es probable que la ficha muestre un grupo anterior. El criterio no detecta un cambio en los primeros 30 días.
- No se importa ningún partido: la formación electoral va en el cargo y no es una pertenencia (D-26). Hasta que se decida de dónde sale el partido, en las citas de estas personas el partido sale «Sin dato publicado», y el filtro por partido de la búsqueda no las encuentra.
- No se importa a quién sustituye quien llegó por sustitución; su cargo sí, desde su condición plena. Tampoco la biografía.
- Se guarda un cargo por `codParlamentario` y legislatura. Si alguien se fuera y volviera con el mismo identificador, sus filas se rechazarían para revisarlas a mano. En el lote de la XV del 8 dic 2026 ningún nombre se repite entre las 412 filas.
- Un cambio entre dos lotes (una baja, un cambio de grupo o de nombre) sale como conflicto y no se aplica, y cómo se registra está pendiente («Pendiente» en `docs/decisiones.md`): el panel no edita cargos ni pertenencias, y corregir un nombre no es registrar un cambio de nombre (D-24). Mientras dure el conflicto, `comprobar` no registra la ficha de ese cargo. Un lote nuevo tampoco renueva la fecha de consulta; la renueva `comprobar`, tras abrir la ficha. La fecha de actualización no la renueva nada: la fuente conserva la del lote con que se creó (D-28). Lo importado antes de T12 no la tiene, porque la migración no la rellena: antes de publicar a esas personas hay que rellenarla con el `lastModified` del lote, como se hizo en la base de pruebas de T12. La API no lo comprueba al publicar.
- El buscador no es un fichero de datos abiertos, sino la respuesta que usa la propia página. Si cambia su formato, el lote no se lee y el comando lo dice.

## La muestra

[datos/congreso/xv/muestra](../datos/congreso/xv/muestra/LEEME.md) guarda 18 diputados: de cada fichero, la primera fila de cada uno de los nueve grupos, sin la columna BIOGRAFIA. La misma regla para todos los grupos. Se rehace desde el lote completo, que no se guarda en el repositorio:

```bash
node scripts/muestra-diputados.mjs carpeta-del-lote-completo datos/congreso/xv/muestra
```

El lote completo se prepara igual que la muestra, con los ficheros tal como se descargan y un `lote.json` con sus nombres. Se guarda fuera del repositorio, porque sus ficheros llevan la biografía: `.gitignore` deja fuera de `datos/` los ficheros oficiales con su nombre original (`Diputados*__*`).

## Condiciones de reutilización

El [aviso legal del Congreso](https://www.congreso.es/es/cem/aviso-legal) permite reutilizar la información de su web con cinco condiciones: no alterar su contenido, no desnaturalizar su sentido, citar la fuente, mencionar la fecha de la última actualización y hacer un uso diligente. El importador copia los valores tal cual, salvo el orden del nombre, que pasa a «Nombre Apellidos» como en la ficha. La muestra declara qué filas toma y qué columna quita, y cada dato importado cita la ficha oficial. La última actualización de cada fichero va en `lote.json` (`lastModified`), y el importador la guarda en la fuente de cada fila como su fecha de actualización. La web la muestra tras la fecha de consulta del nombre, el cargo y el grupo: «consultada el 8 dic 2026 · datos actualizados el 8 dic 2026» (D-28).

Las declaraciones de bienes del Congreso tienen su propia revisión y su propio comando, `cargar-bienes`, que necesita los cargos importados aquí: [su lote](../datos/congreso/xv/bienes-piloto/LEEME.md) y [sus condiciones](fuentes-y-evidencias.md#declaraciones-de-bienes-del-congreso) (D-42).

## Lotes del Parlamento de Cantabria

El Parlamento de Cantabria no publica datos abiertos de sus diputados: el directorio de cada legislatura y las fichas son HTML. El lote es una relación revisable de ese directorio, sacada a mano con el método de su `LEEME.md` (D-34). El de la XI está en `datos/cantabria/parlamento/xi/diputados/`.

`lote.json`:

| Campo | Qué es |
| --- | --- |
| `institution` | `parlamento-de-cantabria`: con él, el comando lee este formato |
| `legislature.number`, `legislature.startsOn` | El número y el inicio de la legislatura. Tienen que coincidir con los registrados con `registrar-institucion` ([instituciones](instituciones.md)): el importador no crea ni la institución ni la legislatura |
| `legislature.electionOn` | El día de las elecciones, que da la página de la legislatura. Ningún alta puede ser anterior |
| `accessedOn` | El día de la consulta del directorio y de las fichas |
| `directory.url`, `directory.pages`, `directory.rows` | La página de la legislatura y lo que dice su pestaña «Diputados»: cuántas páginas (`?page=0`, `?page=1`…) y cuántas filas («Mostrando 1 - 15 de 43») |
| `file` | El nombre de la relación, en la misma carpeta |
| `note` | Texto libre |

La relación es UTF-8, separada por tabuladores, con esta cabecera y una fila por entrada del directorio, en su orden:

| Columna | Qué es |
| --- | --- |
| `perfil` | El final del enlace de la ficha: `11l-iglesias-iglesias-mario`. Es el identificador del cargo en la legislatura |
| `pagina` | La página del directorio donde sale, desde 0 |
| `nombre_directorio` | El nombre como lo escribe el directorio: «Iglesias Iglesias, Mario». El importador lo guarda como «Mario Iglesias Iglesias» |
| `cargo` | «Diputado» o «Diputada», como lo escribe la ficha: en la fila del Pleno o, si no la hay, en la credencial o el escrito de renuncia de «Expedientes» |
| `alta_pleno` | La «Fecha de alta» del «Pleno del Parlamento de Cantabria» en la pestaña «Cargos» de la ficha (AAAA-MM-DD), o nada si la ficha no la da |
| `referencia` | Dónde lo dice la ficha, o por qué no hay alta, en hasta 200 caracteres. Se guarda en el cargo |

El lote no se lee si faltan filas (tiene que traer las de `directory.rows`), si alguna página no tiene ninguna fila o si la cabecera no es esa. Una fila se rechaza si su `perfil` no es un enlace válido o se repite, si el nombre no es «Apellidos, Nombre», si el cargo no es uno de los dos, si el alta es anterior a las elecciones o posterior a la consulta, o si falta la referencia.

Se guarda lo mismo que en el Congreso, con estas diferencias: el cargo es «Diputado» o «Diputada», desde el alta en el Pleno y sin fin; la fuente es la ficha, con el título de su página («Iglesias Iglesias, Mario | Parlamento de Cantabria»), «Parlamento de Cantabria» como editor y sin fecha de actualización, que las fichas no dan; no hay pertenencia a grupo ni formación electoral.

Una entrada sin alta en el Pleno (en la XI, 8 sustituidas según el dossier y una cuya ficha da el alta sin nombre de órgano) entra sin inicio ni fin. Un cargo sin inicio no cubre ningún día (D-18), así que no cuenta como escaño en activo en el filtro por fecha: sale en la cámara, con su referencia, y su periodo queda sin determinar. El registro de CAN05 se detalla más abajo.

Para comprobar una ficha, la institución va delante del número de la legislatura:

```bash
dotnet run --project api/ArchivoMunin.Api -- importar-diputados comprobar parlamento-de-cantabria 11 11l-iglesias-iglesias-mario
dotnet run --project api/ArchivoMunin.Api -- importar-diputados comprobar parlamento-de-cantabria 11 11l-iglesias-iglesias-mario AAAA-MM-DD
```

Límites:
- La relación es de un día: una baja o un alta posteriores exigen otro lote, y el importador no sobrescribe lo importado. Saldrá como conflicto.
- La ficha da una sola alta por fila en el grupo, que no siempre es la de entrada (puede ser la de portavoz): los grupos no se importan (D-34).
- No se importan la lista electoral, la biografía ni a quién sustituye cada uno.

### Sustitución de Gema Igual por José Luis Blanco (CAN05)

El [registro de la sustitución](../datos/cantabria/parlamento/xi/sustituciones/11l-8400-0014.json) enlaza las dos personas por su `perfil` del directorio de la XI. El Parlamento de Cantabria publicó las fuentes que se consultaron el 12 de diciembre de 2026. La fecha de consulta se aplica a todo el registro.

| Hecho | Fecha de 2026 | Evidencia |
| --- | --- | --- |
| Entrada del escrito de renuncia de Gema Igual Ortiz | 3 nov | [Expediente 11L/8400-0013](https://parlamento-cantabria.es/actividad/tramitacion/expediente-no-11l8400-0013), registro 1115654 |
| La Mesa toma conocimiento | 4 nov | [BOPCA 388, p. 19613](https://parlamento-cantabria.es/sites/default/files/bop-capitulos/11L-8400-0013-1_firmado.pdf), acuerdo publicado el 5 nov |
| Baja efectiva | Sin dato publicado | El expediente y el acuerdo no precisan el día de efecto. Se conserva `outgoing.endsOn` a `null`. |
| La Junta Electoral proclama a José Luis Blanco Fomperosa en sustitución de Gema Igual y el Pleno toma conocimiento | 9 nov | [BOPCA 392, p. 19713](https://parlamento-cantabria.es/sites/default/files/bop-capitulos/11L8400-0014-1_firmado.pdf), publicado el 16 nov |
| Alta en el Pleno | 9 nov | [Ficha de Blanco](https://parlamento-cantabria.es/informacion-general/composicion/blanco-fomperosa-jose-luis), Cargos, fila del Pleno |
| Alta en el Grupo Parlamentario Popular | 10 nov | Misma ficha, Cargos, fila del grupo |

El 9 de noviembre consta el alta en el Pleno. La pertenencia al grupo solo se acredita desde el día 10. El boletín identifica la lista electoral y la sustitución. La fecha al pie del anuncio (10 de noviembre) tampoco acredita el alta en el grupo.

El registro se conserva en el repositorio. La orden `importar-diputados` sigue leyendo el directorio de CAN04 y no incorpora esta relación ni la pertenencia a MySQL. Así se puede repetir el lote original sin alterar los cargos ya revisados.

Para comprobar el caso desde la raíz, ejecuta `node --test scripts/sustituciones-cantabria.test.mjs`. Las pruebas cruzan las dos fichas, el alta del directorio y el grupo de CAN02. Al revisar el registro, abre también las fuentes de la tabla para contrastar fechas y referencias.

## Votaciones nominales del Congreso

Tras aplicar la [muestra de diputados](../datos/congreso/xv/muestra/LEEME.md) o el lote completo de la XV, ejecuta desde la raíz:

```bash
dotnet run --project api/ArchivoMunin.Api -- cargar-votaciones
```

El comando lee la [muestra revisada](../datos/congreso/xv/votaciones.json) incluida al compilar. Contrasta la cámara, la legislatura, el código oficial, el nombre y la vigencia del cargo. Aplica todo en una transacción. Si falta un cargo o los datos difieren, detiene el lote. Repetirlo conserva los registros iguales. Para ver los votos se necesita la ficha comprobada y publicada según el procedimiento de diputados.

Se tomaron tres puntos ferroviarios con votación separada. Las actas identifican al diputado por nombre y escaño. Se contrastaron individualmente los códigos de las fichas del Congreso de Cristina Abades Martínez (160), Santiago Abascal Conde (317) y José Luis Aceves Galindo (64) con el buscador oficial de la XV. El número de escaño solo localiza la fila del acta. La muestra mantiene las mismas tres personas en los tres puntos y no permite inferir el resultado de la cámara.

Para repetir la comprobación, abre el enlace de la moción y localiza el punto indicado. En el acta busca cada escaño y comprueba el nombre y el encabezado del bloque donde figura. La prueba `node --test scripts/votaciones.test.mjs` detecta cambios respecto al contraste del 12 de diciembre de 2026.

# Importación de diputados del Congreso

Cómo entran en el archivo los diputados del Congreso: de qué legislatura y de qué ficheros, qué se lee de cada uno y qué se guarda (T10, D-26 en `docs/decisiones.md`). Cómo se cita lo importado está en [fuentes y evidencias](fuentes-y-evidencias.md).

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
| `accessedOn` | El día en que se descargaron los ficheros. Es la fecha de consulta de las fuentes que se crean, aunque la ficha no se abra al importar (ver «Qué se guarda») |
| `files` | Cada fichero: `kind` (`active`, `left` o `search`), `path` (su nombre en la carpeta), `url` (la oficial) y, si constan, `lastModified` (su última actualización), `retrievedAt`, `method`, `body` y `note` |

Un campo desconocido en `lote.json`, un fichero que falta o una URL que no es de `https://www.congreso.es` paran el lote entero.

## Importar

```bash
dotnet run --project api/ArchivoMunin.Api -- importar-diputados datos/congreso/xv/muestra
```

La carpeta se busca desde la carpeta actual y, si no está, desde la raíz del repositorio, porque `dotnet run` arranca la API en la carpeta del proyecto. El comando aplica las migraciones pendientes, lee y comprueba el lote entero antes de tocar la base y escribe todo en una transacción. Para usar otra base, pon `MYSQL_DATABASE` en el entorno (consulta la [configuración](../README.md#configuración)).

| Código de salida | Qué pasó |
| --- | --- |
| 0 | Todo el lote está en la base: importado ahora o antes |
| 2 | Se ha importado lo válido y hay filas rechazadas o retenidas por posible duplicado: la salida dice cuáles y por qué |
| 1 | No se ha importado nada: el lote no se puede leer, no tiene filas válidas, la legislatura ya está con otro inicio o otra escritura chocó con la importación. Las migraciones pendientes sí quedan aplicadas |

### Cuándo se rechaza una fila

Una fila rechazada no deja nada en la base. La salida da su fichero, su número de fila y cada problema:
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
| Fuente | La ficha del diputado en congreso.es, con un título como el de la página (comprobado en tres fichas), «Congreso de los Diputados» como editor y `accessedOn` como fecha de consulta: la ficha no se abre al importar. Acredita el nombre, el cargo y el grupo |
| Institución, legislatura y grupos | Se crean si no existen, sin fuente en la base (D-18): el inicio de la legislatura sale de `legislature.source` en `lote.json`, y los grupos, de los ficheros |

Una persona importada no se publica hasta que alguien abre su ficha, comprueba el nombre, el cargo y el grupo, y pone a su fuente la fecha de esa comprobación, ni antes de la revisión de T11 ([fuentes y evidencias](fuentes-y-evidencias.md#cargos-y-pertenencias)).

Al repetir un lote, una fila cuyo `codParlamentario` ya está en la legislatura no se toca. Una persona con el mismo nombre que otra de la base, o que otra fila nueva del lote, no se importa: queda retenida como posible duplicado.

## Límites

- Los ficheros solo traen el grupo actual, o el último de quien causó baja. Los anteriores salen en la ficha y no se importan: quien cambió de grupo durante la legislatura solo tiene el último, desde su alta en él, y una cita anterior saldrá «Sin dato publicado» en el grupo. En el lote del 8 dic 2026, 8 de las 412 filas tienen el alta en su grupo más de 30 días después de la condición plena: en ellas es probable que la ficha muestre un grupo anterior. El criterio no detecta un cambio en los primeros 30 días.
- No se importa ningún partido: la formación electoral va en el cargo y no es una pertenencia (D-26). Hasta que se decida de dónde sale el partido, en las citas de estas personas el partido sale «Sin dato publicado», y el filtro por partido de la búsqueda no las encuentra.
- No se importa a quién sustituye quien llegó por sustitución; su cargo sí, desde su condición plena. Tampoco la biografía.
- Se guarda un cargo por `codParlamentario` y legislatura. Si alguien se fuera y volviera con el mismo identificador, sus filas se rechazarían para revisarlas a mano. En el lote de la XV del 8 dic 2026 ningún nombre se repite entre las 412 filas.
- Un cambio entre dos lotes (una baja, un cambio de grupo o de nombre) no se aplica: la fila ya importada no se toca. Tampoco se renueva la fecha de consulta: una cita posterior a la del primer lote sale «Sin dato publicado» en el grupo aunque el nuevo lote lo confirme (D-18). Comparar lotes y revisar los cambios es de T11.
- El importador no escribe en el historial de cambios, que es del panel y exige una cuenta. Lo que hizo queda en su salida. El registro de cada ejecución llega con T11.
- El buscador no es un fichero de datos abiertos, sino la respuesta que usa la propia página. Si cambia su formato, el lote no se lee y el comando lo dice.

## La muestra

[datos/congreso/xv/muestra](../datos/congreso/xv/muestra/LEEME.md) guarda 18 diputados: de cada fichero, la primera fila de cada uno de los nueve grupos, sin la columna BIOGRAFIA. La misma regla para todos los grupos. Se rehace desde el lote completo, que no se guarda en el repositorio:

```bash
node scripts/muestra-diputados.mjs carpeta-del-lote-completo datos/congreso/xv/muestra
```

El lote completo se prepara igual que la muestra, con los ficheros tal como se descargan y un `lote.json` con sus nombres. Se guarda fuera del repositorio, porque sus ficheros llevan la biografía: `.gitignore` deja fuera de `datos/` los ficheros oficiales con su nombre original (`Diputados*__*`).

## Condiciones de reutilización

El [aviso legal del Congreso](https://www.congreso.es/es/cem/aviso-legal) permite reutilizar la información de su web con cinco condiciones: no alterar su contenido, no desnaturalizar su sentido, citar la fuente, mencionar la fecha de la última actualización y hacer un uso diligente. El importador copia los valores tal cual, salvo el orden del nombre, que pasa a «Nombre Apellidos» como en la ficha. La muestra declara qué filas toma y qué columna quita, y cada dato importado cita la ficha oficial. La última actualización de cada fichero queda en `lote.json`; la base no la guarda, y si la web debe mostrarla está en «Pendiente» (D-26).

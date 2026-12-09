# Catálogo de municipios

Cómo entra en el archivo el catálogo de los municipios de Cantabria: de qué fichero oficial, qué se lee de él, qué se comprueba y qué se guarda (MUN01 del [plan municipal](plan-cantabria-municipios.md); D-29 en `docs/decisiones.md`). El catálogo es solo territorio: no crea ayuntamientos, corporaciones, cargos ni hechos políticos, y aún no se muestra en la web (MUN03).

## Fichero

| Dato | Valor |
| --- | --- |
| Operación | [Relación de municipios, provincias, comunidades y ciudades autónomas y sus códigos](https://www.ine.es/dyngs/INEbase/operacion.htm?c=Estadistica_C&cid=1254736177031&idp=1254734710990), del INE |
| Fichero | [diccionario26.xlsx](https://www.ine.es/daco/daco42/codmun/diccionario26.xlsx): «Relación de municipios y códigos por comunidades autónomas y provincias a 1 de enero de 2026», una hoja con todos los municipios de España |
| Fecha de referencia | 1 de enero de 2026 |
| Publicación | 4 de febrero de 2026, según la página de la operación |
| Última actualización | 13 de marzo de 2026, 06:35:43 UTC (cabecera `Last-Modified` de la descarga) |
| Consulta | 9 de diciembre de 2026 |
| SHA-256 | `07f8e8d64eba73fe9d425196fe82f4e09a9886a287abd650e88ca8d98dd49052` |
| En el repositorio | `datos/ine/municipios/2026/`, sin alterar, con su `lote.json` y su [LEEME](../datos/ine/municipios/2026/LEEME.md) |

El INE publica la misma relación por provincias en otro libro (`26codmun.xlsx`, una hoja por provincia). Se usa el diccionario, que tiene una sola hoja con cabecera fija.

El recuento se contrasta con el [número de municipios por provincias y comunidades autónomas](https://www.ine.es/daco/daco42/codmun/cod_num_muni_provincia_ccaa.htm) del INE: Cantabria, 102 (consulta del 9 dic 2026). Las modificaciones anotadas en el Registro de Entidades Locales después del 1 de enero de 2026 no entran hasta la relación siguiente.

### Columnas

La fila 1 es el título de la relación; la 2, la cabecera; desde la 3, un municipio por fila. Todas las celdas son texto.

| Columna | Formato | Qué se hace con ella |
| --- | --- | --- |
| CODAUTO | Dos cifras | Tiene que ser la comunidad del lote (`06`, Cantabria) |
| CPRO | Dos cifras | Elige las filas: solo se leen las de la provincia del lote (`39`) |
| CMUN | Tres cifras | Con CPRO, el código INE de cinco cifras: `39075` |
| DC | Una cifra | El dígito de control: tiene que ser el que da el código. No se guarda |
| NOMBRE | Texto | La denominación oficial, tal cual, con el artículo pospuesto: «Astillero, El» |

## El lote

Una carpeta con el fichero del INE y `lote.json`:

| Campo | Qué es |
| --- | --- |
| `publisher`, `title` | El editor y el título de la relación, que pasan a la fuente |
| `referenceDate` | El 1 de enero del año de la relación (AAAA-MM-DD). El título de la hoja tiene que terminar en «a 1 de enero de» ese año |
| `publishedOn`, `accessedOn` | La publicación, según la página de la operación, y el día de la descarga |
| `province`, `autonomousCommunity` | Los códigos de la provincia y de su comunidad, como texto |
| `expectedCount` | Cuántos municipios da el INE para la provincia; `countSource` dice dónde |
| `file` | `path`, `url` (en `https://www.ine.es/`), `listedAt` (la página que lo enlaza), `lastModified` (ISO 8601, UTC) y `sha256` |
| `note` | Texto libre |

Un campo desconocido o una fecha fuera de orden (la referencia, la publicación y la consulta, en ese orden; la última actualización, no después de la consulta) paran el lote.

## Obtenerlo de nuevo

```bash
mkdir -p datos/ine/municipios/AAAA
curl -sS -D cabeceras.txt -o datos/ine/municipios/AAAA/diccionarioAA.xlsx https://www.ine.es/daco/daco42/codmun/diccionarioAA.xlsx
sha256sum datos/ine/municipios/AAAA/diccionarioAA.xlsx
```

`Last-Modified` de `cabeceras.txt` va en `file.lastModified`, y el SHA-256, en `file.sha256`. La fecha de publicación y el recuento se leen en las dos páginas del INE de arriba. Después, `comprobar`.

## Comprobar e importar

```bash
# Lee y comprueba el lote, sin abrir la base.
dotnet run --project api/ArchivoMunin.Api -- importar-municipios comprobar datos/ine/municipios/2026
# Aplica las migraciones pendientes e importa.
dotnet run --project api/ArchivoMunin.Api -- importar-municipios aplicar datos/ine/municipios/2026
```

La carpeta se busca desde la carpeta actual y, si no está, desde la raíz del repositorio, como en `importar-diputados`. Para usar otra base, pon `MYSQL_DATABASE` (o `ConnectionStrings__Default`) en el entorno, o como argumento después de la carpeta (`--MYSQL_DATABASE=nombre`). Las dos órdenes dan primero el fichero, su URL, su última actualización, su SHA-256 y el recuento de códigos únicos de la provincia.

### Cuándo se rechaza el lote

El catálogo entra completo o no entra: cualquier problema para el lote entero y no se escribe nada. La salida da cada fila rechazada, con su número de fila en la hoja y cada problema.
- `lote.json` incompleto, con un campo desconocido o con fechas que no cuadran;
- el fichero no tiene el SHA-256 de `lote.json`, no es un libro que se pueda leer, su título no es el de la relación de ese año o falta la cabecera;
- una fila de la provincia con un código guardado como número (pierde los ceros: «001» pasa a 1), con CODAUTO de otra comunidad, CMUN que no son tres cifras, DC que no es el dígito de control de su código, NOMBRE vacío, con espacios a los lados, con tabuladores, saltos de línea o caracteres invisibles, de más de 200 caracteres o sin letras ni cifras, o con un código que ya salió en otra fila;
- un número de municipios distinto de `expectedCount`, o dos que darían el mismo enlace.

### Qué hace `aplicar`

En una transacción, por cada municipio del lote:

| Si en la base… | Pasa |
| --- | --- |
| No está su código | Se da de alta, con su enlace y la fuente del lote |
| Está, con la misma denominación y el mismo año | Nada |
| Está, con otra denominación u otro año | Conflicto: sale en la salida y no se cambia |

Si el enlace de un alta ya es de otro código, no se importa nada. Un municipio de la provincia que está en la base y no en el lote sale en la salida y no se borra. Código de salida: 0 si todo cuadra, 2 si quedan conflictos o municipios que no están en el lote (lo demás ya está creado) y 1 si no se ha hecho nada.

## Qué se guarda

| Registro | De dónde sale |
| --- | --- |
| Municipio (`municipalities`) | Código INE (CPRO + CMUN, como texto), denominación (NOMBRE), enlace y año de referencia |
| Enlace | De la denominación, sin tildes y con el artículo delante: «Astillero, El» da `el-astillero`; «Cabezón de la Sal», `cabezon-de-la-sal`. Se fija en el alta y no cambia aunque cambie la denominación (D-29) |
| Fuente | Una por relación y día de consulta, que comparten todos los municipios: la URL del fichero, su título, el INE como editor, la publicación, la consulta y la última actualización (`LastUpdatedOn`, el día en hora peninsular del `lastModified`) |

## Condiciones de reutilización

El [aviso legal del INE](https://www.ine.es/dyngs/AYU/index.htm?cid=125) permite reutilizar sus datos citando la fuente («Fuente: Sitio web del INE: www.ine.es», o «Elaboración propia con datos extraídos del sitio web del INE» si se tratan) y la fecha de la última actualización, sin sugerir que el INE participa en la reutilización. El fichero se guarda sin alterar. Cuando la web muestre el catálogo (MUN03), citará así la fuente.

## Límites
- Una denominación o un código que cambien entre dos relaciones (una fusión, un cambio de nombre) no tienen aún cómo aplicarse: salen como conflicto o como municipio que no está en el lote («Pendiente» en `docs/decisiones.md`).
- Las ejecuciones no quedan en el registro de importaciones, que es del Congreso (`import_runs`, D-27): la salida del comando es la evidencia.
- No hay pruebas automáticas de la API; la aceptación se comprobó a mano contra una base de pruebas (D-29).

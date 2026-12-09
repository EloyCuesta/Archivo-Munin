# Catálogo de municipios

Cómo entra en el archivo el catálogo de los municipios de Cantabria: de qué fichero oficial, qué se lee de él, qué se comprueba y qué se guarda (MUN01 del [plan municipal](plan-cantabria-municipios.md); D-29 en `docs/decisiones.md`). El catálogo es solo territorio: no crea ayuntamientos, corporaciones, cargos ni hechos políticos, y aún no se muestra en la web (MUN03). La agrupación comarcal y los polígonos de cada municipio están en [Agrupación comarcal y cartografía](#agrupación-comarcal-y-cartografía) (MUN02).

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

## Agrupación comarcal y cartografía

MUN02 del [plan municipal](plan-cantabria-municipios.md) (D-30 en `docs/decisiones.md`). Agrupa los 102 municipios del catálogo en comarcas para navegar por el archivo y les une su polígono, ambos por el código INE como texto. Son solo ficheros versionados: no entran en la base ni en la web hasta MUN03.

**La agrupación es editorial.** No es una división administrativa oficial: la [Ley 8/1999, de Comarcas de Cantabria](https://www.boe.es/buscar/act.php?id=BOE-A-1999-11981) reserva a una ley del Parlamento la creación de cada comarca, y ninguna de las dos fuentes de abajo se presenta como tal. Una comarca de esta agrupación tampoco es un órgano político. Las líneas del mapa son los límites municipales; los de cada comarca son solo la suma de sus municipios.

| Carpeta | Qué contiene |
| --- | --- |
| `datos/ign/unidades-administrativas/2026-12-09/` | La respuesta del IGN sin alterar (`cantabria.geojson`), con su `lote.json` y su [LEEME](../datos/ign/unidades-administrativas/2026-12-09/LEEME.md) |
| `datos/cantabria/comarcas/v1/` | La agrupación (`agrupacion.json`) y los dos derivados que salen de ella, `municipios.csv` y `municipios.geojson`, con su [LEEME](../datos/cantabria/comarcas/v1/LEEME.md) |
| `scripts/comarcas-cantabria.mjs` | Comprueba y prepara; sus pruebas, en `scripts/comarcas-cantabria.test.mjs` |

### Cartografía

| Dato | Valor |
| --- | --- |
| Servicio | [Unidades administrativas de España](https://www.ign.es/wfs-inspire/unidades-administrativas?service=WFS&request=GetCapabilities), WFS INSPIRE del IGN y el CNIG (la misma Base de Datos de Divisiones Administrativas de las [líneas límite del Centro de Descargas](https://centrodedescargas.cnig.es/CentroDescargas/limites-municipales-provinciales-autonomicos)) |
| Petición | `au:AdministrativeUnit` con `nationalCode` que empieza por `340639` (España, Cantabria, provincia 39), en GeoJSON y ETRS89 geográficas (EPSG:4258). La URL exacta está en `lote.json` |
| Descarga | 9 de diciembre de 2026, 14:45:02 UTC. El servicio no fecha los datos |
| SHA-256 | `f34658a75c1fa6c3844e741ef8589fd1718189d0c423799d749abfd89ecfd836` |
| Contenido | 104 unidades: la provincia, 102 municipios y la Comunidad de Campoo y Cabuérniga |
| Licencia | CC BY 4.0, según las capacidades del servicio. Atribución: «CC BY 4.0 ign.es» |

El código nacional del IGN tiene once cifras: `34` (España), `06` (Cantabria), `39` (provincia) y el código INE de cinco cifras. Las seis últimas de `34063939075` dan `39075`, Santander. La **Comunidad de Campoo y Cabuérniga** (`34063953072`) es un territorio de aprovechamiento común de Hermandad de Campoo de Suso, Cabuérniga, Los Tojos y Ruente, sin municipio ni código INE. Se conserva como `territorio_sin_municipio`, sin comarca, para que el mapa no tenga un hueco, y `lote.json` la declara: otra unidad sin código INE para el lote.

Se usó el WFS y no la descarga del Centro de Descargas porque se pide con una URL reproducible, sin formulario, y devuelve solo Cantabria.

#### Capa del Gobierno de Cantabria

La [capa de municipios del Gobierno de Cantabria](https://services-eu1.arcgis.com/nA3ZoO5T3PsqLUnE/arcgis/rest/services/L%C3%ADmites_Administrativos_%28vista_p%C3%BAblica%29/FeatureServer/3) se consultó el 9 de diciembre de 2026 y no se usa:
- **Contenido.** 103 polígonos: los 102 códigos del INE y un `39000` para la Comunidad de Campoo y Cabuérniga, que no es un código INE. Los nombres coinciden con los del INE (en mayúsculas y con el artículo entre paréntesis). Dice salir de la base 1:25.000 del IGN; los 103 polígonos llevan como última edición el 23 de mayo de 2023.
- **Código.** `COD_INE` es un número de coma flotante, no texto: habría que convertirlo a cinco cifras.
- **Licencia.** Su ficha remite a una «Licencia de Uso No Comercial» del Decreto de Cantabria 87/2013 y pide citar como propietario al Colegio Oficial de Arquitectos de Cantabria, mientras el servicio atribuye los datos al IGN y el CNIG. Una licencia no comercial y una atribución contradictoria son peores que la CC BY 4.0 del IGN.
- **Áreas.** Difieren de las del IGN hasta un 1,9 % (Potes). No se ha investigado la causa.

### Agrupación

`agrupacion.json` copia tal cual las listas de dos fuentes, consultadas el 9 de diciembre de 2026, y declara a qué comarca equivale cada etiqueta de cada fuente:

| Fuente | Papel | Qué es |
| --- | --- | --- |
| [Anexo:Municipios y comarcas de Cantabria](https://es.wikipedia.org/w/index.php?title=Anexo:Municipios_y_comarcas_de_Cantabria&oldid=169234758), Wikipedia, revisión del 29 de agosto de 2025 (CC BY-SA 4.0) | Base | Las diez comarcas tradicionales, que el artículo «Comarcas de Cantabria» describe sin carácter administrativo. No cita de dónde sale la agrupación y fecha los nombres a 1 de enero de 2010. Es una fuente secundaria: da la base editorial, no la prueba |
| [Datos de turismo rural por zonas turísticas](https://www.icane.es/data/rural-tourism-area-zones), ICANE, actualizado el 9 de octubre de 2026 | Contraste | Las nueve zonas turísticas de la encuesta de turismo rural del INE, con sus municipios en la nota al pie. Es oficial, pero son zonas estadísticas de turismo, no comarcas. La página no indica licencia |

El script resuelve cada nombre de las listas a un código del catálogo, sin tildes, mayúsculas ni guiones y con el artículo del INE delante. Un nombre que no se resuelve es un error, salvo que figure en `aliases`; el único es «Villaverde de Trucíos», nombre anterior de Valle de Villaverde (39101). Después, por cada municipio:

| Si… | Estado | Comarca |
| --- | --- | --- |
| Las dos fuentes lo ponen en la misma comarca, según las equivalencias | `contrastada` | Esa |
| No coinciden, o una de ellas no tiene equivalente («Costa Central» del ICANE) | `pendiente_revision` | Ninguna; `municipios.csv` da lo que dice cada fuente |
| Está pendiente y `reviews` lo resuelve, con motivo, fecha y al menos una evidencia | `revisada` | La de la revisión |

#### Versión 1

81 municipios contrastados y 21 pendientes; ninguno revisado. Por comarca: Asón-Agüera 9, Besaya 9, Campoo-Los Valles 11, Liébana 7, Saja-Nansa 9, Santander 6, Trasmiera 17, Valles Pasiegos 13, Costa Occidental 0 y Costa Oriental 0.

Las dos comarcas costeras quedan vacías porque el ICANE no las tiene: reparte la costa entre Asón-Agüera, Costa Central y Saja-Nansa. Los 21 pendientes:

| Según el anexo | Según el ICANE | Municipios |
| --- | --- | --- |
| Costa Oriental | Asón-Agüera | Castro-Urdiales, Colindres, Laredo, Liendo |
| Costa Occidental | Costa Central | Alfoz de Lloredo, Comillas, Ruiloba, Santillana del Mar, Udías |
| Costa Occidental | Saja-Nansa | San Vicente de la Barquera, Valdáliga, Val de San Vicente |
| Saja-Nansa | Costa Central | Cabezón de la Sal, Mazcuerras, Reocín |
| Besaya | Costa Central | Polanco, Suances |
| Santander | Costa Central | Miengo |
| Santander | Valles Pasiegos | Penagos |
| Trasmiera | Valles Pasiegos | Liérganes, Miera |

Antes de publicar el mapa (MUN03) hay que resolverlos en `reviews`, con una fuente que lo justifique, o explicar en la web que esos municipios no tienen comarca asignada («Pendiente» en `docs/decisiones.md`). Cabezón de la Sal, uno de los tres pilotos, está entre ellos.

### Derivados

| Fichero | Qué tiene |
| --- | --- |
| `municipios.csv` | Una fila por municipio, por código: `codigo_ine`, `municipio` (denominación del INE), `comarca_id`, `comarca`, `estado` y lo que dice cada fuente (`segun_anexo`, `segun_icane`) |
| `municipios.geojson` | Los 102 municipios y el territorio sin municipio, con `codigo_ine` como texto, `municipio`, `tipo`, `comarca_id`, `comarca` y `estado`. Coordenadas del IGN redondeadas a seis decimales (unos 10 cm) y en `metadata`, el aviso de la agrupación, la fuente de la geometría, la licencia y la atribución |

Son el resultado del script: no se editan a mano.

### Preparar y comprobar

```bash
# Comprueba las fuentes, la unión y que los derivados guardados son los que salen de ellas. No escribe.
node scripts/comarcas-cantabria.mjs comprobar
# Lo mismo y, si no hay errores, reescribe municipios.csv y municipios.geojson.
node scripts/comarcas-cantabria.mjs preparar
# Pruebas con datos alterados (códigos duplicados o sin pareja, geometrías rotas, fuentes incompletas).
node --test scripts/comarcas-cantabria.test.mjs
```

Ambas órdenes admiten la carpeta de otra versión de la agrupación (`datos/cantabria/comarcas/v1` por defecto). Salida 0 si todo cuadra y 1 si no; con errores no se escribe nada. Se comprueba:
- el SHA-256 del fichero del INE y el del IGN frente a su `lote.json`, y los 102 municipios del catálogo;
- en la cartografía: cada unidad es de la provincia; un polígono y solo uno por código INE; ningún código del catálogo sin polígono ni polígono sin municipio; las unidades sin código INE, declaradas en `lote.json`; nombres del IGN frente a los del INE (si difieren, es un aviso);
- cada geometría: `Polygon` o `MultiPolygon`, anillos cerrados de al menos cuatro posiciones, coordenadas válidas, área no nula y dentro de la caja de la provincia, también tras redondear;
- huecos y solapes: la suma de las áreas de los municipios y del territorio sin municipio frente al área de la provincia (5.332,3 km², diferencia 0,000 % en esta versión; se admite hasta el 0,5 %);
- en la agrupación: cada fuente da los 102 municipios una sola vez, cada nombre se resuelve, cada etiqueta tiene equivalencia y cada revisión trae motivo, fecha y evidencia.

#### Rehacer la cartografía

Descarga la URL de `file.url` del `lote.json` en una carpeta nueva con la fecha de consulta, calcula el SHA-256 y escribe un `lote.json` nuevo:

```bash
mkdir -p datos/ign/unidades-administrativas/AAAA-MM-DD
curl -sS -D cabeceras.txt -o datos/ign/unidades-administrativas/AAAA-MM-DD/cantabria.geojson "URL de file.url"
sha256sum datos/ign/unidades-administrativas/AAAA-MM-DD/cantabria.geojson
```

Después, apunta `cartography` de una versión nueva de la agrupación a esa carpeta y ejecuta `preparar`. Un cambio de las listas de las fuentes, de las equivalencias o de las revisiones también es una versión nueva (`v2`): la anterior se conserva.

### Límites
- **Fuentes de la agrupación.** No hay una agrupación comarcal oficial de los 102 municipios que se haya podido localizar. La base es una fuente secundaria sin origen citado, y el contraste, una zonificación turística. Que coincidan da confianza, no oficialidad.
- **Validez topológica.** No se comprueban autointersecciones ni anillos que se cortan. Los huecos y solapes solo se detectan por el balance de áreas, que es aproximado (área esférica) y no dice dónde están.
- **Fecha de los límites.** El servicio del IGN no fecha los datos: la única fecha es la de la descarga. Un deslinde posterior no entra hasta otra descarga.
- **Tamaño.** La respuesta del IGN ocupa 6,9 MB y el derivado, 1,1 MB. El mapa de MUN03 seguramente necesite una geometría simplificada, que será otro derivado.
- **Licencias de las fuentes de la agrupación.** De Wikipedia y del ICANE solo se toma la asignación de cada municipio, no su texto. La página del ICANE no da licencia.
- **Sin base ni web.** Nada de esto está en MySQL ni se muestra; MUN03 decide cómo llega a la web, que tendrá que mostrar la atribución del IGN y el aviso de que la agrupación es editorial.

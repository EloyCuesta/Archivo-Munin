# Muestra del lote de diputados de la XV legislatura

Datos oficiales del Congreso de los Diputados para probar el importador (`importar-diputados`). Qué se lee de cada fichero y qué se guarda está en la [importación de diputados](../../../../docs/importacion.md).

| Fichero | Qué es |
| --- | --- |
| `lote.json` | De dónde sale cada fichero: la URL oficial, su última actualización y la fecha de consulta |
| `DiputadosActivos.json` | 9 de las 137 filas del fichero de diputados en activo |
| `DiputadosDeBaja.json` | 9 de las 275 filas del fichero de diputados de baja |
| `BusquedaDiputados.json` | Las filas de esos 18 diputados en el buscador del Congreso, que da su `codParlamentario` |

## Cómo se eligieron

De cada fichero, la primera fila de cada uno de los nueve grupos parlamentarios, en el orden del propio fichero (alfabético por apellidos). Es la misma regla para todos los grupos. Se quita la columna BIOGRAFIA; lo demás está tal cual.

La muestra se rehace a partir de los tres ficheros completos y su `lote.json`:

```bash
node scripts/muestra-diputados.mjs carpeta-del-lote-completo datos/congreso/xv/muestra
```

## Fuente

Congreso de los Diputados: [datos abiertos de diputados](https://www.congreso.es/es/opendata/diputados) y [buscador de diputados](https://www.congreso.es/es/busqueda-de-diputados). Los ficheros de diputados en activo y de baja se actualizaron por última vez el 8 de diciembre de 2026 a las 04:00 UTC y se descargaron ese día. La respuesta del buscador no da fecha de actualización; se obtuvo el 8 de diciembre de 2026 a las 13:41 UTC. Aquí los ficheros llevan un nombre sin fecha; la URL original de cada uno, con su nombre, está en `lote.json`.

Se reutilizan según el [aviso legal](https://www.congreso.es/es/cem/aviso-legal) del Congreso: sin alterar su contenido ni desnaturalizar su sentido, citando la fuente y la fecha de la última actualización, y con un uso diligente.

# Agrupación comarcal editorial de Cantabria, versión 1

**No es una división administrativa oficial.** Agrupa los 102 municipios de Cantabria para navegar por el archivo. Ninguna comarca de esta agrupación está constituida por ley ni es un órgano político. Criterio, fuentes, resultados y límites: [Agrupación comarcal y cartografía](../../../../docs/municipios.md#agrupación-comarcal-y-cartografía).

| Fichero | Qué es |
| --- | --- |
| `agrupacion.json` | El criterio, las diez comarcas, las listas de las dos fuentes copiadas tal cual, las equivalencias entre sus etiquetas y las comarcas, los alias de nombres y las revisiones (ninguna en esta versión) |
| `municipios.csv` | Derivado: cada municipio con su comarca, su estado (`contrastada`, `revisada` o `pendiente_revision`) y lo que dice cada fuente |
| `municipios.geojson` | Derivado: los polígonos del IGN de `datos/ign/unidades-administrativas/2026-12-09` unidos por código INE, con la comarca y el estado |

Los derivados salen de `node scripts/comarcas-cantabria.mjs preparar` y no se editan a mano. Esta versión deja 81 municipios contrastados y 21 pendientes de revisión.

## Fuentes

- Agrupación base: [Anexo:Municipios y comarcas de Cantabria](https://es.wikipedia.org/w/index.php?title=Anexo:Municipios_y_comarcas_de_Cantabria&oldid=169234758), Wikipedia en español, revisión del 29 de agosto de 2025 (CC BY-SA 4.0). Consultado el 9 de diciembre de 2026.
- Contraste: [Datos de turismo rural por zonas turísticas](https://www.icane.es/data/rural-tourism-area-zones), Instituto Cántabro de Estadística, con datos de la encuesta de turismo rural del INE; última actualización, 9 de octubre de 2026. Consultado el 9 de diciembre de 2026.
- Municipios: relación del INE a 1 de enero de 2026 (`datos/ine/municipios/2026`).
- Polígonos: IGN, CC BY 4.0, «CC BY 4.0 ign.es». Coordenadas redondeadas a seis decimales.

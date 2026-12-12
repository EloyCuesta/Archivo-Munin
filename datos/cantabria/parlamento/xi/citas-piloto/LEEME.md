# Cuatro intervenciones sobre vivienda en el Parlamento de Cantabria

El [fichero de citas](citas.json) contiene cuatro borradores de la XI legislatura. El 23 de junio de 2025, el Pleno debatió una proposición no de ley sobre las medidas de vivienda del presidente del Gobierno de España (11L/4300-0279). La muestra permite leer las intervenciones de los cuatro grupos en el mismo debate.

**Fuente.** Parlamento de Cantabria, [Diario de Sesiones, serie A, núm. 73, fascículo 1, punto 7](https://parlamento-cantabria.es/sites/default/files/11L%20Punto%207%20Pleno%20%2873-A%20fasc%C3%ADculo%201%29_firmado.pdf), páginas 5731 a 5737. Consulta del 12 de diciembre de 2026.

| Grupo al que se concede el turno | Interviniente | Página impresa | Página del PDF | Contexto |
| --- | --- | --- | --- | --- |
| Socialista | Mario Iglesias Iglesias | 5731 | 1 | Evolución del precio de la vivienda en Cantabria |
| Vox | Armando Antonio Blanco Torcal | 5733 | 3 | Petición de aclaraciones al grupo proponente |
| Regionalista | Pedro José Hernando García | 5734 | 4 | Alquiler y necesidad de un pacto nacional |
| Popular | Rafael de la Gándara Porres | 5735 | 5 | Importe de la cofinanciación del plan estatal |

## Selección y límites

Se toma el primer turno que la Presidencia concede a cada grupo en el punto 7. De la primera página de ese turno se selecciona un fragmento continuo sobre el problema, la propuesta o su financiación. Los cortes llevan […]. La selección del fragmento es editorial. Se excluyen saludos, interrupciones y réplicas. Cada referencia conserva la página, el expediente y el contexto que necesita el fragmento para leerse por separado.

El campo `profile` identifica una fila del [directorio de CAN04](../diputados/diputados.tsv). El campo `group` transcribe el grupo del turno con el nombre del [catálogo de CAN02](../grupos/lote.json). La atribución se limita a ese debate. No se crea una pertenencia ni se deducen votos o posiciones generales. Como en T12, las citas se cargan sin temas.

## Repetir el contraste

Desde la raíz, ejecuta `node --test scripts/citas-cantabria.test.mjs` para comprobar los perfiles, la cobertura y las referencias. La prueba literal necesita el texto del PDF del punto 7 enlazado arriba. Descárgalo fuera del repositorio y conserva los saltos de página al extraer el texto. Se puede usar Poppler desde Bash.

```bash
pdftotext -layout /tmp/punto-7.pdf /tmp/punto-7.txt
CAN06_DIARIO_TXT=/tmp/punto-7.txt node --test scripts/citas-cantabria.test.mjs
```

La prueba busca la página impresa, la concesión del turno y el encabezado del orador. Comprueba el fragmento dentro de ese turno unificando solo los espacios y saltos de línea. La revisión del sentido exige leer el pasaje completo.

## Carga por el panel

1. Sigue la [importación de Cantabria](../../../../../docs/importacion.md#lotes-del-parlamento-de-cantabria). Contrasta cada ficha oficial y registra la comprobación. Busca la persona por el enlace de su ficha, que termina en `profile`.
2. En «Citas», «Nueva cita», copia `text` y `reference` de la intervención y usa la fecha `statedOn` y la fuente `source` comunes. Si vuelves a abrir el Diario, indica la fecha real de consulta. Comprueba antes que la cita no exista ya.
3. Guarda el borrador. Compara el texto y su referencia en el panel con la página indicada. Una persona debe comprobar la atribución, el contexto y los cortes antes de decidir si lo publica.

En la prueba local con MySQL 8.4 se habilitaron las cuatro fichas solo en la base de pruebas. El panel devolvió cuatro borradores con su fuente, fecha, texto y referencia intactos. Las fichas públicas devolvieron listas de citas vacías y la búsqueda pública devolvió cero resultados. El fichero de datos no modifica por sí solo ninguna instalación.

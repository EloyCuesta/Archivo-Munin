# Archivo Munin · Plan de implementación municipal de Cantabria

Fecha: 9 de diciembre de 2026. Estado: propuesta lista para planificar; ninguna tarea municipal se da por implementada ni publicada.

## Criterio editorial interno · Quién pone las opciones

**Votar no es lo mismo que tener poder.** Para cualquier pregunta, crítica o viñeta, examina quién define qué se puede decidir, quién tiene acceso efectivo a información comprensible, qué margen tiene el voto para cambiar el resultado y quién recibe el beneficio o asume el coste. No confundas una votación formal con influencia efectiva ni des por demostrada la influencia económica o la obediencia a una orden.

- **Antes de escribir:** identifica qué se anunció, qué se podía decidir y qué muestran las fuentes sobre acceso, tiempos, alternativas y efectos. Las lecturas de contraste inspiran preguntas sobre formación de opinión, disciplina y concentración de poder; no prueban intenciones ni sustituyen documentos. No anuncies la corriente editorial ni la bibliografía de trabajo en la pieza.
- **Al redactar:** usa la misma vara para partidos, instituciones e intereses económicos. Separa el hecho comprobado de la interpretación y del chiste. Si falta evidencia, formula una pregunta abierta o explica el límite; no insinúes una acusación como si estuviera demostrada.
- **Al revisar:** identifica la afirmación comprobable, enlaza la fuente con su localizador y etiqueta la ficción como **Sátira**. El blanco es la regla, la contradicción documentada o la traba, no las personas afectadas. Por ejemplo, si las bases dejan escoger entre dos opciones cerradas, el cuervo pregunta «¿Y dónde se vota la pregunta?». Debajo se enlazan las bases.

## Resultado

Dar acceso a los 102 municipios de Cantabria desde una búsqueda y un mapa ilustrado por comarcas. El Parlamento cántabro mantiene su propia entrada y su plan CAN. Congreso (T), Parlamento cántabro (CAN) y municipios (propuesta MUN) tienen ámbitos y progreso independientes. El directorio geográfico completo no equivale a cobertura editorial completa. La primera versión de contenido cubre tres ayuntamientos: Santander, Torrelavega y Cabezón de la Sal como piloto de menor tamaño, sujeto a confirmar que sus fuentes permiten una prueba útil. Si no alcanza, documentar la carencia y proponer sustituto pequeño antes de ampliar; el municipio sigue en el catálogo.

## Plan A · Territorio y experiencia (MUN01–03)

| ID | Entrega y dependencias | Aceptación y límite |
| --- | --- | --- |
| MUN01 | Catálogo de municipios a partir del [INE](https://www.ine.es/dyngs/INEbase/operacion.htm?c=Estadistica_C&cid=1254736177031&idp=1254734710990); sin dependencias de CAN. Guardar código INE como texto, denominación, slug estable, año de referencia y fuente. Documentar la lista con fecha, archivo de origen y método reproducible. | 102 códigos únicos de la provincia 39, recuento contrastado con el [INE](https://www.ine.es/daco/daco42/codmun/cod_num_muni_provincia_ccaa.htm), segunda importación sin duplicados, dato mal formado rechazado. Sin crear cargos o hechos políticos. |
| MUN02 | Versionar una agrupación comarcal editorial y vincular polígonos municipales del [CNIG](https://centrodedescargas.cnig.es/CentroDescargas/limites-municipales-provinciales-autonomicos). Depende de MUN01. Contrastar la agrupación con fuentes y documentar qué criterio se usa y qué límites son ilustrativos. Como opción geográfica consultable, verificar la [capa de municipios del Gobierno de Cantabria](https://services-eu1.arcgis.com/nA3ZoO5T3PsqLUnE/arcgis/rest/services/L%C3%ADmites_Administrativos_%28vista_p%C3%BAblica%29/FeatureServer/3). | Cada municipio tiene una agrupación o un estado explícito de revisión mientras quede una duda; antes de publicar el mapa, resolver o explicar los casos. Validar unión por código, geometrías, procedencia y atribución. No presentar el mapa como división administrativa oficial ni una comarca editorial como órgano político; la [Ley de Comarcas](https://www.boe.es/buscar/act.php?id=BOE-A-1999-11981) distingue la constitución legal de una comarca de una agrupación para navegar. |
| MUN03 | Directorio, mapa y ficha inicial. Depende de MUN01 y MUN02. Proponer rutas independientes para el directorio, la ficha municipal y la sección parlamentaria. Aplicar la skill de tebeo cuando sus cambios estén disponibles y aprobados; no bloquear el catálogo por la ilustración. | Entrada «Mi municipio», búsqueda insensible a tildes y lista navegable por teclado sin usar el mapa. Desde móvil se llega a una ficha con estado de cobertura, fecha y fuente. Municipio inexistente: 404. Temas sin cobertura no aparecen como cero. No sustituir el sitio entero ni tocar las rutas CAN existentes. |

## Plan B · Transparencia municipal (MUN04–09)

| ID | Entrega y dependencias | Aceptación y límite |
| --- | --- | --- |
| MUN04 | Inventario de fuentes de los tres pilotos: corporación, actas, vídeo, transparencia, sede y boletín; puede investigarse en paralelo con MUN01. | Una referencia verificable por clase disponible, fecha de consulta, periodicidad si consta, formato y lagunas. Confirmar piloto pequeño. No prometer API o voto nominal por la mera existencia de una web. |
| MUN05 | Quién gobierna: ayuntamiento, corporación y mandatos con alcaldía, concejalías, cargos, grupo y periodo; reutilizar el modelo institucional tras revisar las fronteras de T04. Depende de MUN01 y MUN04. | Prueba de cambio de cargo o grupo sin alterar el histórico; tres corporaciones referenciadas o hueco justificado. No confundir ayuntamiento, municipio, grupo local y partido. |
| MUN06 | Plenos, puntos y acuerdos: asociar fecha, órgano y texto al identificador local o referencia reproducible; resultados de pleno, grupo o persona solo según la fuente. Depende de MUN04 y MUN05. | Un caso nominal si existe y uno con mero recuento. El segundo no crea votos personales; «sin desglose nominal» no equivale a ausencia o abstención. La propuesta y el acuerdo final se distinguen. |
| MUN07 | Retribuciones, asistencias y gasto: separar cuantía aprobada, ingreso declarado y pago acreditado; para presupuestos, separar aprobado de ejecutado. Depende de MUN04 y MUN05; reutilizar modelo económico existente cuando esté listo. | Dos importes con concepto, periodo, unidad, entidad, fuente y tipo comprobados; no sumar conceptos incompatibles. Un dato no encontrado no es cero. No publicar datos personales innecesarios. |
| MUN08 | Intervenciones y recorrido de una decisión. Depende de MUN06 y reutiliza el flujo editorial de citas. Empieza con un expediente que encadene propuesta, votación y resultado; ejecución solo si hay constancia posterior. | Cada afirmación abre su acta, PDF o minuto del vídeo. Se distingue qué dijo una persona de lo que votó o hizo el pleno. Una viñeta opcional y etiquetada como sátira no sustituye al hecho. |
| MUN09 | Cierre del piloto. Depende de MUN03, MUN05–08. Documentar las diferencias entre ayuntamientos y las lagunas por tipo. | En preproducción, navegación por mapa y lista, móvil y teclado; dos recorridos con fuente y al menos un hueco representado correctamente. Medir cobertura por municipio y por tipo, no solo número de páginas. No publicar en producción sin autorización. |

## Plan C · Actualizaciones y mantenimiento (MUN10–12)

- **MUN10 · Conectores incrementales** (depende de MUN04 y del patrón de simulación y revisión de lotes de T11 cuando esté disponible). Preferir API oficial documentada; después exportación, RSS oficial como aviso, HTML/PDF o recopilación manual. Primero probar un origen de principio a fin. Conservar puntero de última lectura y una ventana de solape para correcciones tardías, validar esquema y deduplicar por entidad, ámbito e ID. Guardar el dato, su enlace, fecha de consulta, localizador y huella cuando proceda; no duplicar PDFs por defecto. Si falla la fuente se conserva lo ya publicado y se señala el fallo. Aceptación: repetición sin duplicados, cambio detectado sin sobrescritura, simulación sin escritura pública, fuente caída no vacía la ficha.
- **MUN11 · Correcciones y evidencia** (depende de MUN09 y MUN10; coordinar con T21). Detectar enlaces rotos, sustituciones, documentos retirados y conflictos. Las novedades entran como borrador; no publicar automáticamente citas de OCR, transcripción, resúmenes ni supuestos votos. Aceptación: una corrección controlada se refleja en ficha y búsqueda, con trazabilidad privada.
- **MUN12 · Extensión por comarcas** (depende de MUN11). Ampliar una comarca cada vez según disponibilidad y mantenimiento. Fijar primero un mínimo por ficha, una periodicidad y una estimación del coste de mantenerla. Aceptación: cerrar un lote comarcal con metodología, revisión de fuentes y cobertura visible antes de abrir otro. Mantener fuera las juntas vecinales y mancomunidades como organismos hasta que tengan su propio alcance.

## Fuentes de partida del piloto

- Santander: [portal municipal de plenos y videoactas](https://plenos.santander.es/plenos.php).
- Torrelavega: [actas y emisiones del pleno](https://torrelavega.es/ayuntamiento/actas-y-emisiones-del-pleno-del-ayuntamiento-de-torrelavega/) y [retribuciones](https://torrelavega.es/transparencia/institucional/altos-cargos/retribuciones/). Hay material antiguo en esos índices: verificar fecha y localizar sede actual antes de publicar.
- Cabezón de la Sal: [Archivo Municipal](https://www.cabezondelasal.net/informacion-municipal-2/archivo-municipal/). Confirma la existencia del fondo, no que las actas recientes ni las retribuciones estén accesibles en línea.

Registrar por fixture: institución, periodo, ID de origen, URL, localizador y fecha de consulta. Si falta un dato, distinguir **pendiente de revisión**, **no localizado tras la búsqueda** y **publicado sin el detalle solicitado**. La base de datos no alimenta un campo numérico con esos textos.

## Secuencia de trabajo para Claude Desktop y Codex Desktop

1. **Claude construye MUN01** en una rama propia y solo tras presentar el plan y recibir la orden de implementar. Entrega catálogo reproducible, prueba de identidad por código y evidencia del recuento. No añadas un prefijo al script del roadmap ni alteres los JSON de los dos planes mientras la integración de MUN sea una decisión pendiente.
2. **Codex investiga MUN04 y prepara MUN02** en otra copia y sin editar la rama de Claude. Entrega matriz de fuentes, casos comarcales en duda y una propuesta de unión código–geometría. Compartir hallazgos mediante una nota o diff, no mediante escrituras simultáneas.
3. Tras aprobar el catálogo y el criterio de agrupación, implementar MUN02–03 y después los tres pilotos. Priorizar una decisión trazable antes de extender automatizaciones o sumar más ayuntamientos. Cerrar cada tarea solo con la aceptación comprobada. Mantener la beta del Congreso y el plan parlamentario CAN intactos.

### Primer mensaje para pegar en Claude Code

> Planifica MUN01 en solo lectura. Lee AGENTS.md y este plan. Verifica qué archivo oficial del INE permite obtener el catálogo completo de Cantabria, cómo identificar sus columnas y qué prueba reproducible confirmará los 102 códigos únicos. Compara dos opciones de integración con el repositorio y recomienda la mínima. Devuelve entregable, exclusiones, hasta tres pasos y prueba de aceptación. No edites nada, no ejecutes start/complete y no implementes MUN02 todavía.

### Primer mensaje para pegar en Codex

> Investiga MUN04 en solo lectura. Para Santander, Torrelavega y Cabezón de la Sal devuelve las URLs oficiales verificadas de corporación, actas, vídeo, retribución y presupuesto, el periodo que cubre cada fuente y qué ofrece por API, exportación, RSS, HTML, PDF o vídeo. No infieras voto nominal ni publicación actual si no hay documento. Propón un expediente para probar el recorrido completo y, solo si el piloto pequeño no ofrece un mínimo verificable, un sustituto razonado. No modifiques la rama de Claude.

Fuera del primer lanzamiento: publicación automática, ranking de transparencia sin metodología, OCR masivo, cruces de datos personales, cubrir de golpe todos los ayuntamientos y migrar lo ya construido para el Congreso o el Parlamento cántabro.

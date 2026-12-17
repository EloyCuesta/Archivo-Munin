# Glosario

Los términos del dominio, qué significan aquí y cómo se llaman en el código. Si un término cambia, se cambia aquí primero.

| Término | Qué es en Archivo Munin | En el código |
| --- | --- | --- |
| Flujo económico | Entrada o transferencia documentada con origen y receptor según la fuente. La naturaleza distingue lo declarado, concedido y pagado. | Alcance previsto |
| Vínculo público | Cargo, encuentro u otra relación documentada y pertinente a la actividad pública. Por sí solo no acredita una operación económica. | Alcance previsto |
| Cobertura | Qué sujetos, periodos y tipos de información están publicados en un ámbito y qué límites tienen. | Distinta del avance del roadmap |
| Partido | Organización política que concurre a elecciones con sus siglas | `Party`, tabla `parties` |
| Coalición | Unión de partidos para concurrir juntos; no es un partido ni un grupo | No se modela: si es la formación electoral de un cargo, se guarda tal cual en él (D-26) |
| Formación electoral | La candidatura por la que una persona obtuvo el cargo, tal como figura en la fuente: un partido, una federación o una coalición. No es una pertenencia a un partido | `Position.ElectoralList` |
| Grupo parlamentario | Agrupación de diputados dentro de una cámara; puede reunir a varios partidos y cambia por legislatura | `ParliamentaryGroup`, tabla `parliamentary_groups` |
| Partido de la lista de un grupo | El partido por cuya lista se eligieron los miembros de un grupo, según la fuente que publica su constitución. No es una afiliación ni une grupos de cámaras distintas | `ParliamentaryGroupParty`, tabla `parliamentary_group_parties` |
| Persona | Alguien con un cargo público que la web documenta | `Person`, tabla `people` |
| Cargo | Puesto que ocupa una persona en una institución durante un periodo (por ejemplo, diputada en la XV legislatura) | `Position`, tabla `positions` |
| Institución | Órgano donde se ejerce el cargo: el Congreso o un parlamento autonómico, como el Parlamento de Cantabria | `Institution`, tabla `institutions` |
| Ámbito | Si una institución es estatal o autonómica; la autonómica lleva su territorio, la comunidad autónoma | `Institution.Scope` y `Institution.Territory` |
| Legislatura | Periodo entre dos elecciones de una cámara | `Legislature`, tabla `legislatures` |
| Condición plena | La condición de diputado que adquiere quien fue proclamado electo al cumplir los tres requisitos del artículo 20 del Reglamento del Congreso: presentar la credencial, presentar la declaración de actividades y prometer o jurar acatar la Constitución. Su fecha es el inicio del cargo de un diputado importado | `Position.StartsOn` |
| Identificador de la institución | El que da la institución a un cargo. En el Congreso, el `codParlamentario` del diputado en una legislatura, que forma la dirección de su ficha; en el Parlamento de Cantabria, el final del enlace de su ficha (`11l-iglesias-iglesias-mario`) | `Position.ExternalId` |
| Lote de importación | Los ficheros oficiales que se importan juntos, con un `lote.json` que dice de dónde sale cada uno y cuándo se descargó | `importar-diputados`, `api/ArchivoMunin.Api/Import/` |
| Vista previa | El primer paso de una importación: compara cada fila de un lote con la base y la clasifica (alta, coincidencia, conflicto, retenida o rechazada) sin cambiar nada más que el registro de importaciones. Solo se aplica lo que se revisó en ella (D-27) | `importar-diputados vista-previa`, `ImportAction.Preview` |
| Conflicto | Fila de un lote ya importada en la que la base dice otra cosa: por un cambio oficial entre dos lotes o por un cambio en el panel. El importador no la toca, y sale en cada vista previa mientras no coincidan | `ImportOutcome.Conflict` |
| Fila retenida | Fila de un lote cuyo nombre ya tiene alguien de la base u otra fila nueva del lote. No se importa hasta que alguien decide si es la misma persona u otra: el archivo no empareja personas solo por el nombre | `ImportOutcome.Held`, `importar-diputados decidir` |
| Registro de importaciones | Cada vista previa, decisión, aplicación y comprobación del importador, también la que no hizo nada, con lo que pasó con cada fila. Es el registro de lo que cambian las importaciones, que no pasan por el historial de cambios del panel | Tablas `import_runs` e `import_run_items` |
| Comprobación de la ficha | El registro de que alguien abrió la ficha oficial de un cargo importado y la comparó con lo importado. Hace falta para publicar a la persona (D-27) | `Position.CheckedOn`, `importar-diputados comprobar` |
| Pertenencia | Relación de una persona con un partido o grupo en un intervalo de fechas, tal como consta en la fuente oficial del cargo (no la afiliación privada); una persona puede tener varias a lo largo del tiempo | `Membership`, tabla `memberships` |
| Periodo | Intervalo de fechas en que algo es cierto (un cargo, una pertenencia, un importe). Una fecha que no consta queda vacía | `StartsOn` y `EndsOn` |
| Municipio | Entidad local territorial tal como la inscribe el Registro de Entidades Locales y la codifica el INE. Es territorio: no es el ayuntamiento, la corporación ni un cargo (D-29) | `Municipality`, tabla `municipalities` |
| Código INE | El código de cinco cifras de un municipio: dos de la provincia y tres del municipio («39075», Santander). Se guarda como texto; el dígito de control solo se comprueba | `Municipality.IneCode` |
| Comarca editorial | Grupo de municipios que el archivo usa para navegar. No es una comarca constituida por ley ni un órgano político; cada municipio tiene una o queda pendiente de revisión (D-30) | `datos/cantabria/comarcas/`, `comarca_id` |
| Territorio sin municipio | Superficie que no pertenece a ningún término municipal, como la Comunidad de Campoo y Cabuérniga. Tiene polígono, pero no código INE ni comarca (D-30) | `tipo: territorio_sin_municipio` |
| Fuente | Documento original del que sale un dato, con su URL | `Source`, tabla `sources` |
| Referencia | Lugar exacto dentro de la fuente: página, minuto o sección (en un nombre, el número de inscripción o la ficha) | `Statement.Reference`, `Position.Reference`, `Membership.Reference`, `Person.Reference`, `Party.Reference` |
| Fecha del hecho | Cuándo ocurrió lo que se documenta; en un cargo o una pertenencia, su periodo | `Statement.StatedOn`; `StartsOn` y `EndsOn` |
| Fecha de consulta | Cuándo se abrió la fuente para comprobarlo. En un diputado importado, es el día del lote hasta que se registra la comprobación de su ficha (`docs/fuentes-y-evidencias.md`, «Cargos y pertenencias») | `Source.AccessedOn` |
| Fecha de actualización | La última actualización de los datos según quien los publica, si la da; no es la fecha del documento ni la de consulta. En lo importado del Congreso, la de los ficheros abiertos de los que sale, que su aviso legal pide mencionar. La web la muestra como «datos actualizados el …» (D-28) | `Source.LastUpdatedOn` |
| Perfil piloto | Cada una de las 13 personas con que empieza la beta: los portavoces de los grupos de la XV del Congreso, con la regla de `docs/fuentes-y-evidencias.md`, «Perfiles y citas del piloto» (D-28) | — |
| Evidencia | Cualquier dato verificable que respalda algo: una declaración, un voto, un programa | — |
| Declaración | Una cita literal de una persona, con fecha y fuente. No confundir con la declaración de bienes | `Statement`, tabla `statements` |
| Intervención | Turno de palabra en una sesión, registrado en el Diario de Sesiones; de ahí salen las citas | — |
| Votación nominal | Votación en la que consta el voto de cada persona: a favor, en contra, abstención o ausencia | `Voting` e `IndividualVote` (T13) |
| Programa | Documento oficial de un partido con sus propuestas; es evidencia del partido, no de una persona | `Policy` y `PolicyRevision` (T14) |
| Posición por tema | Resumen editorial de lo que dice o vota alguien sobre un tema, siempre enlazado a sus evidencias | `Policy` y `PolicyRevision` (T14) |
| Tema | Etiqueta temática de una evidencia: vivienda, sanidad, impuestos… Es una clasificación del archivo, no un dato de la fuente ni una posición por tema. Hoy la llevan las declaraciones | `Topic`, tablas `topics` y `statement_topics` |
| Concepto económico | Retribución, dieta o indemnización, con importe, moneda, periodo y alcance | `EconomicConcept`, tabla `economic_concepts` |
| Baremo | Cuantía que corresponde a un cargo según la norma, no a una persona concreta | `AmountNature.Scale` |
| Cifra declarada | Importe que declara la propia persona | `AmountNature.Declared` |
| Pago documentado | Importe que consta pagado en un documento | `AmountNature.Paid` |
| Declaración de bienes | Documento fechado en que una persona declara su patrimonio, por categorías. Cada documento es una fila; una persona tiene una por fecha (D-41) | `AssetDeclaration`, tabla `asset_declarations` |
| Patrimonio declarado | Lo que una persona declara en una declaración de bienes concreta, con su fecha. No es su patrimonio actual ni se deduce de otras fuentes, como el catastro | `AssetDeclarationItem`, tabla `asset_declaration_items` |
| Partida | Cada línea de una declaración de bienes: su apartado (inmuebles, depósitos, valores, vehículos, deudas u otros), el derecho y el porcentaje que se declaran y su valor | `AssetDeclarationItem` |
| Valor informado | La cifra que da la fuente para una partida, con su moneda. Puede ser 0 si la fuente dice 0 | `AssetValueStatus.Reported` |
| Valor no consta | La fuente no da cifra para una partida. Se guarda sin valor ni moneda, nunca como 0 | `AssetValueStatus.NotStated` |
| Borrador | Dato en preparación, invisible en la web | `StatementStatus.Draft` en las declaraciones; `PublicationStatus.Draft` en personas y partidos |
| Publicado | Dato revisado y con fuente, visible en la web | `StatementStatus.Published`; `PublicationStatus.Published` |
| Retirado | Dato que deja de mostrarse en la web, con un motivo y sin vuelta atrás, y se queda en el panel con su historial. Por ahora, solo las declaraciones (D-25) | `StatementStatus.Retired` |
| Corrección | Cambio que hace el archivo en algo ya publicado, con un motivo que queda en el historial. En la web, una declaración corregida lleva la fecha de su última corrección. No es una rectificación | `RevisionAction.Corrected` |
| Historial de cambios | Lo que el panel registra de cada cambio en una declaración, una persona o un partido: la cuenta, cuándo, qué campos cambiaron y su valor antes y después, y el motivo. Solo se ve en el panel | `Revision`, tabla `revisions` |
| Rectificación | Petición externa para corregir o retirar un dato publicado, con el enlace «Solicitar rectificación». Se tramita en el panel: recibida, en revisión, aceptada o rechazada, con una nota editorial. Si se acepta, el cambio es una corrección o una retirada que queda enlazada a la solicitud. Su texto y su contacto no se publican (D-43) | `RectificationRequest`, tabla `rectification_requests` |
| Demo | Dato ficticio de demostración, marcado y visible como tal | `IsDemo` |
| Slug | Identificador estable de una persona, un partido o un tema en su URL pública. El de una persona o un partido se propone a partir de su nombre al crearlo, se puede cambiar mientras es borrador y queda fijo desde que se publica. En el panel se llama «enlace» | `Slug` |
| Panel | La parte privada de la web donde se crean, revisan, publican, corrigen y retiran datos. Desde T08, personas y partidos; desde T09, las declaraciones (en el panel, «citas») | `web/app/panel/` |
| Cuenta interna | La de una persona del equipo que entra en el panel. No es un dato publicable | `Account`, tabla `accounts`; se crea con `crear-cuenta` |
| Sesión | El acceso abierto al entrar en el panel: dura 8 horas o hasta que se cierra | `AccountSession`, tabla `account_sessions`; cookie `munin_sesion` |
| Roadmap | La vista con el avance de un plan: `/roadmap` para las 25 tareas de la beta y `/roadmap/cantabria` para las 12 del piloto de Cantabria | `web/app/roadmap/` |
| Piloto de Cantabria | La ampliación de la web al Parlamento de Cantabria, con su propio plan (`Calendario_Cantabria.md`) y su propio roadmap | Tareas CANXX |

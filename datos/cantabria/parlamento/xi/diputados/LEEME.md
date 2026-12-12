# Parlamento de Cantabria, diputados de la XI legislatura

El lote con el que `importar-diputados` importa las entradas del directorio de la XI legislatura del Parlamento de Cantabria (CAN04, D-34 en `docs/decisiones.md`). El formato y los pasos están en [la importación](../../../../../docs/importacion.md#lotes-del-parlamento-de-cantabria). La institución y la legislatura se registran antes, con el lote de la carpeta de arriba.

## Fuente

| Dato | Valor |
| --- | --- |
| Directorio | [XI Legislatura](https://parlamento-cantabria.es/actividad/legislaturas/xi-legislatura), pestaña «Diputados», del Parlamento de Cantabria |
| Fichas | Una por entrada: `https://parlamento-cantabria.es/informacion-general/composicion/` y el enlace de la columna `perfil` |
| Contraste | [Dossier «Diputados y Mesas por Legislaturas»](https://parlamento-cantabria.es/sites/default/files/5.%20Diputados%20y%20Mesas%20por%20Legislaturas_0.pdf#page=35), p. 35, del Servicio de Biblioteca, Documentación y Archivo (Last-Modified: 16 nov 2026) |
| Consulta | 9 de diciembre de 2026 |
| Fecha de publicación o actualización | Ni el directorio ni las fichas dan ninguna |

## Método

La web solo da HTML. La relación se sacó así el 9 de diciembre de 2026, y se puede repetir igual:

1. Abrir el directorio y sus páginas `?page=0`, `?page=1` y `?page=2`. La pestaña «Diputados» dice «Mostrando 1 - 15 de 43» y la última, «Mostrando 31 - 43 de 43». Esas 43 entradas son el alcance.
2. Por cada fila de la tabla «Nombre / Partido político», anotar el final del enlace (`perfil`), la página (`pagina`) y el nombre tal como se escribe (`nombre_directorio`). El enlace no siempre empieza por `11l-`: los de José Luis Blanco Fomperosa y Roberto Media Sainz son `blanco-fomperosa-jose-luis` y `media-sainz-roberto`.
3. Abrir cada ficha, pestaña «Cargos». Si hay una fila «Pleno del Parlamento de Cantabria», anotar su «Fecha de alta» (`alta_pleno`) y el rol que da («Diputado», «Diputada»). Se usa la fecha del atributo `datetime` de la fila, que coincide con la escrita.
4. Si no la hay, dejar `alta_pleno` vacío y tomar el cargo de lo que sí da la ficha: la credencial o el escrito de renuncia de la pestaña «Expedientes», o las filas «Diputada» sin órgano. Si la ficha no da ninguno, del dossier. `referencia` dice de dónde sale y que no hay alta en el Pleno, con la nota del dossier como contraste.
5. Comprobar que el título de cada ficha es «`nombre_directorio` | Parlamento de Cantabria»: es el título de la fuente que se guarda.

No se usó un rastreador: 3 páginas y 43 fichas, una vez.

## Alcance

- 43 entradas, todas importadas. 34 tienen alta en el Pleno en su ficha, entre ellas los sustitutos.
- 9 no la tienen. Entran sin inicio ni fin, así que el filtro por fecha no las cuenta en ninguna fecha (D-18, D-34):
  - Noelia Cobo Pérez, Eugenia Gómez de Diego, Tamara González Sanz, Gema Igual Ortiz, Francisco Javier López Marcano, Roberto Media Sainz, María Jesús Susinos Tarrero y María Isabel Urrutia de los Mozos. Sus fichas no tienen fila del Pleno; siete dan en «Expedientes» un escrito de renuncia, y la de Francisco Javier López Marcano, ninguno en su primera página. En la pestaña «Cargos», Roberto Media Sainz y Tamara González Sanz figuran como consejeros. El dossier da a otra persona como sustituta de cada una en las notas 139 a 146 de la p. 35.
  - Ana Obregón Abascal, cuya ficha da dos filas «Diputada», con altas el 10 y el 20 de abril de 2026, sin nombre de órgano. El dossier la incluye en la relación de la XI, nota 143: sustituye a Francisco Javier López Marcano, BOPCA nº 320, 16/04/2026. Que no tenga alta en el Pleno en el lote no dice que haya dejado el escaño.
- El lote del directorio deja fuera las bajas y las sustituciones.

## Contraste de tres fichas

| Persona | Directorio y ficha | Dossier, p. 35 | En el lote |
| --- | --- | --- | --- |
| Mario Iglesias Iglesias | Página 1. «Pleno del Parlamento de Cantabria», alta el 28 de mayo de 2023, «Diputado» | En la relación de diputados, sin nota | Diputado desde el 28/05/2023 |
| Gema Igual Ortiz | Página 1. Sin fila del Pleno; en «Expedientes», la credencial de Diputada (11L/8103-0020) y el escrito de renuncia del 3 de noviembre de 2026 (11L/8400-0013) | Nota 142: renuncia al acta en el BOPCA nº 388, de 5 de noviembre de 2026 | Diputada, sin fechas |
| José Luis Blanco Fomperosa | Página 0, enlace sin `11l-`. Pleno, alta el 9 de noviembre de 2026, «Diputado»; Grupo Popular, alta el 10 de noviembre | Nota 142: sustituye a Gema Igual Ortiz «en BOPC nº 392», de 16 de noviembre de 2026 | Diputado desde el 09/11/2026 |

El alta en el Pleno (9 nov) y la publicación en el BOPCA (16 nov) de José Luis Blanco Fomperosa son fechas distintas. Se guarda la de la ficha. El [registro de CAN05](../sustituciones/11l-8400-0014.json) recoge también el alta en el grupo el 10 nov. La fecha efectiva de baja de Gema Igual queda sin determinar.

## Lo que no se toma

- **Grupo.** La ficha da una sola alta por fila en el grupo, que no siempre es la de entrada: Mario Iglesias figura en el Grupo Socialista desde el 1 de abril de 2025, como portavoz, y Pablo Zuloaga Martínez desde la misma fecha. Cristóbal Palacio Ruiz figura como «Diputado no adscrito» desde el 8 de noviembre de 2024.
- **Partido y lista.** La columna «Partido político» del directorio solo da un logotipo enlazado, y la lista electoral solo consta en los expedientes, paginados.
- **Comisiones, Mesa y otros órganos** de la pestaña «Cargos», la biografía, la foto, el contacto, los expedientes y la asistencia.
- **Inicio de la legislatura.** Las fichas dan el 28 de mayo de 2023, día de las elecciones; la legislatura empieza el 29, como se registró (D-31). El dossier da «de 22 de junio de 2023». Cada fecha se guarda como la da su fuente.
- **Un nombre distinto.** El directorio escribe «Salmón Calva, Eva» y el dossier, «Eva Salmón Cava». Se sigue la ficha.

## Reutilización

El lote solo recoge hechos públicos de la web del Parlamento: nombres, cargos, fechas y la dirección de cada ficha. No copia fotos, biografías ni textos. Cada dato se cita con su ficha.

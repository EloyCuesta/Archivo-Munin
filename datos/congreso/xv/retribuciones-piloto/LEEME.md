# Retribuciones, dietas e indemnizaciones del piloto de la XV legislatura

Es la muestra de conceptos económicos de la beta, preparada en T18 (D-40 en `docs/decisiones.md`). Todos los conceptos son **baremos**, es decir, lo que corresponde a un cargo según la norma. Salen de la página del Congreso que publica el régimen económico de los diputados. El Congreso no publica cifras declaradas ni pagos por persona, así que la muestra no contiene ninguno. Las reglas de presentación están en [fuentes y evidencias](../../../../docs/fuentes-y-evidencias.md#datos-económicos).

| Fichero | Contenido |
| --- | --- |
| `conceptos.json` | La fuente y cada concepto con su naturaleza, el cargo según la norma, el importe, la moneda, la unidad, la vigencia y la referencia dentro de la página |

## Fuente

[Régimen económico y ayudas de los miembros de la Cámara](https://www.congreso.es/es/cem/regecodip), Congreso de los Diputados. La página dice «Información actualizada el 1 de diciembre de 2026», que se registra como fecha de publicación. Se consultó el 17 de diciembre de 2026. La página no enlaza el acuerdo de la Mesa que fija los importes de 2026: cita el art. 71.4 de la Constitución, los arts. 8 y 28 del Reglamento del Congreso y el art. 17.2 b) de la Ley 35/2006.

## Regla de selección

Es la misma para todos los perfiles del piloto (13 portavoces y portavoces adjuntos, `../citas-piloto/LEEME.md`):

1. **Cargos.** Se incluyen los conceptos que corresponden a cualquier diputado y los complementos de los dos cargos que tienen los perfiles del piloto, Portavoz y Portavoz adjunto. Los complementos de la Mesa y de las comisiones no se cargan (véase «Fuera de la muestra»).
2. **Una fila por concepto y cargo.** Se conserva el nombre que usa la página. Cuando la página da cifras distintas según el lugar de elección, como en la indemnización, cada cifra va en su propia fila con el cargo que la distingue.
3. **Unidad y vigencia.** Se toman tal como las da la página. Si la página no da el año, las fechas quedan vacías, sin suponer ninguno.
4. **Sin cuantía.** Si la página describe un concepto sin cifra, se registra con el importe vacío. La web lo muestra como «Sin dato publicado».

## Muestra

| Concepto | Cargo según la norma | Importe | Unidad | Vigencia |
| --- | --- | --- | --- | --- |
| Asignación constitucional | Diputado | 3.366,99 € | mensual | año 2026 |
| Gastos de representación | Portavoz | 2.087,08 € | mensual | año 2026 |
| Gastos de libre disposición | Portavoz | 1.110,33 € | mensual | año 2026 |
| Gastos de representación | Portavoz adjunto | 1.704,48 € | mensual | año 2026 |
| Gastos de libre disposición | Portavoz adjunto | 792,57 € | mensual | año 2026 |
| Indemnización | Diputado elegido por una circunscripción distinta de Madrid | 2.162,85 € | mensual | no consta |
| Indemnización | Diputado elegido por Madrid | 1.032,38 € | mensual | no consta |
| Dieta por viaje oficial al extranjero | Diputado | 150,00 € | diaria | desde el 1 ene 2006 |
| Dieta por viaje oficial en territorio nacional | Diputado | 120,00 € | diaria | desde el 1 ene 2006 |
| Uso del automóvil propio para acudir a la Cámara | Diputado | 0,26 € | por kilómetro | no consta |
| Transporte público (billete abonado a la empresa transportista) | Diputado | Sin dato publicado | — | no consta |

La muestra incluye cuatro tipos de unidad (mensual, diaria, por kilómetro y sin cuantía) y dos periodos con fecha (el año 2026 y desde 2006). Cada fila se presenta por separado y nunca se suman. Las retribuciones están sujetas a retención según la página, y la indemnización está exenta. Esa diferencia aparece en la referencia de cada fila.

## Lo que no está publicado

- **Lo que cobra cada diputado.** La página publica baremos por cargo, sin pagos por persona. Ningún perfil del piloto tiene una cifra declarada ni un pago documentado, y su ficha lo indica («Aún no hay cifras declaradas ni pagos documentados publicados de esta persona»).
- **Gastos de viaje reales.** El Congreso paga el billete a la empresa transportista y la página no da la cuantía por persona.
- **Dietas cobradas.** Solo se pagan en viajes oficiales autorizados por la Mesa, y la página no indica cuántos días ni a quién.
- **Diputación Permanente.** Tras la disolución, sus miembros cobran «un complemento equivalente a la totalidad» de lo que percibían, según la página, que no da la cifra. No se registra porque depende de cada persona y no es un baremo con cuantía.
- **Año de vigencia** de la indemnización y del kilometraje. Las fechas quedan vacías.

## Fuera de la muestra

- **Complementos de la Mesa y de las comisiones** (Presidente, Vicepresidentes, Secretarios, presidencias, vicepresidencias, secretarías y portavocías de comisión). Están publicados, pero ningún perfil del piloto tiene esos cargos según su puesto en la Junta de Portavoces.
- **Tarjeta de taxi** («límite anual de 3000 euros»). Es un tope de gasto, no un importe que corresponda al cargo. Registrarla como baremo anual la haría pasar por una cantidad cobrada.
- **Subvención a los grupos parlamentarios** (30.346,72 € al mes por grupo y 1.746,16 € al mes por diputado). Es dinero que recibe el grupo, no la persona. Tampoco está decidido cómo se registra un importe de un grupo o de una institución sin desglose por persona (D-38, «Pendiente»).
- **Personal de confianza, comunicaciones y despacho.** Son medios materiales, sin cuantía.

## Discrepancias en el propio Congreso

La página de [consultas más frecuentes](https://www.congreso.es/es/cem/faqs), que no tiene fecha, da otras cifras: una indemnización de 935,37 € al mes para los elegidos por Madrid y de 1.959,62 € para los demás, y 0,25 € por kilómetro con el automóvil propio. Se usan las cifras de la página de régimen económico porque está fechada (1 dic 2026) y la propia FAQ remite a ella para las cuantías. Antes de publicar, la persona que revise el lote vuelve a abrir la página.

## Cómo se comprobó

El 17 de diciembre de 2026, Claude leyó las dos páginas con el lector web (HTTP 200). La descarga directa desde la terminal devolvió 403, así que esta copia no conserva el HTML. Cada importe, unidad y vigencia de `conceptos.json` se copió literalmente del informe de esa lectura, junto con el apartado de la página. Los conceptos se cargan como borradores en el panel (`/panel/conceptos`), uno por fila, y una persona los publica después de comprobarlos en la página.

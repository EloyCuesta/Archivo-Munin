# Declaraciones de bienes del piloto (XV legislatura)

Cuatro declaraciones de bienes oficiales del Congreso, revisadas a mano para T20 (D-42). `lote.json` las carga como borradores con `cargar-bienes`, y una persona las publica en el panel tras compararlas con el documento. Los PDF no se copian aquí: cada fila enlaza al oficial.

## Regla de selección

La última declaración publicada del portavoz principal de cada uno de los cuatro grupos con más escaños, entre los perfiles del piloto (T12, D-28): PP, PSOE, VOX y SUMAR. Es una muestra para probar el modelo, no una recopilación.

## Cómo se ha revisado

- **Quién y cuándo.** Claude, el 17 dic 2026. Abrió cada PDF desde la ficha del diputado en congreso.es y leyó sus cinco páginas, que son imágenes escaneadas. No hubo OCR: la transcripción es manual y la persona responsable debe compararla con el documento antes de publicar.
- **Qué se recoge.** La fecha del registro («C.DIP … DD/MM/AAAA»), el motivo marcado en la página 5, el número de registro («BIENES: n») y, de cada línea declarada, la categoría, el derecho, el porcentaje y el valor si el formulario lo da. La referencia de cada partida dice la página, el apartado y la fila.
- **Qué no se recoge, en ningún documento.**
  - Las rentas y la cuota del IRPF de la página 1: el modelo de T19 no las tiene, y su naturaleza queda pendiente (D-42).
  - El estado civil y el régimen económico del matrimonio.
  - La situación o provincia de los inmuebles, su clase (piso, vivienda), la fecha y el título de adquisición. La situación puede identificar una vivienda.
  - La marca y el modelo de los vehículos. El formulario ya pide no indicar la matrícula.
  - El nombre de los bancos, las sociedades y los acreedores.
  - En las deudas, el importe concedido: solo se recoge el saldo pendiente, que es lo que se debe en la fecha.
  - Los apartados que la persona deja vacíos: el modelo no registra «no declara nada» (D-42).
- **Valores.** Los inmuebles y los vehículos no tienen valor en el formulario: figuran como «no consta», nunca 0. No se suma nada.
- **Motivo.** «Toma de posesión» se guarda como inicio. «Otra causa» se guarda sin motivo, y la web lo dice como «otra causa o sin indicar en el documento».

## Documento por documento

| Persona | Documento | Fecha | Lo registrado | Lo omitido y por qué |
| --- | --- | --- | --- | --- |
| Ester Muñoz de la Iglesia (PP, cod. 28) | [PDF del Congreso](https://www.congreso.es/docbienes/leg15/000333/000333_001_e_0091694_20251203.pdf), bienes n.º 525 | 3 dic 2025, «Otra causa» | 1 inmueble urbano en pleno dominio al 100 %, sin valor; 1 depósito de 29.747 €; 1 préstamo con un saldo pendiente de 44.273 € | Rentas e IRPF; situación y clase del inmueble; banco y acreedor; importe concedido del préstamo. Una línea de otros bienes declara una renta mensual de alquiler: es una renta, no el valor de un bien. La observación «En todo lo no declarado me remito a la declaración anterior» no se registra: la web avisa de que un documento puede remitir a otro |
| Patxi López Álvarez (PSOE, cod. 120) | [PDF del Congreso](https://www.congreso.es/docbienes/leg15/000344/000344_001_e_0123135_20260724.pdf), bienes n.º 548 | 24 jul 2026 (firmada el 23 jul), «Otra causa» | 3 inmuebles urbanos sin valor: dos como «otro derecho» (gananciales) y uno en pleno dominio (herencia); 3 depósitos (116.816 €, 68.274 € y 87.676 €); 3 participaciones (100.967 €, 5247 € y 1060 €); 2 vehículos sin valor; 1 préstamo con un saldo pendiente de 61.912 € | Rentas e IRPF; régimen matrimonial; situación, clase, fecha y título de los inmuebles; entidades y sociedades; marca y modelo de los vehículos; acreedor e importe concedido |
| María José Rodríguez de Millán Parro (VOX, cod. 344) | [PDF del Congreso](https://www.congreso.es/docbienes/leg15/000337/000337_000_e_0001408_20230816.pdf), bienes n.º 341 | 16 ago 2023, toma de posesión | 1 depósito de 462,07 € | Rentas e IRPF; entidad. El resto de apartados están vacíos |
| Verónica Martínez Barbero (SUMAR, cod. 310) | [PDF del Congreso](https://www.congreso.es/docbienes/leg15/000303/000303_000_e_0001269_20230816.pdf), bienes n.º 305 | 16 ago 2023, toma de posesión | 1 inmueble urbano como «otro derecho» (propiedad por compraventa), sin valor; 1 depósito de 8300 €; 1 vehículo sin valor; 1 préstamo con un saldo pendiente de 214.194,98 € | Rentas e IRPF; municipio y clase del inmueble; entidad; marca y modelo del vehículo; acreedor e importe concedido |

Las cuatro fuentes se consultaron el 17 dic 2026. La fecha de publicación de cada fuente es la del registro.

## Reutilización

El aviso legal del Congreso permite reutilizar su información sin alterarla ni desnaturalizarla, citando la fuente y la fecha de actualización. Las declaraciones se publican por mandato de las Mesas, y la web las mantiene hasta las siguientes elecciones generales. El resultado completo, con las URL y la fecha de consulta, está en [Fuentes y evidencias](../../../../docs/fuentes-y-evidencias.md#declaraciones-de-bienes-del-congreso).

## Cargar y comprobar

Desde la raíz, con la base que corresponda:

```
dotnet run --project api/ArchivoMunin.Api -- cargar-bienes comprobar datos/congreso/xv/bienes-piloto
dotnet run --project api/ArchivoMunin.Api -- cargar-bienes aplicar datos/congreso/xv/bienes-piloto
```

`comprobar` valida el lote sin tocar la base. `aplicar` crea los borradores que faltan y no cambia los que ya están: una diferencia sale como conflicto y no se guarda nada. Hace falta que cada persona tenga su cargo importado en la XV (`importar-diputados`). Se publican en el panel, en «Bienes declarados».

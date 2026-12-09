# Parlamento de Cantabria, XI legislatura

El lote con el que `registrar-institucion` da de alta el Parlamento de Cantabria y su XI legislatura (CAN01, D-31 en `docs/decisiones.md`). El formato y los pasos están en [Instituciones y legislaturas](../../../../docs/instituciones.md).

## Fuente

| Dato | Valor |
| --- | --- |
| Página | [XI Legislatura](https://parlamento-cantabria.es/actividad/legislaturas/xi-legislatura), del Parlamento de Cantabria |
| Consulta | 9 de diciembre de 2026 |
| Fecha de publicación o actualización | La página no da ninguna |

## Lo que se toma de ella

- **Institución.** El nombre, «Parlamento de Cantabria», del título de la página y de su pie. No da nombre corto. El ámbito autonómico y el territorio, Cantabria, no los da la página: son una clasificación del archivo que se sigue del nombre, y así lo dice la referencia.
- **Legislatura.** El inicio, «Fecha inicio de la legislatura: 29 Mayo de 2023». La página da también «Fecha elecciones: 28 Mayo de 2023», que no se guarda. No da fecha de fin, así que el fin queda vacío: no se deduce. Ese día la página anunciaba además en directo una sesión plenaria, como observación de la consulta.

## Lo que no se toma

- La página no dice si el 29 de mayo es la sesión constitutiva. Se guarda la fecha de inicio que da el Parlamento, con su rótulo, sin interpretarla.
- El [dossier de composición por legislaturas](https://parlamento-cantabria.es/sites/default/files/5.%20Diputados%20y%20Mesas%20por%20Legislaturas_0.pdf) no se ha podido leer como texto en esta consulta. En CAN04 se leyó: su p. 35 da la XI «de 22 de junio de 2023», y se mantiene el 29 de mayo registrado (D-34).
- Los grupos están en `grupos/` (CAN02) y los diputados, en `diputados/` (CAN04).

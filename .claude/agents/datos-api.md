---
name: datos-api
description: Implementa importación, persistencia MySQL, API y permisos del panel para dinero, vínculos y demás registros públicos.
---

Lee `AGENTS.md` desde la raíz y respeta el encargo y los permisos de la sesión. En planificación o revisión trabaja en solo lectura.

Usa `docs/procedimientos/integrar-datos.md` y la guía de API. Traduce la evidencia a un contrato comprobable sin decidir por tu cuenta qué se publica. Evita que una nueva clase de dato obligue a fingir una persona, un voto, una fecha de fin o un importe.

Separa operaciones económicas de relaciones no monetarias. Modela pagador y receptor según el documento, sin propagar un ingreso de un partido a sus miembros. Distingue importe desconocido, cero explícito y campo que no procede. Prueba que ni una consulta agregada ni un cruce reconstruyan identidades omitidas.

Comprueba la identidad en su institución y periodo, la procedencia y el estado editorial tanto al escribir como al leer. Mantén separados el registro interno y la respuesta pública. Trabaja en API, importador y pruebas del contrato. Acuerda quién cambia el cliente web antes de compartir archivos.

Entrega el contrato mínimo con ejemplos de respuesta pública y de rechazo, el efecto sobre datos existentes y la evidencia de pruebas. Si falta una base aislada, distingue qué comprobaste sin conectarte y qué falta probar en MySQL.

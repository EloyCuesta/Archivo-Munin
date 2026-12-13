# Del registro a la consulta pública

Traza un caso y un contraejemplo desde el [modelo](../modelo-de-datos.md#reglas-del-esquema) hasta la [API](../api.md) y el cliente. Aplica la [guía de API](../../api/AGENTS.md) y la [arquitectura](../arquitectura.md). Elige solo los apartados que cambien.

## Identidad y contrato

- Conserva tipo de sujeto, identificador estable, institución, ámbito, periodo, fuente y estado. Un código INE identifica territorio. Un nombre parecido no basta para unir organizaciones. Una persona puede tener cargos simultáneos en cámaras distintas.
- En dinero, prueba el mismo importe decimal con receptores o naturaleza distintos. No derives operaciones del total ni sumes detalle y agregado. Una cuantía desconocida sigue ausente. Un cargo o reunión sin evidencia económica carece de campos de pago en la vista.
- Define qué deja de verse al corregir o retirar la fuente. Comprueba borrador invisible, autorización en cada escritura, conflicto de versión e historial de corrección. Repite la lectura pública tras invalidar la caché. Actualiza contrato, cliente y pruebas juntos.

## Si hace falta cambiar el esquema

Usa MySQL y una migración nueva. Revisa las entidades, las relaciones y restricciones en `api/ArchivoMunin.Api/MuninDbContext.cs`. Desde la raíz sustituye los nombres de ejemplo por el cambio y su predecesora.

```bash
dotnet ef migrations add NombreDelCambio --project api/ArchivoMunin.Api --output-dir Migrations
dotnet build api/ArchivoMunin.slnx -warnaserror
dotnet ef migrations script Anterior NombreDelCambio --project api/ArchivoMunin.Api --no-build
```

Revisa el SQL y el snapshot antes de aplicar. Justifica conversiones, valores iniciales y riesgo de pérdida. Confirma la base desechable por el registro de arranque, sin leer secretos. Solo allí ensaya subida, datos de prueba, bajada y nueva subida con `dotnet ef database update NombreDestino --project api/ArchivoMunin.Api --no-build`. Comprueba esquema y filas tras cada paso. Usa `cargar-demo` para la demo y comprueba idempotencia si cambia. El DDL de MySQL puede quedar a medias. Si falla, inspecciona el estado antes de reintentar. No reviertas una base compartida.

Recompila si cambia el código, ejecuta el [bloque de API](../verificacion.md#api-desde-la-raíz) y actualiza la documentación del esquema. Si falta una base aislada deja constancia de las pruebas pendientes.

## Si hay un lote

Consulta el formato y las condiciones del [importador](../importacion.md), [territorios](../municipios.md) o [instituciones](../instituciones.md). Valida procedencia y redistribución, duplicados, discrepancias y segunda carga. Distingue comprobar archivos de registrar una vista previa en base. Aplicar una carga y publicar son operaciones separadas. Un lote preparado nunca amplía por sí solo la cobertura pública.

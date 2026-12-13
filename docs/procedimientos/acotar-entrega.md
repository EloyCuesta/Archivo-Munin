# De una pregunta a una entrega

Lee el [propósito y la cobertura](../../README.md) y el estado de la copia. Para una petición abierta, concreta quién consulta, desde qué ámbito, qué afirmación podrá verificar y qué límite deberá reconocer. Por ejemplo, ver el origen documentado de los ingresos de un partido en Cantabria y detectar un total sin desglose. Identifica qué existe en datos, API y pantalla. Propón el cambio más pequeño que permita comprobarlo sin simular cobertura.

## Si hay calendario

- **Qué sigue.** Ejecuta `node scripts/roadmap.mjs next`, opcionalmente con `beta` o `cantabria`. Prioriza retomar lo abierto. Distingue esta recomendación de las prioridades del portal. El [plan municipal](../plan-cantabria-municipios.md) y la financiación política no son nuevas entradas del script.
- **Planifica ID.** Lee `node scripts/roadmap.mjs show ID` y la guía de zona. Devuelve entregable y exclusiones, dependencias con estado, hasta tres pasos y prueba con resultado esperado. Termina sin escribir. Si hay un bloqueo, identifica la condición que falta.
- **Implementa ID.** Presenta ese plan antes de abrir rama o cambiar estado. Solo con dependencias terminadas y tarea pendiente, parte de main actualizada en una rama propia y ejecuta `node scripts/roadmap.mjs start ID`. Si main está ocupada, usa una copia aislada sin tocar la otra sesión. Sigue [Git](../convenciones.md#git). No mezcles encargos.
- **Continúa ID.** Si ya está en curso, localiza la rama con `git worktree list` y `git branch --list`. Allí contrasta ficha, dependencias, `git log main..HEAD`, cambios locales y última evidencia. Retoma la primera verificación pendiente. Una tarea terminada no se reabre por inferencia.

## Cómo saber si se puede cerrar

Comprueba la aceptación y un caso límite real. Según el riesgo, [contrasta la fuente](documentar-actividad.md), [prueba el contrato](integrar-datos.md) o [recorre la interfaz](evaluar-consulta.md). Revisa el diff, incluidos archivos nuevos. Si cambian permisos, revisa autorización y aislamiento en la API. Ejecuta el [cierre local](../verificacion.md#al-cerrar). Para una revisión independiente comunica versión, rutas, caso y evidencia suficiente sin datos privados.

Solo con la aceptación y el cierre superados y sin hallazgos bloqueantes ejecuta `node scripts/roadmap.mjs complete ID` e incluye el JSON en el mismo cambio. Si falta una prueba deja la tarea en curso. Fuera de calendario conserva ambos planes. Indica qué se verificó, por quién, resultado, omisiones y siguiente comprobación. Respeta las autorizaciones de [AGENTS.md](../../AGENTS.md) para Git y publicación.

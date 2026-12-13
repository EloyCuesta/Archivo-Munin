# Equipo de Archivo Munin

Empieza por [qué quiere resolver Munin](../README.md). La sesión principal concreta el encargo y conserva la responsabilidad del resultado. Pide solo la especialidad que haga falta. Si la tarea es sencilla, aplica directamente el procedimiento. No hay una ronda obligatoria de cinco agentes.

| Agente | Qué se le encarga | Skill principal |
| --- | --- | --- |
| [producto-territorial](../.claude/agents/producto-territorial.md) | Identificar la consulta más útil, contrastar cobertura y fijar una aceptación. Solo lectura. | [acotar-entrega](procedimientos/acotar-entrega.md) |
| [archivo-publico](../.claude/agents/archivo-publico.md) | Decidir qué acredita el documento, comprobar neutralidad y privacidad o preparar el borrador solicitado. | [documentar-actividad](procedimientos/documentar-actividad.md) |
| [datos-api](../.claude/agents/datos-api.md) | Implementar el contrato, las cargas, las restricciones de MySQL y los permisos de escritura. | [integrar-datos](procedimientos/integrar-datos.md) |
| [interfaz-civica](../.claude/agents/interfaz-civica.md) | Crear y revisar una interacción propia de cada investigación, desde el círculo hasta la lectura de la prueba o la edición. | [evaluar-consulta](procedimientos/evaluar-consulta.md) |
| [pruebas-entrega](../.claude/agents/pruebas-entrega.md) | Intentar reproducir errores de atribución, acceso o navegación y comprobar si la entrega cumple. Solo lectura del producto. | La aceptación de [acotar-entrega](procedimientos/acotar-entrega.md) y la prueba afectada |

En una revisión indica ruta, versión, pregunta, evidencia disponible y límites. Quien diseñó la pantalla puede corregirla. Si necesitas contraste independiente, encarga a pruebas-entrega reproducir la dificultad. Para una duda sobre lo que permite afirmar la fuente, recurre a archivo-publico. Si hay trabajo simultáneo delimita archivos y comparte el contrato antes de editar. Las autorizaciones del [repositorio](../AGENTS.md) se mantienen.

## Cómo pedirlo

En una sesión abierta desde esta copia del proyecto, prueba una de estas instrucciones.

- «Delega en producto-territorial el primer caso de financiación de partidos en Cantabria. Indica qué falta sin modificar el calendario».
- «Usa archivo-publico para comprobar si el agregado permite identificar al financiador. Trabaja solo con la maqueta».
- «Usa datos-api para revisar si el contrato permite distinguir al partido receptor de una persona. Solo lectura».
- «Pide a interfaz-civica que pruebe la portada a 360 px. Entra por Parlamento, abre la XI legislatura y vuelve. ¿Qué mejora frente a la lista y qué se presta a confusión? No edites».
- «Delega en pruebas-entrega la comprobación de que un ingreso del partido no se atribuye a sus representantes».

**Claude Code.** Las definiciones del proyecto se descubren en `.claude/agents/`. Pide el agente por nombre o deja que Claude lo elija por descripción. Consulta `/skills` para ver las skills. Para pedir el procedimiento directamente usa, por ejemplo, `/evaluar-consulta`. [Agentes](https://code.claude.com/docs/en/sub-agents) y [skills](https://code.claude.com/docs/en/skills).

**Codex.** Pide la delegación por nombre. En la CLI, `/subagents` muestra sesiones de agentes en ejecución y `/skills` permite elegir procedimientos. Puedes escribir `$evaluar-consulta`. Si el cliente no admite delegación, sigue el procedimiento en la sesión actual. [Agentes](https://developers.openai.com/codex/subagents/) y [skills](https://developers.openai.com/codex/skills/).

Las descripciones también permiten seleccionar skills por contexto. Invocar una skill no lanza un equipo. Codex lee `AGENTS.md` y Claude Code lo importa desde `CLAUDE.md`. Si el catálogo de la sesión es anterior al cambio, abre una nueva en esta copia del proyecto y revisa la confianza del proyecto. No se requiere modificar la configuración global.

## Mantener la paridad

- Edita los agentes en `.claude/agents/`. Usa nombre en minúsculas con guiones, descripción simple en una línea, el bloqueo opcional de edición de los perfiles de lectura y cuerpo Markdown. La generación escribe `name`, `description` y el mismo cuerpo en `developer_instructions` en `.codex/agents/`. Codex hereda permisos de la sesión. La instrucción de solo lectura no constituye un aislamiento técnico.
- Edita cada SKILL.md en `.agents/skills/` con nombre y descripción en líneas simples y su procedimiento en `docs/procedimientos/`. Revisa el diff de las copias antes de ejecutar `node scripts/check-docs.mjs --sync`. Regenera los TOML y las copias en `.claude/skills/`, sin borrar archivos sobrantes.
- Ejecuta `node scripts/check-docs.mjs` para comprobar sin escribir. Con Claude Code disponible usa también `claude plugin validate .claude/agents --strict` y `claude plugin validate .claude/skills --strict`. El generador admite el formato reducido del proyecto. Si añades campos, comprueba los dos formatos y ajusta `scripts/sync-agents.mjs`.

## Criterio de selección

Elegimos prácticas por su utilidad para estos recorridos y por poder comprobarlas localmente. No hay una clasificación universal de agentes. [Integrity Watch EU](https://www.integritywatch.eu/about) distingue conjuntos de actividad institucional como las reuniones. [Vercel Labs](https://github.com/vercel-labs/agent-skills) aporta criterios concretos para revisar interacción y accesibilidad. [Superpowers](https://github.com/obra/superpowers/blob/main/skills/verification-before-completion/SKILL.md) exige verificar antes de afirmar que algo funciona. Aquí se aplican esos criterios con el modelo editorial y las herramientas existentes, sin instalar catálogos externos.

# Diseño y guion de tebeo

## 1. Acota el encargo

- **Propón o revisa:** solo lectura. Identifica la pantalla, el recorrido de la persona y la información que debe entender primero. Devuelve una composición explicada o hallazgos con prioridad y comprobación.
- **Implementa:** usa una rama de la tarea, lee `web/AGENTS.md`, `docs/diseno.md` y `docs/fuentes-y-evidencias.md`. Reutiliza componentes y tokens de `web/app/tokens.css`. Si el encargo es general, empieza por portada y una ficha pública, valida ambos modelos y extiende después a listados y comparativas. No cambies API, datos, permisos ni estados del roadmap para resolver un cambio visual. No publiques sin la autorización que exige `AGENTS.md`.

## 2. Compón para que se entienda sin leer mucho

- **Portada:** una escena de quiosco de barrio, con un cuervo curioso y entradas de texto como «Qué dijeron», «Qué votaron» y «Qué cobran» solo cuando lleven a contenido disponible. Mantén un buscador o un acceso visible a la búsqueda. La escena no sustituye enlaces ni navegación.
- **Ficha:** abre con nombre, cargo y periodo. Cada hecho se entiende en una frase y conserva su fecha, su contexto y un enlace directo a la fuente. Distingue propuesta, declaración y voto. La sátira nunca sustituye un hecho; si no cabe o no aporta, se omite.
- **Componentes:** prioriza navegación, cabecera ilustrada, bloque de hecho con fuente y viñeta rotulada. El panel interno puede compartir tipografía y color sin adoptar los chistes ni la composición de portada.

## 3. Escribe el guion

- Pregunta quién decide, quién se beneficia, quién asume los costes y qué cambia para quienes viven de su trabajo. Usa las mismas preguntas ante Gobierno, oposición e intereses económicos; no repartas críticas por cuota ni anuncies una corriente ideológica en la pieza.
- El blanco del chiste es una regla, una contradicción documentada o una traba del sistema. No ridiculices a las personas afectadas ni inventes intenciones, citas o hechos. Si se contrastan propuestas, fecha cada una y distingue quién la formuló; no llames contradicción a lo que puede coexistir.
- Etiqueta la viñeta como **Sátira**. Puedes exagerar la escena, no la afirmación. Ejemplo: el cuervo llega a una ventanilla con una lupa. «Está todo publicado». «Ya. La pregunta era dónde». Fuera de la viñeta, explica qué se ha comprobado y enlaza el documento. Si no has localizado un dato, dilo sin atribuir ocultación.

## 4. Comprueba el resultado

- En móvil sin ampliar, una persona puede explicar qué pasó, distinguir la broma del hecho y abrir la fuente con un toque. Repite el recorrido con teclado y en escritorio, en claro y oscuro; comprueba el foco, el contraste y que no haya desplazamiento horizontal. La ilustración decorativa no interrumpe al lector de pantalla.
- Si se implementó UI, aplica `.claude/agents/revisor-ui.md` y las comprobaciones pertinentes de `docs/verificacion.md`. Si cambia contenido visible, aplica también `.claude/agents/revisor-editorial.md`. Registra qué se comprobó y qué queda pendiente.

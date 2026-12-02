---
paths:
  - "web/**/*.css"
---
# Estilos
- Colores solo con tokens de `web/app/tokens.css`: ningún `#hex`, `rgb()` ni `hsl()` fuera de ese archivo (`node scripts/check-docs.mjs` lo comprueba).
- Tamaños, espacios, radios y anchos también con tokens, salvo ajustes finos de una sola pieza.
- Un color nuevo se añade como token con su versión clara y oscura (`light-dark()`), se documenta en `docs/diseno.md` y se comprueba su contraste en los dos modos.
- CSS Modules por ruta o componente con clases en camelCase; lo global, poco y en `globals.css`.
- Por debajo de 44 rem, las rejillas pasan a una columna. Revisa desde 360 px de ancho.
- Detalle: `docs/diseno.md`.

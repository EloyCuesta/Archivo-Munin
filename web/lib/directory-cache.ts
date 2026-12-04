/**
 * Etiqueta de caché común a los listados y las fichas de personas y partidos. El panel la
 * invalida con `updateTag` al guardar o publicar algo que se ve en la web, así que el cambio
 * sale en la siguiente visita (D-22). Una sola etiqueta para todo porque un nombre aparece en
 * varias páginas: el de una persona, en la ficha de cada partido al que perteneció.
 */
export const directoryCacheTag = "directorio";

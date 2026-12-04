/**
 * Los campos de los formularios de partidos y personas del panel (D-24). El nombre de cada
 * campo es también su código de error en la URL (`?error=nombre,fuente-url`), y la página
 * busca el texto del aviso en una lista fija: nunca copia lo que trae la URL.
 */

/** Los campos de la fuente y su referencia, comunes a partidos y personas. */
export const sourceFieldNames = {
  url: "fuente-url",
  title: "fuente-titulo",
  publisher: "fuente-editor",
  publishedOn: "fuente-fecha",
  accessedOn: "fuente-consulta",
  reference: "referencia",
} as const;

/**
 * Qué campo del formulario corresponde a cada clave de error de la API. Lo que no está aquí
 * se avisa con el código «datos».
 */
export const commonApiFields: ReadonlyMap<string, string> = new Map([
  ["slug", "enlace"],
  ["source", "fuente"],
  ["source.url", sourceFieldNames.url],
  ["source.title", sourceFieldNames.title],
  ["source.publisher", sourceFieldNames.publisher],
  ["source.publishedOn", sourceFieldNames.publishedOn],
  ["source.accessedOn", sourceFieldNames.accessedOn],
  ["reference", sourceFieldNames.reference],
]);

export const partyApiFields: ReadonlyMap<string, string> = new Map([
  ["name", "nombre"],
  ["shortName", "siglas"],
  ...commonApiFields,
]);

export const personApiFields: ReadonlyMap<string, string> = new Map([["fullName", "nombre"], ...commonApiFields]);

/**
 * Los campos en el orden en que aparecen en el formulario: el foco va al primero que tiene un
 * problema. El aviso de la fuente entera («fuente») lleva el foco a la URL.
 */
export const fieldOrder = [
  "nombre",
  "siglas",
  "enlace",
  sourceFieldNames.url,
  sourceFieldNames.title,
  sourceFieldNames.publisher,
  sourceFieldNames.publishedOn,
  sourceFieldNames.accessedOn,
  sourceFieldNames.reference,
] as const;

/** Los límites de la API (`api/ArchivoMunin.Api/Panel/`), repetidos en los campos HTML. */
export const limits = {
  partyName: 200,
  shortName: 40,
  personName: 200,
  slug: 120,
  url: 2048,
  title: 300,
  publisher: 200,
  reference: 200,
} as const;

/** El formato de un enlace (`Public/Slugs.cs`), para el atributo `pattern`. */
export const slugPattern = "[a-z0-9]+(-[a-z0-9]+)*";

/**
 * Lo mínimo de una URL de fuente, para el atributo `pattern`: que empiece por http:// o https:// y
 * no lleve espacios. El navegador no lo exige con `type="url"` (acepta ftp://); el resto lo comprueba
 * la API.
 */
export const urlPattern = "https?://\\S+";

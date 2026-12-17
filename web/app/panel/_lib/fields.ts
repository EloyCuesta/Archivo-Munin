/**
 * Los campos de los formularios del panel: partidos y personas (D-24) y citas (D-25). El nombre
 * de cada campo es también su código de error en la URL (`?error=nombre,fuente-url`), y la página
 * busca el texto del aviso en una lista fija: nunca copia lo que trae la URL.
 */

/**
 * Lo que comparten los formularios de edición: la versión que se leyó (`updatedAt`), oculta, y el
 * motivo de una corrección. «Retirar» lleva su propio motivo, con otro nombre: está en la misma
 * página y cada campo necesita su `id`.
 */
export const revisionFieldNames = {
  version: "version",
  reason: "motivo",
  retireReason: "motivo-retirada",
} as const;

/** Los campos propios de una cita. */
export const statementFieldNames = {
  person: "persona",
  text: "texto",
  statedOn: "fecha",
} as const;

/** Los campos propios de un concepto económico (T17). */
export const conceptFieldNames = {
  name: "concepto",
  nature: "naturaleza",
  institution: "institucion",
  role: "cargo-norma",
  position: "cargo-persona",
  amount: "importe",
  currency: "moneda",
  unit: "unidad",
  startsOn: "desde",
  endsOn: "hasta",
} as const;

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
  ["reason", revisionFieldNames.reason],
]);

export const personApiFields: ReadonlyMap<string, string> = new Map([
  ["fullName", "nombre"],
  ...commonApiFields,
  ["reason", revisionFieldNames.reason],
]);

/**
 * Por qué la API no publica una persona, con el código de su aviso: le falta la fuente de su
 * nombre, o tiene un cargo importado cuya ficha nadie ha comprobado (D-27). No son campos del
 * formulario; si la API da otro, se avisa como cualquier otro dato que no vale.
 */
export const personPublishErrors: ReadonlyMap<string, string> = new Map([
  ["source", "publicar-sin-fuente"],
  ["positions", "publicar-sin-comprobar"],
]);

export const statementApiFields: ReadonlyMap<string, string> = new Map([
  ["personId", statementFieldNames.person],
  ["text", statementFieldNames.text],
  ["statedOn", statementFieldNames.statedOn],
  ...commonApiFields,
  ["reason", revisionFieldNames.reason],
]);

export const conceptApiFields: ReadonlyMap<string, string> = new Map([
  ["name", conceptFieldNames.name],
  ["nature", conceptFieldNames.nature],
  ["institutionId", conceptFieldNames.institution],
  ["role", conceptFieldNames.role],
  ["positionId", conceptFieldNames.position],
  ["amount", conceptFieldNames.amount],
  ["currency", conceptFieldNames.currency],
  ["unit", conceptFieldNames.unit],
  ["startsOn", conceptFieldNames.startsOn],
  ["endsOn", conceptFieldNames.endsOn],
  ...commonApiFields,
  ["reason", revisionFieldNames.reason],
  ["version", "conflicto"],
]);

/** En «Retirar», el motivo es el del formulario de retirada. */
export const retireApiFields: ReadonlyMap<string, string> = new Map([["reason", revisionFieldNames.retireReason]]);

/**
 * Los campos de una solicitud de rectificación (T21, D-43): la nota de cada resolución, en su
 * propio formulario, y el cambio que se enlaza al aceptarla.
 */
export const rectificationFieldNames = {
  change: "cambio",
  acceptNote: "nota-aceptacion",
  rejectNote: "nota-rechazo",
} as const;

/**
 * Los campos en el orden en que aparecen en los formularios: el foco va al primero que tiene un
 * problema. Ningún formulario tiene a la vez los de un partido o una persona y los de una cita, así
 * que una sola lista sirve para todos. El aviso de la fuente entera («fuente») lleva el foco a la URL.
 */
export const fieldOrder = [
  "nombre",
  "siglas",
  "enlace",
  statementFieldNames.person,
  statementFieldNames.text,
  statementFieldNames.statedOn,
  conceptFieldNames.name,
  conceptFieldNames.nature,
  conceptFieldNames.institution,
  conceptFieldNames.role,
  conceptFieldNames.position,
  conceptFieldNames.amount,
  conceptFieldNames.currency,
  conceptFieldNames.unit,
  conceptFieldNames.startsOn,
  conceptFieldNames.endsOn,
  sourceFieldNames.url,
  sourceFieldNames.title,
  sourceFieldNames.publisher,
  sourceFieldNames.publishedOn,
  sourceFieldNames.accessedOn,
  sourceFieldNames.reference,
  revisionFieldNames.reason,
  revisionFieldNames.retireReason,
  rectificationFieldNames.change,
  rectificationFieldNames.acceptNote,
  rectificationFieldNames.rejectNote,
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
  /**
   * `StatementsPanelEndpoints.MaxTextLength`. Lo dicen la ayuda y el aviso, pero el campo no lleva
   * `maxLength`: cortaría en silencio una cita pegada (`statement-fields.tsx`).
   */
  statementText: 2000,
  /** `EconomicConceptsPanelEndpoints.MaxNameLength` y `MaxRoleLength`. */
  conceptName: 200,
  conceptRole: 120,
  /** `Revisions.MaxReasonLength`. */
  reason: 500,
  /** `RectificationsPanelEndpoints.MaxNoteLength`. */
  note: 500,
} as const;

/** El formato de un enlace (`Public/Slugs.cs`), para el atributo `pattern`. */
export const slugPattern = "[a-z0-9]+(-[a-z0-9]+)*";

/**
 * Lo mínimo de una URL de fuente, para el atributo `pattern`: que empiece por http:// o https:// y
 * no lleve espacios. El navegador no lo exige con `type="url"` (acepta ftp://); el resto lo comprueba
 * la API.
 */
export const urlPattern = "https?://\\S+";

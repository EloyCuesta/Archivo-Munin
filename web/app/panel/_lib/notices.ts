import { fieldOrder, limits, sourceFieldNames } from "./fields";

/**
 * Los avisos de los formularios de partidos y personas (D-24). Las acciones redirigen con un
 * código (`?error=` o `?guardado=`) y la página busca su texto aquí: lo que traiga la URL nunca
 * se copia en la página. Son `Map` para que «constructor» no encuentre nada heredado
 * (web/AGENTS.md, «Trampas»).
 */

type ErrorNotice = {
  text: string;
  /** El campo que marca y al que lleva el foco. */
  field?: string;
  /** Si la API ha rechazado lo enviado: entonces no se ha guardado nada. */
  rejected?: boolean;
};

export type SavedNotice = { text: string };

/** Lo que cambia entre partidos y personas. */
type Wording = {
  /** «otro partido», «otra persona». */
  another: string;
  /** «Un partido publicado», «Una persona publicada». */
  aPublished: string;
  /** «un partido», «una persona». */
  one: string;
  /** «de su nombre y sus siglas», «de su nombre». */
  sourceOf: string;
  /** «Partido publicado», «Persona publicada». */
  published: string;
  /** «este partido», «esta persona». */
  this: string;
};

const sharedErrors = (w: Wording): [string, ErrorNotice][] => [
  [
    "enlace",
    {
      text: `Revisa el enlace: solo minúsculas sin tildes, cifras y guiones entre ellas, hasta ${limits.slug} caracteres, y que no lo use ${w.another}.`,
      field: "enlace",
      rejected: true,
    },
  ],
  [
    "fuente",
    {
      text: `${w.aPublished} necesita la fuente ${w.sourceOf}: no se puede dejar sin fuente.`,
      field: sourceFieldNames.url,
      rejected: true,
    },
  ],
  [
    sourceFieldNames.url,
    {
      text: `Revisa la URL de la fuente: una dirección completa que empiece por https:// o http://, sin espacios, caracteres invisibles ni usuario delante del servidor, de hasta ${limits.url} caracteres. Hace falta si se rellena algún dato de la fuente.`,
      field: sourceFieldNames.url,
      rejected: true,
    },
  ],
  [
    sourceFieldNames.title,
    {
      text: `Revisa el título de la fuente: de una línea, sin caracteres invisibles y de hasta ${limits.title} caracteres. Hace falta si se rellena algún dato de la fuente.`,
      field: sourceFieldNames.title,
      rejected: true,
    },
  ],
  [
    sourceFieldNames.publisher,
    {
      text: `Revisa quién publica la fuente: de una línea, sin caracteres invisibles y de hasta ${limits.publisher} caracteres.`,
      field: sourceFieldNames.publisher,
      rejected: true,
    },
  ],
  [
    sourceFieldNames.publishedOn,
    {
      text: "Revisa la fecha del documento: tiene que ser una fecha válida y no puede ser posterior a hoy.",
      field: sourceFieldNames.publishedOn,
      rejected: true,
    },
  ],
  [
    sourceFieldNames.accessedOn,
    {
      text: "Revisa la fecha de consulta: hace falta si se rellena algún dato de la fuente, y no puede ser posterior a hoy ni anterior a la fecha del documento. Si cambias la fuente, tampoco puede ser anterior a la consulta de la que tenía: pon el día en que consultaste la nueva.",
      field: sourceFieldNames.accessedOn,
      rejected: true,
    },
  ],
  [
    sourceFieldNames.reference,
    {
      text: `Revisa la referencia: de una línea, sin caracteres invisibles y de hasta ${limits.reference} caracteres.`,
      field: sourceFieldNames.reference,
      rejected: true,
    },
  ],
  ["datos", { text: "La API ha rechazado algún dato sin decir cuál. Revisa el formulario e inténtalo de nuevo.", rejected: true }],
  [
    "conflicto",
    {
      text: `Alguien ha cambiado ${w.this} mientras lo guardabas (por ejemplo, lo ha publicado).`,
      rejected: true,
    },
  ],
  [
    "publicar-conflicto",
    {
      text: `Los cambios se han guardado, pero no se ha publicado: alguien ha cambiado ${w.this} a la vez. Mira el estado y, si sigue en borrador, vuelve a publicar.`,
    },
  ],
  [
    "api",
    {
      text: "La API no responde o ha devuelto un error, así que puede que no se haya guardado. Revisa los datos e inténtalo de nuevo en unos segundos.",
    },
  ],
  [
    "api-publicar",
    {
      text: "Los cambios se han guardado, pero la API no ha confirmado la publicación. Mira el estado: si sigue en borrador, inténtalo de nuevo en unos segundos.",
    },
  ],
  [
    "publicar-sin-fuente",
    {
      text: `Se ha guardado el borrador, pero no se ha publicado: para publicar ${w.one} hace falta la fuente ${w.sourceOf}, con su URL, su título y la fecha de consulta.`,
      field: sourceFieldNames.url,
    },
  ],
];

const sharedSaved = (w: Wording): [string, SavedNotice][] => [
  ["creado", { text: `Borrador creado. No se ve en la web: para publicarlo, añade la fuente ${w.sourceOf}.` }],
  ["borrador", { text: "Borrador guardado. No se ve en la web hasta que se publique." }],
  ["publicado", { text: `${w.published}: ya está en el directorio.` }],
  ["cambios", { text: "Cambios guardados: ya se ven en la web." }],
];

const partyWording: Wording = {
  another: "otro partido",
  aPublished: "Un partido publicado",
  one: "un partido",
  sourceOf: "de su nombre y sus siglas",
  published: "Partido publicado",
  this: "este partido",
};

const personWording: Wording = {
  another: "otra persona",
  aPublished: "Una persona publicada",
  one: "una persona",
  sourceOf: "de su nombre",
  published: "Persona publicada",
  this: "esta persona",
};

export type NoticeTexts = {
  errors: ReadonlyMap<string, ErrorNotice>;
  saved: ReadonlyMap<string, SavedNotice>;
};

/**
 * En un alta, dos avisos cambian: aún no hay nada guardado que mirar, y el enlace no está en el
 * formulario (se genera del nombre).
 */
const creationErrors = (w: Wording): [string, ErrorNotice][] => [
  [
    "enlace",
    {
      text: `Otra alta ha ocupado a la vez el enlace que le tocaba a ${w.one}. Vuelve a pulsar «Crear borrador».`,
      rejected: true,
    },
  ],
  [
    "api",
    {
      text: "La API no responde o ha devuelto un error, así que puede que se haya creado o no. Mira la lista antes de volver a intentarlo, para no crearlo dos veces.",
    },
  ],
];

export const partyNotices: NoticeTexts = {
  errors: new Map([
    [
      "nombre",
      {
        text: `Revisa el nombre: hace falta, de una línea, sin caracteres invisibles y de hasta ${limits.partyName} caracteres, y no puede coincidir con el de otro partido aunque cambien las tildes o las mayúsculas.`,
        field: "nombre",
        rejected: true,
      },
    ],
    [
      "siglas",
      {
        text: `Revisa las siglas: de una línea, sin caracteres invisibles y de hasta ${limits.shortName} caracteres, y no pueden coincidir con las de otro partido aunque cambien las tildes o las mayúsculas.`,
        field: "siglas",
        rejected: true,
      },
    ],
    ...sharedErrors(partyWording),
  ]),
  saved: new Map(sharedSaved(partyWording)),
};

export const newPartyNotices: NoticeTexts = {
  errors: new Map([...partyNotices.errors, ...creationErrors(partyWording)]),
  saved: partyNotices.saved,
};

export const personNotices: NoticeTexts = {
  errors: new Map([
    [
      "nombre",
      {
        text: `Revisa el nombre: hace falta, de una línea, sin caracteres invisibles y de hasta ${limits.personName} caracteres.`,
        field: "nombre",
        rejected: true,
      },
    ],
    ...sharedErrors(personWording),
  ]),
  saved: new Map(sharedSaved(personWording)),
};

export const newPersonNotices: NoticeTexts = {
  errors: new Map([...personNotices.errors, ...creationErrors(personWording)]),
  saved: personNotices.saved,
};

/** Los avisos que corresponden a la URL de una página, ya resueltos, y el prefijo de sus id. */
export type PageNotices = {
  /**
   * El prefijo de los id del formulario («partido-5», «nuevo-partido»). Next.js conserva ocultas
   * en el DOM las páginas ya visitadas: sin prefijo, la etiqueta «Nombre» de una página podría
   * apuntar al campo oculto de otra (web/AGENTS.md, «Trampas»).
   */
  idPrefix: string;
  /** Los textos de error, en el orden de la lista; vacío si no hay. */
  errors: string[];
  /** Si la API ha rechazado lo enviado: el aviso empieza por «No se ha guardado nada». */
  rejected: boolean;
  /** Si es el formulario de un alta: entonces no había nada guardado. */
  creating: boolean;
  /** Los campos marcados como no válidos. */
  invalidFields: ReadonlySet<string>;
  /** El texto de cada campo con un problema, que se repite bajo el campo. */
  fieldErrors: ReadonlyMap<string, string>;
  /** El campo que recibe el foco: el primero con un problema, en el orden del formulario. */
  focusField: string | undefined;
  saved: SavedNotice | undefined;
};

function first(value: string | string[] | undefined): string {
  return (Array.isArray(value) ? value[0] : value) ?? "";
}

export function readNotices(
  params: Record<string, string | string[] | undefined>,
  texts: NoticeTexts,
  idPrefix: string,
  creating = false,
): PageNotices {
  const found = [...texts.errors].filter(([code]) => first(params.error).split(",").includes(code)).map(([, notice]) => notice);
  const invalidFields = new Set(found.filter((notice) => notice.rejected && notice.field).map((notice) => notice.field!));
  const focusField = fieldOrder.find((field) => found.some((notice) => notice.field === field));

  const fieldErrors = new Map<string, string>();
  for (const notice of found) {
    if (notice.field && !fieldErrors.has(notice.field)) {
      fieldErrors.set(notice.field, notice.text);
    }
  }

  return {
    idPrefix,
    errors: found.map((notice) => notice.text),
    rejected: found.some((notice) => notice.rejected),
    creating,
    invalidFields,
    fieldErrors,
    focusField,
    saved: found.length === 0 ? texts.saved.get(first(params.guardado)) : undefined,
  };
}

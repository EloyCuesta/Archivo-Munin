import {
  rectificationFieldNames,
  conceptFieldNames,
  fieldOrder,
  limits,
  revisionFieldNames,
  sourceFieldNames,
  statementFieldNames,
} from "./fields";

/**
 * Los avisos de los formularios del panel: partidos y personas (D-24) y citas (D-25). Las acciones
 * redirigen con un código (`?error=` o `?guardado=`) y la página busca su texto aquí: lo que
 * traiga la URL nunca se copia en la página. Son `Map` para que «constructor» no encuentre nada
 * heredado (web/AGENTS.md, «Trampas»).
 */

type ErrorNotice = {
  text: string;
  /** El campo que marca y al que lleva el foco. */
  field?: string;
  /** Si la API ha rechazado lo enviado: entonces no se ha guardado nada. */
  rejected?: boolean;
  /**
   * Cómo empieza el aviso de un rechazo, si no es «No se ha guardado nada: el formulario muestra
   * lo que ya estaba guardado…» (al retirar, o en una cita retirada, que ya no tiene formulario).
   */
  lead?: string;
};

export type SavedNotice = { text: string };

/** Lo que cambia entre partidos, personas y citas. */
type Wording = {
  /** «otro partido», «otra persona». */
  another: string;
  /** «Un partido publicado», «Una persona publicada», «Una cita publicada». */
  aPublished: string;
  /** «un partido», «una persona», «una cita». */
  one: string;
  /** «de su nombre y sus siglas», «de su nombre», «que la recoge». */
  sourceOf: string;
  /** El aviso al publicar: «Partido publicado: ya está en el directorio.» */
  published: string;
  /** «este partido», «esta persona», «esta cita». */
  this: string;
  /** El pronombre que lo sustituye: «lo» o «la». */
  it: "lo" | "la";
  /** Lo que puede haber hecho otra persona a la vez: «lo ha publicado o corregido». */
  othersDid: string;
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
  [
    revisionFieldNames.reason,
    {
      text: `Explica el motivo de la corrección: hace falta para cambiar lo que ya está publicado, en un párrafo de hasta ${limits.reason} caracteres y sin caracteres invisibles.`,
      field: revisionFieldNames.reason,
      rejected: true,
    },
  ],
  ["datos", { text: "La API ha rechazado algún dato sin decir cuál. Revisa el formulario e inténtalo de nuevo.", rejected: true }],
  [
    "conflicto",
    {
      text: `Alguien ha cambiado ${w.this} desde que abriste el formulario, o mientras ${w.it} guardabas (por ejemplo, ${w.othersDid}).`,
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
  ["publicado", { text: w.published }],
  ["correccion", { text: "Corrección guardada: ya se ve en la web, y queda en el historial con su motivo." }],
  ["sin-cambios", { text: "No había cambios que guardar: todo sigue como estaba." }],
];

const partyWording: Wording = {
  another: "otro partido",
  aPublished: "Un partido publicado",
  one: "un partido",
  sourceOf: "de su nombre y sus siglas",
  published: "Partido publicado: ya está en el directorio.",
  this: "este partido",
  it: "lo",
  othersDid: "lo ha publicado o corregido",
};

const personWording: Wording = {
  another: "otra persona",
  aPublished: "Una persona publicada",
  one: "una persona",
  sourceOf: "de su nombre",
  published: "Persona publicada: ya está en el directorio.",
  this: "esta persona",
  it: "la",
  othersDid: "la ha publicado o corregido",
};

const statementWording: Wording = {
  another: "otra cita",
  aPublished: "Una cita publicada",
  one: "una cita",
  sourceOf: "que la recoge",
  published: "Cita publicada: ya se ve en la ficha de quien la dijo y en la búsqueda.",
  this: "esta cita",
  it: "la",
  othersDid: "la ha publicado, corregido o retirado",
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
      text: `La API no responde o ha devuelto un error, así que puede que se haya creado o no. Mira la lista antes de volver a intentarlo, para no crear${w.it} dos veces.`,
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
    // Un cargo importado (del Congreso o de un parlamento autonómico) no se publica sin comprobar su ficha (D-27).
    [
      "publicar-sin-comprobar",
      {
        text: "Se ha guardado el borrador, pero no se ha publicado: tiene un cargo importado y aún no consta que alguien haya comparado su ficha oficial con lo importado. Esa comprobación no se hace desde el panel: la registra quien gestiona la importación, con «importar-diputados comprobar». Cuando conste, vuelve a abrir esta persona y publícala.",
      },
    ],
  ]),
  saved: new Map(sharedSaved(personWording)),
};

export const newPersonNotices: NoticeTexts = {
  errors: new Map([...personNotices.errors, ...creationErrors(personWording)]),
  saved: personNotices.saved,
};

/** Una cita no tiene enlace propio: sus avisos no llevan los de `enlace`. */
const withoutSlug = (entries: [string, ErrorNotice][]) => entries.filter(([code]) => code !== "enlace");

/** Lo que no se hace al retirar no es «guardar»: el aviso empieza por lo que no ha pasado. */
const retireLead = "No se ha retirado. Vuelve a intentarlo teniendo en cuenta esto:";

export const statementNotices: NoticeTexts = {
  errors: new Map([
    [
      statementFieldNames.person,
      {
        text: "Elige quién dijo la cita, entre las personas que no son de la demo. En una cita publicada o de la demo no se puede cambiar: si se le atribuyó por error, crea otra con quien la dijo y retira esta.",
        field: statementFieldNames.person,
        rejected: true,
      },
    ],
    [
      statementFieldNames.text,
      {
        text: `Revisa el texto de la cita: hace falta, sin caracteres invisibles y de hasta ${limits.statementText} caracteres.`,
        field: statementFieldNames.text,
        rejected: true,
      },
    ],
    [
      statementFieldNames.statedOn,
      {
        text: "Revisa la fecha en que se dijo: hace falta, y no puede ser posterior a hoy ni a la fecha del documento o de la consulta de su fuente.",
        field: statementFieldNames.statedOn,
        rejected: true,
      },
    ],
    ...withoutSlug(sharedErrors(statementWording)),
    [
      revisionFieldNames.retireReason,
      {
        text: `Explica el motivo de la retirada: hace falta, en un párrafo de hasta ${limits.reason} caracteres y sin caracteres invisibles.`,
        field: revisionFieldNames.retireReason,
        rejected: true,
        lead: retireLead,
      },
    ],
    [
      "retirar-conflicto",
      {
        text: "Alguien ha cambiado esta cita desde que abriste la página (por ejemplo, la ha publicado o corregido). Mira cómo ha quedado antes de retirarla.",
        rejected: true,
        lead: retireLead,
      },
    ],
    [
      "retirar-api",
      {
        text: "La API no responde o ha devuelto un error, así que puede que la cita se haya retirado o no. Mira su estado antes de volver a intentarlo, en unos segundos.",
      },
    ],
  ]),
  saved: new Map([
    ...sharedSaved(statementWording),
    // «Borrador creado…» no da antecedente a «la fuente que la recoge».
    [
      "creado",
      { text: "Cita creada como borrador. No se ve en la web: para publicarla, añade la fuente que la recoge." },
    ],
    [
      "correccion",
      {
        text: "Corrección guardada: ya se ve en la web, con la fecha de la corrección, y queda en el historial con su motivo.",
      },
    ],
    // Una cita de una persona en borrador no se ve aunque esté publicada (D-24).
    [
      "publicado-sin-persona",
      {
        text: "Cita publicada, pero aún no se ve en la web: la persona que la dijo está en borrador. Se verá cuando se publique.",
      },
    ],
    [
      "correccion-sin-persona",
      {
        text: "Corrección guardada, con su motivo en el historial. La cita no se ve en la web mientras la persona que la dijo esté en borrador.",
      },
    ],
    // También de un borrador, que nunca se vio: «no se ve», no «ya no se ve».
    ["retirada", { text: "Cita retirada: no se ve en la web y se conserva aquí con su historial." }],
  ]),
};

export const newStatementNotices: NoticeTexts = {
  errors: new Map([
    ...statementNotices.errors,
    ...withoutSlug(creationErrors(statementWording)),
    // En un alta no hay persona que cambiar: basta con elegirla.
    [
      statementFieldNames.person,
      {
        text: "Elige quién dijo la cita, entre las personas que no son de la demo.",
        field: statementFieldNames.person,
        rejected: true,
      },
    ],
  ]),
  saved: statementNotices.saved,
};

/**
 * En una cita retirada ya no hay formulario. El 409 de un guardado viene de que alguien la ha
 * retirado mientras tanto: la API no deja cambiar una retirada.
 */
export const retiredStatementNotices: NoticeTexts = {
  errors: new Map([
    ...statementNotices.errors,
    [
      "conflicto",
      {
        text: "Alguien ha retirado esta cita mientras la editabas, y una cita retirada ya no se edita ni se vuelve a publicar. Si el cambio sigue haciendo falta, crea otra cita.",
        rejected: true,
        lead: "No se ha guardado nada.",
      },
    ],
  ]),
  saved: statementNotices.saved,
};

const conceptWording: Wording = {
  another: "otro concepto",
  aPublished: "Un concepto publicado",
  one: "un concepto",
  sourceOf: "del importe",
  published: "Concepto publicado: ya se ve en la ficha de la institución o de la persona.",
  this: "este concepto",
  it: "lo",
  othersDid: "lo ha publicado, corregido o retirado",
};

const conceptFieldErrors: [string, ErrorNotice][] = [
  [
    conceptFieldNames.name,
    {
      text: `Revisa el concepto: hace falta, como lo nombra la fuente, en una línea de hasta ${limits.conceptName} caracteres.`,
      field: conceptFieldNames.name,
      rejected: true,
    },
  ],
  [
    conceptFieldNames.nature,
    {
      text: "Elige la naturaleza de la cifra: baremo, cifra declarada o pago documentado. En un concepto publicado no cambia: crea otro y retira este.",
      field: conceptFieldNames.nature,
      rejected: true,
    },
  ],
  [
    conceptFieldNames.institution,
    {
      text: "Un baremo necesita la institución donde rige, que no sea de la demo. En un concepto publicado o de la demo no cambia.",
      field: conceptFieldNames.institution,
      rejected: true,
    },
  ],
  [
    conceptFieldNames.role,
    {
      text: `Un baremo necesita el cargo como lo nombra la norma, en una línea de hasta ${limits.conceptRole} caracteres.`,
      field: conceptFieldNames.role,
      rejected: true,
    },
  ],
  [
    conceptFieldNames.position,
    {
      text: "Una cifra declarada o un pago necesitan el cargo de la persona, que no sea de la demo. En un concepto publicado o de la demo no cambia.",
      field: conceptFieldNames.position,
      rejected: true,
    },
  ],
  [
    conceptFieldNames.amount,
    {
      text: "Revisa el importe: una cifra sin separador de miles y con hasta dos decimales (1234,56). Si la fuente no da la cuantía, déjalo vacío: nunca 0.",
      field: conceptFieldNames.amount,
      rejected: true,
    },
  ],
  [
    conceptFieldNames.currency,
    {
      text: "Revisa la moneda: con importe, un código ISO 4217 de tres letras (EUR); sin importe, vacía.",
      field: conceptFieldNames.currency,
      rejected: true,
    },
  ],
  [
    conceptFieldNames.unit,
    {
      text: "Revisa la unidad: con importe hace falta saber a qué se refiere (mes, año, día, sesión, kilómetro o pago puntual).",
      field: conceptFieldNames.unit,
      rejected: true,
    },
  ],
  [
    conceptFieldNames.startsOn,
    {
      text: "Revisa el inicio: una fecha válida y, en lo declarado o pagado, no anterior al inicio del cargo.",
      field: conceptFieldNames.startsOn,
      rejected: true,
    },
  ],
  [
    conceptFieldNames.endsOn,
    {
      text: "Revisa el fin: una fecha válida, no anterior al inicio y, en lo declarado o pagado, no posterior al fin del cargo.",
      field: conceptFieldNames.endsOn,
      rejected: true,
    },
  ],
];

/** Los avisos de la página de un concepto económico (T17). */
export const conceptNotices: NoticeTexts = {
  errors: new Map([
    ...conceptFieldErrors,
    ...withoutSlug(sharedErrors(conceptWording)),
    [
      "publicar-sin-fuente",
      {
        text: "Se ha guardado el borrador, pero no se ha publicado: hace falta una fuente que no sea de demostración.",
        field: sourceFieldNames.url,
      },
    ],
    [
      revisionFieldNames.retireReason,
      {
        text: `Explica el motivo de la retirada: hace falta, en un párrafo de hasta ${limits.reason} caracteres y sin caracteres invisibles.`,
        field: revisionFieldNames.retireReason,
        rejected: true,
        lead: retireLead,
      },
    ],
    [
      "retirar-conflicto",
      {
        text: "Alguien ha cambiado este concepto desde que abriste la página. Mira cómo ha quedado antes de retirarlo.",
        rejected: true,
        lead: retireLead,
      },
    ],
    [
      "retirar-api",
      {
        text: "La API no responde o ha devuelto un error, así que puede que el concepto se haya retirado o no. Mira su estado antes de volver a intentarlo.",
      },
    ],
  ]),
  saved: new Map([
    ...sharedSaved(conceptWording),
    ["creado", { text: "Concepto creado como borrador. No se ve en la web hasta que se publique." }],
    [
      "publicado-sin-persona",
      { text: "Concepto publicado, pero aún no se ve en la web: la persona de su cargo está en borrador." },
    ],
    ["retirado", { text: "Concepto retirado: no se ve en la web y se conserva aquí con su historial." }],
  ]),
};

export const newConceptNotices: NoticeTexts = {
  errors: new Map([...conceptNotices.errors, ...withoutSlug(creationErrors(conceptWording))]),
  saved: conceptNotices.saved,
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
  /** Otra forma de empezar ese aviso, si la tiene el error («No se ha retirado…»). */
  lead: string | undefined;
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
    lead: found.find((notice) => notice.rejected && notice.lead)?.lead,
    creating,
    invalidFields,
    fieldErrors,
    focusField,
    saved: found.length === 0 ? texts.saved.get(first(params.guardado)) : undefined,
  };
}

/**
 * Los avisos de la página de una declaración de bienes (T20). El panel no edita sus partidas, que
 * llegan con `cargar-bienes`: solo la publica o la retira.
 */
export const assetDeclarationNotices: NoticeTexts = {
  errors: new Map<string, ErrorNotice>([
    [
      "publicar-sin-fuente",
      {
        text: "No se ha publicado: la fuente es de demostración. Una declaración de la demo no se publica desde el panel.",
      },
    ],
    [
      "publicar-conflicto",
      {
        text: "No se ha publicado: alguien ha cambiado esta declaración desde que abriste la página, o está retirada. Mira cómo ha quedado.",
      },
    ],
    [
      "publicar-api",
      {
        text: "La API no responde o ha devuelto un error, así que puede que la declaración se haya publicado o no. Mira su estado antes de volver a intentarlo.",
      },
    ],
    [
      revisionFieldNames.retireReason,
      {
        text: `Explica el motivo de la retirada: hace falta, en un párrafo de hasta ${limits.reason} caracteres y sin caracteres invisibles.`,
        field: revisionFieldNames.retireReason,
        rejected: true,
        lead: retireLead,
      },
    ],
    [
      "retirar-conflicto",
      {
        text: "Alguien ha cambiado esta declaración desde que abriste la página. Mira cómo ha quedado antes de retirarla.",
        rejected: true,
        lead: retireLead,
      },
    ],
    [
      "retirar-api",
      {
        text: "La API no responde o ha devuelto un error, así que puede que la declaración se haya retirado o no. Mira su estado antes de volver a intentarlo.",
      },
    ],
    ["datos", { text: "La API ha rechazado la petición sin decir por qué. Vuelve a cargar la página e inténtalo de nuevo.", rejected: true, lead: "No se ha hecho nada." }],
  ]),
  saved: new Map([
    ["publicado", { text: "Declaración publicada: ya se ve en la ficha de la persona." }],
    [
      "publicado-sin-persona",
      { text: "Declaración publicada, pero aún no se ve en la web: la persona está en borrador." },
    ],
    ["retirado", { text: "Declaración retirada: no se ve en la web y se conserva aquí con su historial." }],
  ]),
};

/**
 * Los avisos de la página de una solicitud de rectificación (T21, D-43): pasarla a revisión,
 * aceptarla enlazando la corrección o la retirada ya hechas, y rechazarla con una nota.
 */
export const rectificationNotices: NoticeTexts = {
  errors: new Map<string, ErrorNotice>([
    [
      rectificationFieldNames.change,
      {
        text: "Elige la corrección o la retirada que responde a la solicitud. Si no hay ninguna, corrige o retira antes el dato desde su página, con su motivo.",
        field: rectificationFieldNames.change,
        rejected: true,
        lead: "No se ha aceptado. Vuelve a intentarlo teniendo en cuenta esto:",
      },
    ],
    [
      rectificationFieldNames.acceptNote,
      {
        text: `Escribe la nota editorial: qué se ha cambiado, en un párrafo de hasta ${limits.note} caracteres y sin caracteres invisibles.`,
        field: rectificationFieldNames.acceptNote,
        rejected: true,
        lead: "No se ha aceptado. Vuelve a intentarlo teniendo en cuenta esto:",
      },
    ],
    [
      rectificationFieldNames.rejectNote,
      {
        text: `Escribe la nota editorial: por qué el dato no cambia, en un párrafo de hasta ${limits.note} caracteres y sin caracteres invisibles.`,
        field: rectificationFieldNames.rejectNote,
        rejected: true,
        lead: "No se ha rechazado. Vuelve a intentarlo teniendo en cuenta esto:",
      },
    ],
    [
      "conflicto",
      {
        text: "Alguien ha cambiado esta solicitud desde que abriste la página, o ya está resuelta. Mira cómo ha quedado.",
        rejected: true,
        lead: "No se ha guardado nada.",
      },
    ],
    [
      "api",
      {
        text: "La API no responde o ha devuelto un error, así que puede que el cambio se haya guardado o no. Mira el estado de la solicitud antes de volver a intentarlo.",
      },
    ],
    ["datos", { text: "La API ha rechazado los datos. Vuelve a intentarlo.", rejected: true, lead: "No se ha guardado nada." }],
  ]),
  saved: new Map<string, SavedNotice>([
    ["revision", { text: "Solicitud en revisión. Queda en el rastro con tu cuenta." }],
    ["aceptada", { text: "Solicitud aceptada y enlazada al cambio del historial. El contacto se ha borrado." }],
    ["rechazada", { text: "Solicitud rechazada con la nota editorial. El dato no cambia y el contacto se ha borrado." }],
  ]),
};

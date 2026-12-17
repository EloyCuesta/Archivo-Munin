import "server-only";
import { apiUrl } from "./api";
import { readSessionToken } from "./session";

/**
 * Las llamadas del panel a las rutas privadas de la API (`/panel/*`, D-24 y D-25), con el token de
 * la cookie en `Authorization: Bearer` y sin caché: lo que se edita se lee siempre de la base.
 */

/** El estado de un partido o una persona. */
export type PanelStatus = "draft" | "published";

/** El estado de una cita: además, retirada, que ya no se ve en la web y no tiene vuelta atrás (D-25). */
export type PanelStatementStatus = PanelStatus | "retired";

export type RevisionAction = "created" | "edited" | "published" | "corrected" | "retired";

/**
 * Un cambio del historial (D-25): quién lo hizo, cuándo, el motivo de una corrección o una
 * retirada, y cada campo que cambió con su valor antes y después, tal como lo guardó la API.
 */
export type PanelRevision = {
  id: number;
  action: RevisionAction;
  /** El nombre de la cuenta del panel que hizo el cambio. */
  account: string;
  reason: string | null;
  changes: Record<string, { before: unknown; after: unknown }>;
  createdAt: string;
  /** La solicitud de rectificación aceptada a la que responde este cambio, si hay una (T21, D-43). */
  rectificationRequestId: number | null;
};

/** La fuente de un partido o una persona, como la devuelve la API. */
export type PanelSource = {
  url: string;
  title: string;
  publisher: string | null;
  publishedOn: string | null;
  accessedOn: string;
  isDemo: boolean;
};

export type PanelPartySummary = {
  id: number;
  slug: string;
  name: string;
  shortName: string | null;
  status: PanelStatus;
  isDemo: boolean;
  updatedAt: string;
};

export type PanelParty = PanelPartySummary & {
  source: PanelSource | null;
  reference: string | null;
  /** Del cambio más reciente al más antiguo. */
  revisions: PanelRevision[];
};

export type PanelPersonSummary = {
  id: number;
  slug: string;
  fullName: string;
  status: PanelStatus;
  isDemo: boolean;
  updatedAt: string;
};

export type PanelPerson = PanelPersonSummary & {
  source: PanelSource | null;
  reference: string | null;
  /** Del cambio más reciente al más antiguo. */
  revisions: PanelRevision[];
};

/** Quién dijo una cita. Si está en borrador, la cita no se ve en la web aunque esté publicada (D-24). */
export type PanelStatementPerson = {
  id: number;
  slug: string;
  fullName: string;
  status: PanelStatus;
  isDemo: boolean;
};

export type PanelStatementSummary = {
  id: number;
  person: PanelStatementPerson;
  text: string;
  /** El día en que se dijo, AAAA-MM-DD. */
  statedOn: string;
  status: PanelStatementStatus;
  isDemo: boolean;
  updatedAt: string;
};

export type PanelStatement = PanelStatementSummary & {
  source: PanelSource | null;
  reference: string | null;
  /** Los nombres de sus temas del archivo. Aún no se asignan desde el panel. */
  topics: string[];
  /** Del cambio más reciente al más antiguo. */
  revisions: PanelRevision[];
};

/** La fuente tal como la envía el formulario: las fechas, en AAAA-MM-DD; lo vacío, vacío. */
export type SourceInput = {
  url: string;
  title: string;
  publisher: string;
  publishedOn: string;
  accessedOn: string;
};

/**
 * Lo que acompaña a un guardado (D-25): el motivo, que hace falta para corregir algo publicado, y
 * la versión que leyó el formulario (`updatedAt`). Si otra petición ha cambiado el registro
 * desde entonces, la API responde 409 y no guarda nada.
 */
type Revisable = {
  reason?: string;
  updatedAt?: string;
};

export type PartyInput = Revisable & {
  name: string;
  shortName: string;
  slug?: string;
  source?: SourceInput;
  reference?: string;
};

export type PersonInput = Revisable & {
  fullName: string;
  slug?: string;
  source?: SourceInput;
  reference?: string;
};

export type StatementInput = Revisable & {
  /** Null si el formulario no trae un número válido: la API lo rechaza como el que falta. */
  personId: number | null;
  text: string;
  statedOn: string;
  source?: SourceInput;
  reference?: string;
};

/** «Retirar»: el motivo es obligatorio. */
export type RetireInput = {
  reason: string;
  updatedAt?: string;
};

export type PanelResult<T> =
  | { kind: "ok"; data: T }
  /** La API rechaza los datos (400): los campos con problemas, como los nombra la API. */
  | { kind: "invalid"; fields: string[] }
  | { kind: "not-found" }
  /** Otra petición ha cambiado el registro desde que esta lo leyó (409): no se ha guardado nada. */
  | { kind: "conflict" }
  /** No hay sesión, o la API dice que ya no vale: hay que volver a entrar. */
  | { kind: "unauthorized" }
  /** La API no responde o da un error: no se sabe qué ha pasado. */
  | { kind: "unavailable" };

async function request<T>(path: string, method = "GET", body?: unknown): Promise<PanelResult<T>> {
  const token = await readSessionToken();
  if (token === undefined) {
    return { kind: "unauthorized" };
  }

  let response: Response;
  try {
    response = await fetch(apiUrl(path), {
      method,
      headers: {
        Authorization: `Bearer ${token}`,
        ...(body === undefined ? {} : { "Content-Type": "application/json" }),
      },
      body: body === undefined ? undefined : JSON.stringify(body),
      cache: "no-store",
      signal: AbortSignal.timeout(10000),
    });
  } catch (error) {
    console.error(`El panel no ha podido llamar a ${method} ${path}:`, error);
    return { kind: "unavailable" };
  }

  if (response.status === 401) {
    return { kind: "unauthorized" };
  }
  if (response.status === 404) {
    return { kind: "not-found" };
  }
  if (response.status === 409) {
    return { kind: "conflict" };
  }
  if (response.status === 400) {
    const problem = (await response.json().catch(() => null)) as { errors?: Record<string, unknown> } | null;
    return { kind: "invalid", fields: Object.keys(problem?.errors ?? {}) };
  }
  if (!response.ok) {
    console.error(`El panel no ha podido llamar a ${method} ${path}: la API ha respondido ${response.status}.`);
    return { kind: "unavailable" };
  }
  try {
    return { kind: "ok", data: (await response.json()) as T };
  } catch (error) {
    console.error(`El panel no ha podido leer la respuesta de ${method} ${path}:`, error);
    return { kind: "unavailable" };
  }
}

/**
 * El cuerpo de «publicar»: la versión que se acaba de guardar. Si otra petición cambia el registro
 * entre el guardado y la publicación, la API responde 409 en lugar de publicar lo que no se ha
 * revisado.
 */
const publishBody = (updatedAt: string) => ({ updatedAt });

export const listPanelParties = () => request<PanelPartySummary[]>("/panel/parties");
export const getPanelParty = (id: number) => request<PanelParty>(`/panel/parties/${id}`);
/** Sin id, crea un borrador; con id, guarda los cambios. */
export const savePanelParty = (id: number | null, input: PartyInput) =>
  request<PanelParty>(id === null ? "/panel/parties" : `/panel/parties/${id}`, id === null ? "POST" : "PUT", input);
export const publishPanelParty = (id: number, updatedAt: string) =>
  request<PanelParty>(`/panel/parties/${id}/publish`, "POST", publishBody(updatedAt));

export const listPanelPeople = () => request<PanelPersonSummary[]>("/panel/people");
export const getPanelPerson = (id: number) => request<PanelPerson>(`/panel/people/${id}`);
/** Sin id, crea un borrador; con id, guarda los cambios. */
export const savePanelPerson = (id: number | null, input: PersonInput) =>
  request<PanelPerson>(id === null ? "/panel/people" : `/panel/people/${id}`, id === null ? "POST" : "PUT", input);
export const publishPanelPerson = (id: number, updatedAt: string) =>
  request<PanelPerson>(`/panel/people/${id}/publish`, "POST", publishBody(updatedAt));

export const listPanelStatements = () => request<PanelStatementSummary[]>("/panel/statements");
export const getPanelStatement = (id: number) => request<PanelStatement>(`/panel/statements/${id}`);
/** Sin id, crea un borrador; con id, guarda los cambios, que en una cita publicada son una corrección. */
export const savePanelStatement = (id: number | null, input: StatementInput) =>
  request<PanelStatement>(
    id === null ? "/panel/statements" : `/panel/statements/${id}`,
    id === null ? "POST" : "PUT",
    input,
  );
export const publishPanelStatement = (id: number, updatedAt: string) =>
  request<PanelStatement>(`/panel/statements/${id}/publish`, "POST", publishBody(updatedAt));
/** Retira la cita: deja de verse en la web y no tiene vuelta atrás (D-25). */
export const retirePanelStatement = (id: number, input: RetireInput) =>
  request<PanelStatement>(`/panel/statements/${id}/retire`, "POST", input);

export type PanelPolicy = {
  policy: import("./policies").Policy;
  status: "draft" | "published" | "retired";
  version: number;
  valid: boolean;
  history: {
    version: number;
    reason: string;
    summary: string;
    accountId: number;
    changedAt: string;
    status: string;
    /** La solicitud de rectificación aceptada a la que responde, si hay una (T21, D-43). */
    rectificationRequestId: number | null;
  }[];
};

export const listPanelPolicies = () => request<PanelPolicy[]>("/panel/policies");
export const savePolicy = (id: number | null, input: object) =>
  request<{ id: number; version: number }>(id === null ? "/panel/policies" : "/panel/policies/" + id, "POST", input);

/** A qué se refiere un concepto económico (T17): la institución y el cargo de la norma, o el cargo de una persona. */
export type PanelConceptScope = {
  institutionId: number | null;
  institution: string;
  role: string | null;
  positionId: number | null;
  /** «Diputada · XV legislatura». */
  position: string | null;
  personSlug: string | null;
  person: string | null;
  /** Lo declarado o pagado a una persona en borrador no se ve en la web aunque esté publicado. */
  personStatus: PanelStatus | null;
};

export type PanelEconomicConceptSummary = {
  id: number;
  name: string;
  nature: import("./economic-concepts").AmountNature;
  scope: PanelConceptScope;
  /** Null si la fuente no da la cuantía: nunca 0. */
  amount: number | null;
  currency: string | null;
  unit: import("./economic-concepts").AmountUnit | null;
  startsOn: string | null;
  endsOn: string | null;
  status: PanelStatementStatus;
  isDemo: boolean;
  /** Sube con cada cambio: es la versión que envía el formulario. */
  version: number;
};

export type PanelEconomicConcept = PanelEconomicConceptSummary & {
  source: PanelSource;
  reference: string | null;
  /** Del cambio más reciente al más antiguo. */
  revisions: PanelRevision[];
};

export type PanelConceptOptions = {
  institutions: { id: number; name: string; isDemo: boolean }[];
  positions: {
    id: number;
    person: string;
    title: string;
    legislature: string;
    institution: string;
    startsOn: string | null;
    endsOn: string | null;
    isDemo: boolean;
  }[];
};

export type EconomicConceptInput = {
  name: string;
  nature: string;
  institutionId: number | null;
  role: string;
  positionId: number | null;
  /** Vacío si la fuente no da la cuantía. */
  amount: string;
  currency: string;
  unit: string;
  startsOn: string;
  endsOn: string;
  source: SourceInput;
  reference: string;
  reason?: string;
  /** La versión que leyó el formulario; en un alta, ninguna. */
  version?: number;
};

export const listPanelConcepts = () => request<PanelEconomicConceptSummary[]>("/panel/economic-concepts");
export const getPanelConceptOptions = () => request<PanelConceptOptions>("/panel/economic-concepts/options");
export const getPanelConcept = (id: number) => request<PanelEconomicConcept>(`/panel/economic-concepts/${id}`);
/** Sin id, crea un borrador; con id, guarda los cambios, que en uno publicado son una corrección. */
export const savePanelConcept = (id: number | null, input: EconomicConceptInput) =>
  request<PanelEconomicConcept>(
    id === null ? "/panel/economic-concepts" : `/panel/economic-concepts/${id}`,
    id === null ? "POST" : "PUT",
    input,
  );
/** Publica con la versión recién guardada: hace falta una fuente que no sea de demostración. */
export const publishPanelConcept = (id: number, version: number) =>
  request<PanelEconomicConcept>(`/panel/economic-concepts/${id}/publish`, "POST", { version });
/** Retira el concepto con un motivo: deja de verse en la web y no tiene vuelta atrás. */
export const retirePanelConcept = (id: number, input: { reason: string; version: number }) =>
  request<PanelEconomicConcept>(`/panel/economic-concepts/${id}/retire`, "POST", input);

/** La persona de una declaración de bienes (T20), con su estado: en borrador no se ve en la web. */
export type PanelAssetPerson = { id: number; slug: string; fullName: string; status: "draft" | "published" };

/** Una declaración de bienes en la lista del panel (T20). Llegan con `cargar-bienes`, en borrador. */
export type PanelAssetDeclarationSummary = {
  id: number;
  person: PanelAssetPerson;
  declaredOn: string;
  reason: import("./asset-declarations").AssetDeclarationReason | null;
  sourceUrl: string;
  itemCount: number;
  status: PanelStatementStatus;
  isDemo: boolean;
  /** El control de concurrencia: un entero que sube con cada cambio (D-39). */
  version: number;
};

/** Una declaración de bienes en el panel, con sus partidas, su fuente y su historial. */
export type PanelAssetDeclaration = Omit<PanelAssetDeclarationSummary, "sourceUrl" | "itemCount"> & {
  source: PanelSource;
  reference: string | null;
  items: import("./asset-declarations").PublicAssetItem[];
  revisions: PanelRevision[];
};

export const listPanelAssetDeclarations = () =>
  request<PanelAssetDeclarationSummary[]>("/panel/asset-declarations");
export const getPanelAssetDeclaration = (id: number) =>
  request<PanelAssetDeclaration>(`/panel/asset-declarations/${id}`);
/** Publica la declaración: 400 si su fuente es de demostración, 409 si la versión no es la actual o está retirada. */
export const publishPanelAssetDeclaration = (id: number, version: number) =>
  request<PanelAssetDeclaration>(`/panel/asset-declarations/${id}/publish`, "POST", { version });
/** Retira la declaración con un motivo: deja de verse en la web y no tiene vuelta atrás. */
export const retirePanelAssetDeclaration = (id: number, input: { reason: string; version: number }) =>
  request<PanelAssetDeclaration>(`/panel/asset-declarations/${id}/retire`, "POST", input);

/** En qué punto está una solicitud de rectificación (T21, D-43). */
export type RectificationStatus = "received" | "in-review" | "accepted" | "rejected";

/** El dato de una solicitud, con el id de su registro en el panel y su estado. */
export type PanelRectificationTarget = import("./rectifications").RectificationTarget & {
  recordId: number;
  status: PanelStatementStatus;
};

export type PanelRectificationSummary = {
  id: number;
  status: RectificationStatus;
  target: PanelRectificationTarget;
  receivedAt: string;
  updatedAt: string;
};

/**
 * Un cambio del historial que corrige o retira el dato: de `revisions` («revision») o, en una
 * posición, de `policy_revisions` («policy-revision»).
 */
export type RectificationChange = {
  source: "revision" | "policy-revision";
  id: number;
  action: "corrected" | "retired";
  account: string;
  reason: string | null;
  createdAt: string;
};

/** Una solicitud en su página: lo enviado, el contacto mientras esté abierta, el rastro y los cambios que se pueden enlazar. */
export type PanelRectification = PanelRectificationSummary & {
  reason: string;
  evidenceUrl: string | null;
  /** Null si no lo dejó o si la solicitud ya está resuelta: se borra al resolverla. */
  contact: string | null;
  editorialNote: string | null;
  appliedChange: RectificationChange | null;
  events: { status: RectificationStatus; account: string | null; note: string | null; createdAt: string }[];
  /** Solo mientras está abierta. */
  candidates: RectificationChange[];
  version: number;
};

export const listPanelRectifications = () => request<PanelRectificationSummary[]>("/panel/rectifications");
export const getPanelRectification = (id: number) => request<PanelRectification>(`/panel/rectifications/${id}`);
/** De recibida a en revisión. */
export const reviewPanelRectification = (id: number, version: number) =>
  request<PanelRectification>(`/panel/rectifications/${id}/review`, "POST", { version });
/** Acepta enlazando la corrección o la retirada ya hecha con el flujo de siempre. */
export const acceptPanelRectification = (
  id: number,
  input: { version: number; note: string; change: { source: string; id: number } | null },
) => request<PanelRectification>(`/panel/rectifications/${id}/accept`, "POST", input);
/** Rechaza con una nota: el dato no cambia. */
export const rejectPanelRectification = (id: number, input: { version: number; note: string }) =>
  request<PanelRectification>(`/panel/rectifications/${id}/reject`, "POST", input);

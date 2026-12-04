import "server-only";
import { apiUrl } from "./api";
import { readSessionToken } from "./session";

/**
 * Las llamadas del panel a las rutas privadas de la API (`/panel/*`, D-22), con el token de la
 * cookie en `Authorization: Bearer` y sin caché: lo que se edita se lee siempre de la base.
 */

export type PanelStatus = "draft" | "published";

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
};

/** La fuente tal como la envía el formulario: las fechas, en AAAA-MM-DD; lo vacío, vacío. */
export type SourceInput = {
  url: string;
  title: string;
  publisher: string;
  publishedOn: string;
  accessedOn: string;
};

export type PartyInput = {
  name: string;
  shortName: string;
  slug?: string;
  source?: SourceInput;
  reference?: string;
};

export type PersonInput = {
  fullName: string;
  slug?: string;
  source?: SourceInput;
  reference?: string;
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

export const listPanelParties = () => request<PanelPartySummary[]>("/panel/parties");
export const getPanelParty = (id: number) => request<PanelParty>(`/panel/parties/${id}`);
/** Sin id, crea un borrador; con id, guarda los cambios. */
export const savePanelParty = (id: number | null, input: PartyInput) =>
  request<PanelParty>(id === null ? "/panel/parties" : `/panel/parties/${id}`, id === null ? "POST" : "PUT", input);
export const publishPanelParty = (id: number) => request<PanelParty>(`/panel/parties/${id}/publish`, "POST");

export const listPanelPeople = () => request<PanelPersonSummary[]>("/panel/people");
export const getPanelPerson = (id: number) => request<PanelPerson>(`/panel/people/${id}`);
/** Sin id, crea un borrador; con id, guarda los cambios. */
export const savePanelPerson = (id: number | null, input: PersonInput) =>
  request<PanelPerson>(id === null ? "/panel/people" : `/panel/people/${id}`, id === null ? "POST" : "PUT", input);
export const publishPanelPerson = (id: number) => request<PanelPerson>(`/panel/people/${id}/publish`, "POST");

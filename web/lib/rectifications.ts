import "server-only";
import { apiUrl } from "./api";

/**
 * La vía pública de rectificación (T21, D-43): describir el dato afectado y enviar una solicitud.
 * Se pide sin caché: el dato puede haberse retirado entre una visita y otra. Nada de lo enviado
 * vuelve en la respuesta.
 */

/** Los tipos de dato que admiten una solicitud, como los nombra la API. */
export type RectificationKind = "statement" | "policy" | "economic-concept" | "asset-declaration" | "person" | "party";

/** Los mismos, como van en la URL de la web (`/rectificar?tipo=cita&ref=12`). */
const kindsByType = new Map<string, RectificationKind>([
  ["cita", "statement"],
  ["posicion", "policy"],
  ["importe", "economic-concept"],
  ["bienes", "asset-declaration"],
  ["persona", "person"],
  ["partido", "party"],
]);

const typesByKind = new Map<RectificationKind, string>([...kindsByType].map(([type, kind]) => [kind, type]));

/** El tipo de la URL de la web traducido al de la API, o null si no es ninguno. */
export function kindOfType(type: string): RectificationKind | null {
  return kindsByType.get(type) ?? null;
}

/**
 * El enlace «Solicitar rectificación» de un dato: su tipo y su número o enlace público. No lleva
 * nada más: el formulario pide a la API qué dato es.
 */
export function rectificationHref(kind: RectificationKind, ref: string | number): string {
  const query = new URLSearchParams({ tipo: typesByKind.get(kind)!, ref: String(ref) });
  return `/rectificar?${query.toString()}`;
}

/** De quién es el dato: una persona, un partido o una institución (un baremo). */
export type RectificationSubject = { kind: "person" | "party" | "institution"; slug: string; name: string };

/** El dato afectado, tal como lo describe `GET /rectifications/target`. */
export type RectificationTarget = {
  kind: RectificationKind;
  ref: string;
  subject: RectificationSubject;
  /** La fecha de una cita o una declaración, el inicio de una posición o de un importe. */
  date: string | null;
  /** El tema de una posición o el concepto de un importe. */
  name: string | null;
  /** El texto de una cita o el resumen de una posición, recortado. */
  excerpt: string | null;
  isDemo: boolean;
};

export type TargetOutcome =
  | { kind: "ok"; target: RectificationTarget }
  /** No existe, no está publicado o el enlace no es válido: la API no distingue. */
  | { kind: "not-found" }
  | { kind: "unavailable" };

export async function getRectificationTarget(kind: RectificationKind, ref: string): Promise<TargetOutcome> {
  const query = new URLSearchParams({ kind, ref });
  try {
    const response = await fetch(apiUrl(`/rectifications/target?${query.toString()}`), {
      cache: "no-store",
      signal: AbortSignal.timeout(10000),
    });
    if (response.status === 404 || response.status === 400) {
      return { kind: "not-found" };
    }
    if (!response.ok) {
      console.error(`La API ha respondido ${response.status} al describir el dato de una solicitud.`);
      return { kind: "unavailable" };
    }
    return { kind: "ok", target: (await response.json()) as RectificationTarget };
  } catch (error) {
    console.error("No se ha podido pedir a la API el dato de una solicitud:", error);
    return { kind: "unavailable" };
  }
}

/** Lo que envía el formulario. `website` es el campo trampa: una persona lo deja vacío. */
export type RectificationInput = {
  kind: RectificationKind;
  ref: string;
  reason: string;
  evidenceUrl: string;
  contact: string;
  website: string;
};

export type SubmitOutcome =
  | { kind: "received" }
  /** Datos que no valen (400): las claves de `errors`, como las nombra la API. */
  | { kind: "invalid"; fields: string[] }
  /** El dato ya no se ve en la web (404). */
  | { kind: "not-found" }
  /** El envío no cabe (413). */
  | { kind: "too-large" }
  /** Demasiados envíos en poco tiempo (429). */
  | { kind: "too-many" }
  | { kind: "unavailable" };

export async function submitRectification(input: RectificationInput): Promise<SubmitOutcome> {
  let response: Response;
  try {
    response = await fetch(apiUrl("/rectifications"), {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(input),
      cache: "no-store",
      signal: AbortSignal.timeout(10000),
    });
  } catch (error) {
    console.error("No se ha podido enviar una solicitud de rectificación a la API:", error);
    return { kind: "unavailable" };
  }

  switch (response.status) {
    case 202:
      return { kind: "received" };
    case 400: {
      const problem = (await response.json().catch(() => null)) as { errors?: Record<string, unknown> } | null;
      return { kind: "invalid", fields: Object.keys(problem?.errors ?? {}) };
    }
    case 404:
      return { kind: "not-found" };
    case 413:
      return { kind: "too-large" };
    case 429:
      return { kind: "too-many" };
    default:
      console.error(`La API ha respondido ${response.status} a una solicitud de rectificación.`);
      return { kind: "unavailable" };
  }
}

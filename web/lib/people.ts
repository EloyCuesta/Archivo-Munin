import { cacheLife, cacheTag } from "next/cache";
import { apiUrl } from "@/lib/api";
import { directoryCacheTag } from "@/lib/directory-cache";
import type { PublicTopic } from "@/lib/topics";

/** La fuente de un dato publicado, como la devuelve GET /people/{slug} (docs/api.md). */
export type PublicSource = {
  url: string;
  title: string;
  publisher: string | null;
  publishedOn: string | null;
  accessedOn: string;
  /** La última actualización de los datos según la institución, si la da (D-28). */
  lastUpdatedOn: string | null;
  isDemo: boolean;
};

export type PublicParty = {
  slug: string;
  name: string;
  shortName: string | null;
  isDemo: boolean;
};

export type PublicParliamentaryGroup = {
  name: string;
  shortName: string | null;
  /** La institución del grupo, por ejemplo «Congreso de los Diputados». */
  institution: string;
  /** La legislatura del grupo, por ejemplo «XV legislatura». */
  legislature: string;
  isDemo: boolean;
};

/**
 * El grupo o el partido en la fecha de un acto: la pertenencia que lo acredita, o el motivo
 * por el que no se atribuye (no consta ninguna, o constan varias a la vez).
 */
export type PublicAffiliation =
  | { status: "documented"; membership: PublicMembership }
  | { status: "missing"; membership: null }
  | { status: "conflict"; membership: null };

export type PublicStatement = {
  id: number;
  text: string;
  statedOn: string;
  reference: string | null;
  isDemo: boolean;
  source: PublicSource;
  /** El grupo que tenía la persona el día de la cita. */
  parliamentaryGroup: PublicAffiliation;
  /** El partido que tenía la persona el día de la cita. */
  party: PublicAffiliation;
  /** Sus temas, por orden alfabético. Puede no tener ninguno. */
  topics: PublicTopic[];
  /**
   * El día (hora peninsular) de su última corrección en el archivo, AAAA-MM-DD, o null si no se ha
   * corregido desde que se publicó. El motivo y lo que cambió quedan en el historial del panel (D-25).
   */
  correctedOn: string | null;
};

/** Un cargo con su periodo. Una fecha null es que no consta en la fuente. */
export type PublicPosition = {
  title: string;
  institution: string;
  /** El identificador de la institución, el del filtro de GET /people (CAN01). */
  institutionSlug: string;
  legislature: string;
  startsOn: string | null;
  endsOn: string | null;
  reference: string | null;
  isDemo: boolean;
  source: PublicSource;
};

type MembershipPeriod = {
  startsOn: string | null;
  endsOn: string | null;
  reference: string | null;
  isDemo: boolean;
  source: PublicSource;
};

/** La pertenencia a un partido o a un grupo parlamentario, con su periodo. */
export type PublicMembership =
  | (MembershipPeriod & { kind: "party"; party: PublicParty; parliamentaryGroup: null })
  | (MembershipPeriod & { kind: "group"; party: null; parliamentaryGroup: PublicParliamentaryGroup });

/** Una persona en un listado (GET /people), con lo justo para enlazar su ficha. */
export type PublicPersonSummary = {
  slug: string;
  fullName: string;
  isDemo: boolean;
};

export type PublicPerson = {
  slug: string;
  fullName: string;
  isDemo: boolean;
  /** La fuente que acredita el nombre (D-24), con su referencia. */
  source: PublicSource | null;
  reference: string | null;
  positions: PublicPosition[];
  memberships: PublicMembership[];
  statements: PublicStatement[];
};

/** Etiqueta de caché de la ficha de una persona. Además lleva `directorio`, que invalida el panel. */
export function personCacheTag(slug: string): string {
  return `persona:${slug}`;
}

/** Etiqueta de caché del listado de personas. Además lleva `directorio`, que invalida el panel. */
export const peopleCacheTag = "personas";

/**
 * Todas las personas con ficha, por orden alfabético. Se guarda en caché unos minutos.
 * Si la API falla, lanza un error (no se guarda en caché).
 */
export async function listPeople(): Promise<PublicPersonSummary[]> {
  "use cache";
  cacheLife("minutes");
  cacheTag(peopleCacheTag, directoryCacheTag);

  const response = await fetch(apiUrl("/people"), { signal: AbortSignal.timeout(5000) });
  if (!response.ok) {
    throw new Error(`La API respondió ${response.status} al pedir el listado de personas.`);
  }
  return (await response.json()) as PublicPersonSummary[];
}

/**
 * La ficha pública de una persona, o null si no existe.
 * Se guarda en caché unos minutos para que la página pueda decidir el 404 antes de
 * empezar a responder. Si la API falla, lanza un error (no se guarda en caché).
 */
export async function getPerson(slug: string): Promise<PublicPerson | null> {
  "use cache";
  cacheLife("minutes");
  cacheTag(personCacheTag(slug), directoryCacheTag);

  const response = await fetch(apiUrl(`/people/${encodeURIComponent(slug)}`), {
    signal: AbortSignal.timeout(5000),
  });
  if (response.status === 404) {
    return null;
  }
  if (!response.ok) {
    throw new Error(`La API respondió ${response.status} al pedir la persona «${slug}».`);
  }
  return (await response.json()) as PublicPerson;
}

/** Los filtros del listado de personas: la cámara (su identificador) y un día AAAA-MM-DD. */
export type PeopleFilters = { institution: string; on: string };

/**
 * Las personas con un cargo en esa institución o que cubre ese día (GET /people con
 * `institution` y `on`, CAN01). Sin caché: depende de la URL. "invalid" si la API rechaza un
 * filtro; si falla, lanza un error.
 */
export async function filterPeople(filters: PeopleFilters): Promise<PublicPersonSummary[] | "invalid"> {
  const query = new URLSearchParams();
  if (filters.institution) {
    query.set("institution", filters.institution);
  }
  if (filters.on) {
    query.set("on", filters.on);
  }
  const response = await fetch(apiUrl(`/people?${query}`), { cache: "no-store", signal: AbortSignal.timeout(5000) });
  if (response.status === 400) {
    return "invalid";
  }
  if (!response.ok) {
    throw new Error(`La API respondió ${response.status} al filtrar el listado de personas.`);
  }
  return (await response.json()) as PublicPersonSummary[];
}

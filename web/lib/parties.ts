import { cacheLife, cacheTag } from "next/cache";
import { apiUrl } from "@/lib/api";
import { directoryCacheTag } from "@/lib/directory-cache";
import type { PublicParty, PublicPersonSummary, PublicSource } from "@/lib/people";

/** Un periodo de pertenencia a un partido, con su fuente. Una fecha null es que no consta. */
export type PublicMembershipPeriod = {
  startsOn: string | null;
  endsOn: string | null;
  reference: string | null;
  isDemo: boolean;
  source: PublicSource;
};

/**
 * Una persona cuya pertenencia al partido consta en la fuente oficial de su cargo, con cada
 * uno de sus periodos. No es una afiliación (D-18).
 */
export type PublicPartyPerson = {
  person: PublicPersonSummary;
  periods: PublicMembershipPeriod[];
};

/**
 * La ficha pública de un partido, como la devuelve GET /parties/{slug} (docs/api.md).
 * `source` y `reference` acreditan el nombre y las siglas (D-22).
 */
export type PublicPartyDetail = PublicParty & {
  source: PublicSource | null;
  reference: string | null;
  people: PublicPartyPerson[];
};

/** Etiqueta de caché de la ficha de un partido. */
export function partyCacheTag(slug: string): string {
  return `partido:${slug}`;
}

/** Etiqueta de caché del listado de partidos. */
export const partiesCacheTag = "partidos";

/**
 * Todos los partidos, por orden alfabético. Se guarda en caché unos minutos.
 * Si la API falla, lanza un error (no se guarda en caché).
 */
export async function listParties(): Promise<PublicParty[]> {
  "use cache";
  cacheLife("minutes");
  cacheTag(partiesCacheTag, directoryCacheTag);

  const response = await fetch(apiUrl("/parties"), { signal: AbortSignal.timeout(5000) });
  if (!response.ok) {
    throw new Error(`La API respondió ${response.status} al pedir el listado de partidos.`);
  }
  return (await response.json()) as PublicParty[];
}

/**
 * La ficha pública de un partido, o null si no existe. Como la de una persona
 * (`getPerson`), se guarda en caché para que la página decida el 404 antes de responder.
 * Si la API falla, lanza un error (no se guarda en caché).
 */
export async function getParty(slug: string): Promise<PublicPartyDetail | null> {
  "use cache";
  cacheLife("minutes");
  cacheTag(partyCacheTag(slug), directoryCacheTag);

  const response = await fetch(apiUrl(`/parties/${encodeURIComponent(slug)}`), {
    signal: AbortSignal.timeout(5000),
  });
  if (response.status === 404) {
    return null;
  }
  if (!response.ok) {
    throw new Error(`La API respondió ${response.status} al pedir el partido «${slug}».`);
  }
  return (await response.json()) as PublicPartyDetail;
}

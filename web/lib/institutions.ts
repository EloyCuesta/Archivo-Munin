import { cacheLife, cacheTag } from "next/cache";
import { apiUrl } from "@/lib/api";
import { directoryCacheTag } from "@/lib/directory-cache";
import type { PublicParty, PublicPersonSummary, PublicSource } from "@/lib/people";

/** Una institución en un listado (GET /institutions, docs/api.md). */
export type PublicInstitutionSummary = {
  slug: string;
  name: string;
  shortName: string | null;
  /** «state» (estatal) o «regional» (autonómica), D-31. */
  scope: "state" | "regional";
  /** El territorio de una institución autonómica, por ejemplo «Cantabria». */
  territory: string | null;
  isDemo: boolean;
};

/** El partido de la lista de un grupo según su fuente (D-32). No es una afiliación. */
export type PublicGroupParty = {
  party: PublicParty;
  reference: string | null;
  isDemo: boolean;
  source: PublicSource;
};

/** Un grupo parlamentario con su periodo y su fuente (CAN02). */
export type PublicInstitutionGroup = {
  name: string;
  shortName: string | null;
  startsOn: string | null;
  endsOn: string | null;
  reference: string | null;
  isDemo: boolean;
  source: PublicSource | null;
  /** Solo los partidos publicados. */
  parties: PublicGroupParty[];
  /** Cuántos vínculos tienen el partido en borrador: constan, pero no se muestran (D-24). */
  unpublishedParties: number;
};

export type PublicInstitutionLegislature = {
  name: string;
  startsOn: string;
  endsOn: string | null;
  reference: string | null;
  isDemo: boolean;
  source: PublicSource | null;
  groups: PublicInstitutionGroup[];
};

/** Un cargo en la institución, con su periodo. */
export type PublicInstitutionPosition = {
  title: string;
  legislature: string;
  startsOn: string | null;
  endsOn: string | null;
  reference: string | null;
  isDemo: boolean;
  source: PublicSource;
};

export type PublicInstitutionPerson = {
  person: PublicPersonSummary;
  positions: PublicInstitutionPosition[];
};

export type PublicInstitutionDetail = PublicInstitutionSummary & {
  source: PublicSource | null;
  reference: string | null;
  legislatures: PublicInstitutionLegislature[];
  /** Las personas publicadas con un cargo en esta institución, y solo en ella. */
  people: PublicInstitutionPerson[];
};

/** Etiqueta de caché de las instituciones. Además llevan `directorio`, que invalida el panel. */
export const institutionsCacheTag = "instituciones";

/** Las instituciones autonómicas, por nombre (ver listInstitutions). */
export async function listRegionalInstitutions(): Promise<PublicInstitutionSummary[]> {
  return listInstitutions("regional");
}

/**
 * Las instituciones, por nombre; con `scope`, solo las de ese ámbito. Se guarda en caché unos
 * minutos. Si la API falla, lanza un error (no se guarda en caché).
 */
export async function listInstitutions(scope?: "state" | "regional"): Promise<PublicInstitutionSummary[]> {
  "use cache";
  cacheLife("minutes");
  cacheTag(institutionsCacheTag, directoryCacheTag);

  const path = scope ? `/institutions?scope=${scope}` : "/institutions";
  const response = await fetch(apiUrl(path), { signal: AbortSignal.timeout(5000) });
  if (!response.ok) {
    throw new Error(`La API respondió ${response.status} al pedir las instituciones.`);
  }
  return (await response.json()) as PublicInstitutionSummary[];
}

/**
 * La ficha de una institución, o null si no existe. Se guarda en caché unos minutos.
 * Si la API falla, lanza un error (no se guarda en caché).
 */
export async function getInstitution(slug: string): Promise<PublicInstitutionDetail | null> {
  "use cache";
  cacheLife("minutes");
  cacheTag(institutionsCacheTag, directoryCacheTag);

  const response = await fetch(apiUrl(`/institutions/${encodeURIComponent(slug)}`), {
    signal: AbortSignal.timeout(5000),
  });
  if (response.status === 404) {
    return null;
  }
  if (!response.ok) {
    throw new Error(`La API respondió ${response.status} al pedir la institución «${slug}».`);
  }
  return (await response.json()) as PublicInstitutionDetail;
}

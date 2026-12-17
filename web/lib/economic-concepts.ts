import { cacheLife, cacheTag } from "next/cache";
import { apiUrl } from "@/lib/api";
import { directoryCacheTag } from "@/lib/directory-cache";
import type { PublicPersonSummary, PublicSource } from "@/lib/people";

/**
 * La naturaleza de la cifra (D-38): baremo (lo que corresponde al cargo según la norma), cifra
 * declarada por la persona o pago documentado. Dos cifras iguales de distinta naturaleza no son el
 * mismo dato.
 */
export type AmountNature = "scale" | "declared" | "paid";

/** A qué se refiere el importe. Importes de distinta unidad no se suman. */
export type AmountUnit = "monthly" | "yearly" | "daily" | "perSession" | "perKilometre" | "oneOff";

/** Un concepto económico publicado (GET /economic-concepts, docs/api.md). */
export type PublicEconomicConcept = {
  id: number;
  /** El concepto como lo nombra la fuente. */
  name: string;
  nature: AmountNature;
  /** La institución donde rige el baremo, o la del cargo de la persona. */
  institution: { slug: string; name: string; shortName: string | null; isDemo: boolean };
  /** En un baremo, el cargo como lo nombra la norma. */
  role: string | null;
  /** En una cifra declarada o un pago, el cargo de la persona. */
  position: {
    title: string;
    legislature: string;
    startsOn: string | null;
    endsOn: string | null;
    person: PublicPersonSummary;
  } | null;
  /** Null si la fuente no da la cuantía: nunca 0. */
  amount: number | null;
  /** ISO 4217; llega si y solo si hay importe. */
  currency: string | null;
  unit: AmountUnit | null;
  startsOn: string | null;
  endsOn: string | null;
  source: PublicSource;
  reference: string | null;
  isDemo: boolean;
};

/**
 * Las tres categorías con el texto del glosario (docs/glosario.md). La web las explica con estas
 * palabras, siempre las mismas.
 */
export const natureLabels: Record<AmountNature, { name: string; meaning: string }> = {
  scale: { name: "Baremo", meaning: "Cuantía que corresponde a un cargo según la norma, no a una persona concreta" },
  declared: { name: "Cifra declarada", meaning: "Importe que declara la propia persona" },
  paid: { name: "Pago documentado", meaning: "Importe que consta pagado en un documento" },
};

/** Cómo se lee la unidad tras un importe: «1.000,00 € al mes». */
export const unitLabels: Record<AmountUnit, string> = {
  monthly: "al mes",
  yearly: "al año",
  daily: "al día",
  perSession: "por sesión",
  perKilometre: "por kilómetro",
  oneOff: "pago puntual",
};

/** Un importe en su moneda, como se escribe en España: «1000,00 €», «0,26 €». */
export function formatAmount(amount: number, currency: string): string {
  return new Intl.NumberFormat("es-ES", { style: "currency", currency, minimumFractionDigits: 2 }).format(amount);
}

/** Etiqueta de caché de los conceptos. Además llevan `directorio`, que invalida el panel. */
export const economicConceptsCacheTag = "conceptos-economicos";

async function fetchConcepts(query: string): Promise<PublicEconomicConcept[]> {
  const response = await fetch(apiUrl(`/economic-concepts?${query}`), { signal: AbortSignal.timeout(5000) });
  if (!response.ok) {
    throw new Error(`La API respondió ${response.status} al pedir los conceptos económicos.`);
  }
  return (await response.json()) as PublicEconomicConcept[];
}

/**
 * Los baremos publicados de una institución. Se guarda en caché unos minutos. Si la API falla,
 * lanza un error (no se guarda en caché).
 */
export async function listInstitutionScales(slug: string): Promise<PublicEconomicConcept[]> {
  "use cache";
  cacheLife("minutes");
  cacheTag(economicConceptsCacheTag, directoryCacheTag);
  return fetchConcepts(`institution=${encodeURIComponent(slug)}`);
}

/** Lo declarado y lo pagado a una persona por sus cargos, publicado. Como listInstitutionScales. */
export async function listPersonAmounts(slug: string): Promise<PublicEconomicConcept[]> {
  "use cache";
  cacheLife("minutes");
  cacheTag(economicConceptsCacheTag, directoryCacheTag);
  return fetchConcepts(`person=${encodeURIComponent(slug)}`);
}

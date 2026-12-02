import { cacheLife, cacheTag } from "next/cache";
import { apiUrl } from "@/lib/api";

/** La fuente de una declaración, como la devuelve GET /people/{slug} (docs/api.md). */
export type PublicSource = {
  url: string;
  title: string;
  publisher: string | null;
  publishedOn: string | null;
  accessedOn: string;
  isDemo: boolean;
};

export type PublicStatement = {
  id: number;
  text: string;
  statedOn: string;
  reference: string | null;
  isDemo: boolean;
  source: PublicSource;
};

export type PublicPerson = {
  slug: string;
  fullName: string;
  isDemo: boolean;
  statements: PublicStatement[];
};

/** Etiqueta de caché de la ficha de una persona; T09 la invalidará al publicar o retirar. */
export function personCacheTag(slug: string): string {
  return `persona:${slug}`;
}

/**
 * La ficha pública de una persona, o null si no existe.
 * Se guarda en caché unos minutos para que la página pueda decidir el 404 antes de
 * empezar a responder. Si la API falla, lanza un error (no se guarda en caché).
 */
export async function getPerson(slug: string): Promise<PublicPerson | null> {
  "use cache";
  cacheLife("minutes");
  cacheTag(personCacheTag(slug));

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

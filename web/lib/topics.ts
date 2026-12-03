import { cacheLife, cacheTag } from "next/cache";
import { apiUrl } from "@/lib/api";

/** Un tema del catálogo con el que se etiquetan las declaraciones (GET /topics, docs/api.md). */
export type PublicTopic = {
  slug: string;
  name: string;
};

/** Etiqueta de caché del catálogo de temas; se invalidará cuando el panel lo cambie. */
export const topicsCacheTag = "temas";

/**
 * Todos los temas, por orden alfabético. Se guarda en caché unos minutos.
 * Si la API falla, lanza un error (no se guarda en caché).
 */
export async function listTopics(): Promise<PublicTopic[]> {
  "use cache";
  cacheLife("minutes");
  cacheTag(topicsCacheTag);

  const response = await fetch(apiUrl("/topics"), { signal: AbortSignal.timeout(5000) });
  if (!response.ok) {
    throw new Error(`La API respondió ${response.status} al pedir el catálogo de temas.`);
  }
  return (await response.json()) as PublicTopic[];
}

import { cacheLife, cacheTag } from "next/cache";
import { directoryCacheTag } from "./directory-cache";
import { apiUrl } from "./api";
import type { voteLabels } from "./votings";

export type Policy = {
  id: number;
  topic: string;
  topicName: string;
  startsOn: string;
  endsOn: string;
  summary: string;
  author: string;
  slug: string;
  kind: "programme" | "vote" | "statement";
  date: string;
  url: string;
  title: string;
  accessedOn: string;
  reference: string | null;
  quote: string | null;
  result: keyof typeof voteLabels | null;
  votingSlug: string | null;
};

export async function listPolicies() {
  "use cache";
  cacheLife("minutes");
  cacheTag(directoryCacheTag);
  const response = await fetch(apiUrl("/policies"), { signal: AbortSignal.timeout(5000) });
  if (!response.ok) throw new Error("No se pudo consultar /policies.");
  return (await response.json()) as Policy[];
}

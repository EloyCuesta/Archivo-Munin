import { cacheLife, cacheTag } from "next/cache";
import { directoryCacheTag } from "./directory-cache";
import { apiUrl } from "./api";

export const voteLabels = { Yes: "A favor", No: "En contra", Abstain: "Abstención", Absent: "Ausencia acreditada" };
export type Voting = {
  slug: string;
  file: string;
  proposal: string;
  reference: string;
  votedOn: string;
  url: string;
  motionUrl: string;
  accessedOn: string;
  votes: { id: number; slug: string; fullName: string; seat: string; result: keyof typeof voteLabels }[];
};

export async function listVotings() {
  "use cache";
  cacheLife("minutes");
  cacheTag(directoryCacheTag);
  const response = await fetch(apiUrl("/votings"), { signal: AbortSignal.timeout(5000) });
  if (!response.ok) throw new Error("No se pudo consultar /votings.");
  return (await response.json()) as Voting[];
}

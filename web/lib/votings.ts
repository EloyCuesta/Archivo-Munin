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

export async function listVotings(): Promise<Voting[] | null> {
  try {
    const response = await fetch(apiUrl("/votings"), { cache: "no-store" });
    return response.ok ? await response.json() : null;
  } catch {
    return null;
  }
}

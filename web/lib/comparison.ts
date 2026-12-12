import type { Policy } from "./policies";
import type { PublicParty } from "./people";

export function periodKey(item: Policy) {
  return [item.startsOn, item.endsOn, item.date].join("_");
}

/** Selección exacta. La identidad de una persona nunca se cruza con la de un partido. */
export function compareProgrammes(items: Policy[], parties: PublicParty[], a: string, b: string, topic: string, period: string) {
  const first = parties.find((party) => !party.isDemo && party.slug === a);
  const second = parties.find((party) => !party.isDemo && party.slug === b);
  if (!first || !second || a === b) return null;
  const pool = items.filter((p) => p.kind === "programme" && p.topic === topic && periodKey(p) === period);
  return [first, second].map((party) => {
    const rows = pool.filter((p) => p.slug === party.slug);
    return { party, rows, documents: new Set(rows.map((p) => p.url.split("#")[0])).size };
  });
}

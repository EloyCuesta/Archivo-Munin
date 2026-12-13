export const categories = {
  institution: "Instituciones",
  group: "Grupos parlamentarios",
  territory: "Municipios",
  statement: "Declaraciones",
  vote: "Votaciones",
  programme: "Programas",
  funding: "Financiación de partidos",
  payment: "Pagos personales",
  relationship: "Vínculos públicos",
};

export const areas = {
  regional: "Cantabria · Autonómico",
  local: "Cantabria · Municipal",
  national: "España · Nacional",
};

export type Evidence = {
  date: string;
  source: { title: string; url: string; accessedOn: string; lastUpdatedOn?: string | null };
  reference: string | null;
  motionUrl?: string;
  limit?: string;
};

export type Entry = {
  id: string;
  title: string;
  label?: string;
  icon: "party" | "person" | "agency" | "town" | "foundation" | "meeting" | "money" | "total";
  text: string;
  category?: keyof typeof categories;
  area?: keyof typeof areas;
  evidence?: Evidence;
  href?: string;
  children?: Entry[];
};

export type Filters = { q: string; area: string; category: string; year: string };

export function filterEntries(entries: Entry[], filters: Filters): Entry[] {
  const clean = (s: string) => s.toLocaleLowerCase("es").normalize("NFD").replace(/\p{M}/gu, "");
  const terms = clean(filters.q.trim()).split(/\s+/);

  function visit(entry: Entry, parentMatched: boolean): Entry[] {
    const name = clean(entry.title + " " + (entry.label ?? ""));
    const matched = parentMatched || terms.every((term) => name.includes(term));
    const children = entry.children?.flatMap((child) => visit(child, matched));
    if (children?.length) return [{ ...entry, children }];

    if (!matched || (filters.area && entry.area !== filters.area) ||
        (filters.category && entry.category !== filters.category) ||
        (filters.year && entry.evidence?.date.slice(0, 4) !== filters.year)) return [];
    return [{ ...entry, children }];
  }
  return entries.flatMap((entry) => visit(entry, false));
}

export function evidenceYears(entries: Entry[]): string[] {
  const dates = (entry: Entry): string[] => entry.evidence
    ? [entry.evidence.date.slice(0, 4)] : (entry.children ?? []).flatMap(dates);
  return [...new Set(entries.flatMap(dates))].sort().reverse();
}

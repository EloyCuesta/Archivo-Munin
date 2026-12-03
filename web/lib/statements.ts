import { apiUrl } from "@/lib/api";
import type { PublicPersonSummary, PublicStatement } from "@/lib/people";

/**
 * Los filtros de una búsqueda, con los nombres de la URL de la web (/buscar?q=…&persona=…).
 * Un filtro vacío no filtra.
 */
export type StatementFilters = {
  q: string;
  persona: string;
  partido: string;
  tema: string;
  desde: string;
  hasta: string;
};

/** Una declaración encontrada, con la persona que la dijo. */
export type PublicStatementResult = {
  person: PublicPersonSummary;
  statement: PublicStatement;
};

/** El resultado de GET /statements: cuántas coinciden y las más recientes, como mucho `limit`. */
export type PublicStatementSearch = {
  total: number;
  limit: number;
  statements: PublicStatementResult[];
};

/**
 * Una búsqueda hecha, o el motivo por el que no se puede hacer (una fecha mal escrita, por
 * ejemplo) y los campos del formulario a los que afecta.
 */
export type SearchOutcome =
  | { kind: "found"; search: PublicStatementSearch }
  | { kind: "invalid"; detail: string; fields: (keyof StatementFilters)[] };

/** El nombre de cada filtro en la API (docs/api.md). */
const apiNames: Record<keyof StatementFilters, string> = {
  q: "q",
  persona: "person",
  partido: "party",
  tema: "topic",
  desde: "from",
  hasta: "to",
};

/** Si es una fecha AAAA-MM-DD que existe, como la que acepta la API. */
function isDate(value: string): boolean {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value);
  if (!match) {
    return false;
  }
  const [year, month, day] = match.slice(1).map(Number);
  const date = new Date(0);
  date.setUTCFullYear(year, month - 1, day);
  return year >= 1 && date.getUTCFullYear() === year && date.getUTCMonth() === month - 1 && date.getUTCDate() === day;
}

/**
 * Revisa las fechas antes de preguntar a la API, para decir en qué campo está el problema y con
 * sus nombres en el formulario. Un campo de fecha no puede mostrar una fecha mal escrita (sale
 * vacío): el aviso dice que el problema está en la dirección de la página.
 */
function checkDates({ desde, hasta }: StatementFilters): SearchOutcome | null {
  for (const [field, label, value] of [
    ["desde", "Desde", desde],
    ["hasta", "Hasta", hasta],
  ] as const) {
    if (value && !isDate(value)) {
      return {
        kind: "invalid",
        detail: `La fecha «${label}» que trae la dirección de la página no es válida: elige otra en el campo, o déjalo vacío, y vuelve a buscar.`,
        fields: [field],
      };
    }
  }
  // Con el mismo formato, el orden de las cadenas es el de las fechas.
  if (desde && hasta && desde > hasta) {
    return {
      kind: "invalid",
      detail: "La fecha «Desde» es posterior a la fecha «Hasta»: cambia una de las dos y vuelve a buscar.",
      fields: ["desde", "hasta"],
    };
  }
  return null;
}

/**
 * Busca declaraciones publicadas. No se guarda en caché: cada combinación de filtros se pide
 * en la visita, así que lo recién publicado aparece enseguida (D-20). Si la API falla, lanza
 * un error.
 */
export async function searchStatements(filters: StatementFilters): Promise<SearchOutcome> {
  const datesProblem = checkDates(filters);
  if (datesProblem) {
    return datesProblem;
  }

  const query = new URLSearchParams();
  for (const [name, value] of Object.entries(filters) as [keyof StatementFilters, string][]) {
    if (value) {
      query.set(apiNames[name], value);
    }
  }

  const response = await fetch(apiUrl(`/statements?${query}`), { signal: AbortSignal.timeout(5000) });
  if (response.status === 400) {
    // Las fechas ya están revisadas: lo que la API rechaza es el texto.
    const problem = (await response.json()) as { detail?: string };
    return { kind: "invalid", detail: problem.detail ?? "La búsqueda no es válida.", fields: filters.q ? ["q"] : [] };
  }
  if (!response.ok) {
    throw new Error(`La API respondió ${response.status} al buscar declaraciones.`);
  }
  return { kind: "found", search: (await response.json()) as PublicStatementSearch };
}

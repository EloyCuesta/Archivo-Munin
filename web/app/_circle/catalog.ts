import "server-only";
import { listPeople } from "@/lib/people";
import { listParties } from "@/lib/parties";
import { listRegionalInstitutions } from "@/lib/institutions";
import { listPolicies } from "@/lib/policies";
import { searchStatements } from "@/lib/statements";
import { listVotings, voteLabels } from "@/lib/votings";
import { municipalityEntries, parliamentEntries, votingEntries } from "./archive";
import type { Entry } from "./model";

const coverage: Entry[] = [
  {
    id: "financiacion", title: "Financiación de partidos", label: "Financiación", icon: "total", category: "funding",
    text: "Sin dato publicado. Faltan ingresos documentados con origen, partido receptor, concepto y periodo. Un total sin desglose no identifica a quienes aportaron.",
  },
  {
    id: "pagos", title: "Pagos personales", icon: "money", category: "payment",
    text: "Sin dato publicado. Un pago al partido o a una institución no acredita que un representante haya recibido dinero.",
  },
  {
    id: "vinculos", title: "Vínculos públicos", icon: "meeting", category: "relationship",
    text: "Sin dato publicado sobre reuniones con empresas y organizaciones. Un cargo o una reunión documentada no prueban pagos ni influencia. Las fichas disponibles recogen cargos y pertenencias con fuente.",
    href: "/politicos",
  },
];

export async function loadCatalog() {
  const [people, parties, chambers, votes, policies, statements] = await Promise.all([
    listPeople().catch(() => null),
    listParties().catch(() => null),
    listRegionalInstitutions().catch(() => null),
    listVotings().catch(() => null),
    listPolicies().catch(() => null),
    searchStatements({ q: "", persona: "", partido: "", tema: "", desde: "", hasta: "" }).catch(() => null),
  ]);

  const records = new Map<string, Entry[]>();
  function append(key: string, entry: Entry) {
    const existing = records.get(key) ?? [];
    existing.push(entry);
    records.set(key, existing);
  }

  if (statements?.kind === "found") {
    for (const { person, statement } of statements.search.statements) {
      if (person.isDemo || statement.isDemo || statement.source.isDemo) continue;
      append("person/" + person.slug, {
        id: "cita-" + statement.id, title: "Declaración de " + person.fullName,
        label: "Cita " + statement.id, category: "statement", icon: "meeting", text: statement.text,
        evidence: { date: statement.statedOn, source: statement.source, reference: statement.reference },
        href: "/politicos/" + person.slug + "#declaraciones",
      });
    }
  }

  for (const row of votes ?? []) {
    for (const vote of row.votes) {
      append("person/" + vote.slug, {
        id: "voto-" + vote.id, title: row.proposal, label: "Voto " + vote.id, icon: "party",
        category: "vote", area: "national", href: "/votaciones/" + row.slug,
        text: vote.fullName + " · " + voteLabels[vote.result] + " · Escaño " + vote.seat,
        evidence: { date: row.votedOn, source: { title: "Acta nominal", url: row.url, accessedOn: row.accessedOn },
          reference: row.reference, motionUrl: row.motionUrl },
      });
    }
  }

  for (const item of policies ?? []) {
    const programme = item.kind === "programme";
    append((programme ? "party/" : "person/") + item.slug, {
      id: "posicion-" + item.id, title: item.topicName + " · " + item.author, label: item.topicName,
      icon: "foundation", category: item.kind, text: "Síntesis editorial · " + item.summary,
      href: "/temas/" + item.topic,
      evidence: { date: item.date, source: { title: item.title, url: item.url, accessedOn: item.accessedOn },
        reference: item.reference, limit: programme ? "La fecha corresponde a la convocatoria electoral." : "Evidencia personal. No se atribuye al partido." },
    });
  }

  const persons = (people ?? []).filter((p) => !p.isDemo).map((p): Entry => ({
    id: p.slug, title: p.fullName, icon: "person", href: "/politicos/" + p.slug,
    text: "Consulta los cargos, grupos y periodos en la ficha pública.",
    children: records.get("person/" + p.slug),
  }));
  const organizations = (parties ?? []).filter((p) => !p.isDemo).map((p): Entry => ({
    id: p.slug, title: p.name, label: p.shortName ?? undefined, icon: "party", href: "/partidos/" + p.slug,
    text: "La ficha documenta la identidad del partido. Sin dato publicado sobre financiación.",
    children: records.get("party/" + p.slug),
  }));
  const regional = chambers?.find((c) => !c.isDemo && c.slug === "parlamento-de-cantabria");
  const entries: Entry[] = [
    { id: "dinero", title: "Dinero y vínculos", icon: "money", children: coverage,
      text: "Explora qué se sabe, qué falta y cómo comprobarlo." },
    { id: "personas", title: "Personas", icon: "person", children: persons, href: "/politicos",
      text: people === null ? "No se pudo consultar el directorio." : persons.length ? "Abre una ficha para explorar sus evidencias." : "Aún no hay personas publicadas fuera de la demostración." },
    { id: "congreso", title: "Congreso de los Diputados", label: "Congreso", icon: "agency", children: votingEntries(votes ?? []),
      text: "Elige un punto para leer la iniciativa y el acta. Los votos personales requieren una ficha publicada.", href: "/votaciones" },
    { id: "municipios", title: "Municipios de Cantabria", label: "Municipios", icon: "town", children: municipalityEntries(),
      text: "El INE identifica el territorio. La actividad municipal aún no está cubierta." },
    { id: "parlamento", title: "Parlamento de Cantabria", label: "Parlamento", icon: "agency", children: parliamentEntries(),
      text: "Consulta el inicio de la XI legislatura y los escritos de constitución de sus grupos.",
      href: regional ? "/autonomicos/" + regional.slug : "/autonomicos" },
    { id: "partidos", title: "Partidos", icon: "party", children: organizations, href: "/partidos",
      text: parties === null ? "No se pudo consultar el directorio." : organizations.length ? "Elige un partido para consultar su ficha y sus programas disponibles." : "Aún no hay partidos publicados fuera de la demostración." },
  ];
  return { entries, partial: [people, parties, chambers, votes, policies, statements].includes(null) };
}

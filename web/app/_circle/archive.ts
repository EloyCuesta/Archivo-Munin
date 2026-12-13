import "server-only";
import parliament from "../../../datos/cantabria/parlamento/xi/lote.json";
import formation from "../../../datos/cantabria/parlamento/xi/grupos/lote.json";
import municipalities from "../../../datos/ine/municipios/2026/lote.json";
import decisions from "../../../datos/congreso/xv/votaciones.json";
import type { Entry } from "./model";
import type { Voting } from "@/lib/votings";

// Solo referencias institucionales. Nunca serializar los lotes completos al cliente:
// contienen también nombres, partidos de listas o votos pendientes de publicación.
export function parliamentEntries(): Entry[] {
  const { legislature, source } = parliament;
  function citation({ title, url, accessedOn }: Pick<typeof source, "title" | "url" | "accessedOn">) {
    return { title, url, accessedOn };
  }
  const groups = formation.groups.map((group): Entry => {
    const document = formation.sources.find((s) => s.key === group.source);
    if (!document) throw new Error("Falta el escrito de constitución del grupo.");
    return {
      id: document.key, title: group.name, label: group.name.replace("Parlamentario ", ""),
      icon: "foundation", area: "regional", category: "group",
      text: "Constitución del grupo en la XI legislatura del Parlamento de Cantabria. La fecha corresponde al inicio de sus efectos.",
      evidence: {
        date: group.startsOn, source: citation(document), reference: group.reference,
        limit: "El escrito inicial no acredita la composición posterior, afiliaciones ni pagos.",
      },
    };
  });
  return [{
    id: "xi", title: legislature.name, icon: "agency", area: "regional", category: "institution",
    text: "Inicio según la ficha de la legislatura del Parlamento de Cantabria.",
    evidence: {
      date: legislature.startsOn, source: citation(source), reference: legislature.reference,
      limit: "El dossier de composición utiliza otra fecha. La ficha no indica el fin de la legislatura.",
    },
  }, ...groups];
}

export function municipalityEntries(): Entry[] {
  const { publisher, referenceDate, accessedOn, expectedCount, countSource, file } = municipalities;
  return [{
    id: "ine", title: "Municipios de Cantabria", label: "Catálogo INE", icon: "town",
    category: "territory", area: "local",
    text: "El catálogo recoge los nombres y códigos oficiales de los municipios. Fuente: Sitio web del INE, www.ine.es.",
    evidence: {
      date: referenceDate, source: { title: "Diccionario del INE · XLSX", url: file.url, accessedOn, lastUpdatedOn: file.lastModified.slice(0, 10) },
      reference: "Provincia 39, Cantabria",
      limit: "El catálogo geográfico no recoge la actividad de las corporaciones. El INE no patrocina este archivo.",
    },
  }, {
    id: "recuento", title: "Recuento por provincia", label: "Recuento INE", icon: "total",
    category: "territory", area: "local",
    text: "El " + publisher + " recoge " + expectedCount + " municipios en Cantabria.",
    evidence: {
      date: referenceDate, source: { title: "Número de municipios · INE", url: countSource.url, accessedOn },
      reference: "Provincia 39, Cantabria",
      limit: "El recuento no mide la cobertura editorial de los ayuntamientos.",
    },
  }];
}

export function votingEntries(published: Voting[]): Entry[] {
  // La fuente local solo permite consultar el punto y el acta. Los votos nominales
  // y el enlace a la ficha dependen de la publicación en la API.
  const available = new Map(published.map((row) => [row.slug, row]));
  const rows = [...published, ...decisions.filter((row) => !available.has(row.slug))];
  return rows.map((row) => ({
    id: row.slug, title: row.proposal, label: row.reference.split(" · ").slice(-2).join(" · ").replace("Punto ", "P. "),
    icon: "party", category: "vote", area: "national",
    text: "Congreso de los Diputados · XV legislatura · Expediente " + row.file,
    evidence: {
      date: row.votedOn, source: { title: "Acta nominal", url: row.url, accessedOn: row.accessedOn },
      reference: row.reference, motionUrl: row.motionUrl,
      limit: "Cada punto se votó por separado. La muestra no permite deducir el resultado del Pleno.",
    },
    href: available.has(row.slug) ? "/votaciones/" + row.slug : undefined,
  }));
}

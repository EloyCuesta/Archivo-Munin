import type { Metadata } from "next";
import Link from "next/link";
import { connection } from "next/server";
import shell from "@/app/_components/public-page.module.css";
import { formatAmount, natureLabels, unitLabels } from "@/lib/economic-concepts";
import {
  listPanelConcepts,
  type PanelEconomicConceptSummary,
  type PanelStatementStatus,
} from "@/lib/panel-api";
import { Breadcrumbs, LoadFailure } from "../_components/panel-page";
import styles from "../panel.module.css";

export const metadata: Metadata = {
  title: "Retribuciones y pagos · Panel · Archivo Munin",
};

// Como el resto del panel: se pide a la API en cada visita, sin caché (D-23).
export const instant = false;

const groups: { status: PanelStatementStatus; title: string; intro: string; empty: string }[] = [
  {
    status: "draft",
    title: "Borradores",
    intro: "No se ven en la web. Para publicar hace falta una fuente que no sea de demostración.",
    empty: "No hay borradores.",
  },
  {
    status: "published",
    title: "Publicados",
    intro:
      "Los baremos se ven en la ficha de retribuciones de su institución; lo declarado y lo pagado, en la ficha de la persona, si está publicada.",
    empty: "No hay conceptos publicados.",
  },
  {
    status: "retired",
    title: "Retirados",
    intro: "No se ven en la web. Se conservan aquí con su historial.",
    empty: "No hay conceptos retirados.",
  },
];

export default async function PanelConceptsPage() {
  await connection();
  const result = await listPanelConcepts();

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <Breadcrumbs items={[{ href: "/panel", label: "Panel" }]} />
        <h1>Retribuciones y pagos</h1>
        <p className={shell.lead}>
          Baremos, cifras declaradas y pagos documentados, cada uno con su importe (o sin él, si la fuente no lo da),
          su periodo y su fuente. Por estado y, dentro de cada uno, del último cambio al más antiguo.
        </p>
      </header>

      {result.kind !== "ok" ? (
        <LoadFailure result={result} />
      ) : (
        <>
          <p className={styles.toolbar}>
            <Link href="/panel/conceptos/nuevo" className={`${shell.button} ${styles.linkButton}`}>
              Nuevo concepto
            </Link>
          </p>
          {groups.map((group) => {
            const concepts = result.data.filter((concept) => concept.status === group.status);
            const headingId = `conceptos-${group.status}`;
            return (
              <section key={group.status} aria-labelledby={headingId}>
                <h2 id={headingId}>
                  {group.title} ({concepts.length})
                </h2>
                {concepts.length === 0 ? (
                  <p className={shell.empty}>{group.empty}</p>
                ) : (
                  <>
                    <p className={shell.sectionIntro}>{group.intro}</p>
                    <ul className={shell.records}>
                      {concepts.map((concept) => (
                        <ConceptRow key={concept.id} concept={concept} />
                      ))}
                    </ul>
                  </>
                )}
              </section>
            );
          })}
        </>
      )}
    </main>
  );
}

function ConceptRow({ concept }: { concept: PanelEconomicConceptSummary }) {
  const scope = concept.scope;
  return (
    <li>
      <span className={shell.recordTitle}>
        <Link href={`/panel/conceptos/${concept.id}`}>{concept.name}</Link>
      </span>
      <span className={shell.recordLine}>
        {natureLabels[concept.nature].name} ·{" "}
        {concept.amount !== null && concept.currency !== null
          ? formatAmount(concept.amount, concept.currency)
          : "Sin dato publicado"}
        {concept.unit && ` ${unitLabels[concept.unit]}`}
      </span>
      <span className={`${shell.recordLine} ${shell.small}`}>
        {scope.role !== null
          ? `${scope.institution} · ${scope.role}`
          : `${scope.person} · ${scope.position} · ${scope.institution}`}
        {scope.personStatus === "draft" && " (persona en borrador)"}
        {concept.isDemo && " · Demostración (ficticio)"} · Concepto n.º {concept.id}, versión {concept.version}
      </span>
    </li>
  );
}

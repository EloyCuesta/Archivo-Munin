import type { Metadata } from "next";
import Link from "next/link";
import { connection } from "next/server";
import shell from "@/app/_components/public-page.module.css";
import { DateText } from "@/app/_components/source";
import { formatDateTime } from "@/lib/format";
import { listPanelStatements, type PanelStatementStatus, type PanelStatementSummary } from "@/lib/panel-api";
import { Breadcrumbs, LoadFailure } from "../_components/panel-page";
import styles from "../panel.module.css";

export const metadata: Metadata = {
  title: "Citas · Panel · Archivo Munin",
};

// Como el resto del panel: se pide a la API en cada visita, sin caché, y la página espera a
// tenerlo (D-23 y D-25).
export const instant = false;

/** Los grupos de la lista, en el orden del trabajo: lo que falta por revisar, lo publicado y lo retirado. */
const groups: { status: PanelStatementStatus; title: string; intro: string; empty: string }[] = [
  {
    status: "draft",
    title: "Borradores",
    intro: "No se ven en la web. Para publicar una cita hace falta la fuente que la recoge.",
    empty: "No hay borradores.",
  },
  {
    status: "published",
    title: "Publicadas",
    intro:
      "Se ven en la ficha de quien las dijo y en la búsqueda, si esa persona también está publicada. Una corrección se ve al guardarla, con su fecha.",
    empty: "No hay citas publicadas.",
  },
  {
    status: "retired",
    title: "Retiradas",
    intro: "No se ven en la web. Se conservan aquí con su historial.",
    empty: "No hay citas retiradas.",
  },
];

/**
 * El principio de la cita, para reconocerla en la lista: hasta 140 caracteres, cortando entre
 * palabras. El corte se marca con […], como en una cita recortada (docs/fuentes-y-evidencias.md).
 */
function excerpt(text: string): string {
  if (text.length <= 140) {
    return text;
  }
  const cut = text.slice(0, 140);
  const lastSpace = cut.lastIndexOf(" ");
  return `${(lastSpace > 80 ? cut.slice(0, lastSpace) : cut).trimEnd()} […]`;
}

export default async function PanelStatementsPage() {
  await connection();
  const result = await listPanelStatements();

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <Breadcrumbs items={[{ href: "/panel", label: "Panel" }]} />
        <h1>Citas</h1>
        <p className={shell.lead}>
          Todas las citas, por estado y, dentro de cada uno, de la más reciente a la más antigua según el día en que se
          dijeron.
        </p>
      </header>

      {result.kind !== "ok" ? (
        <LoadFailure result={result} />
      ) : (
        <>
          <p className={styles.toolbar}>
            <Link href="/panel/citas/nueva" className={`${shell.button} ${styles.linkButton}`}>
              Nueva cita
            </Link>
          </p>
          {result.data.length === 0 ? (
            <p className={shell.empty}>Aún no hay citas.</p>
          ) : (
            groups.map((group) => {
              const statements = result.data.filter((statement) => statement.status === group.status);
              const headingId = `citas-${group.status}`;
              // Un grupo vacío no desaparece: lo dice con una frase (docs/diseno.md, «Textos de la interfaz»).
              return (
                <section key={group.status} aria-labelledby={headingId}>
                  <h2 id={headingId}>
                    {group.title} ({statements.length})
                  </h2>
                  {statements.length === 0 ? (
                    <p className={shell.empty}>{group.empty}</p>
                  ) : (
                    <>
                      <p className={shell.sectionIntro}>{group.intro}</p>
                      <ul className={shell.records}>
                        {statements.map((statement) => (
                          <StatementRow key={statement.id} statement={statement} />
                        ))}
                      </ul>
                    </>
                  )}
                </section>
              );
            })
          )}
        </>
      )}
    </main>
  );
}

function StatementRow({ statement }: { statement: PanelStatementSummary }) {
  return (
    <li>
      <span className={shell.recordTitle}>
        <Link href={`/panel/citas/${statement.id}`}>«{excerpt(statement.text)}»</Link>
      </span>
      <span className={`${shell.recordLine} ${shell.small}`}>
        Cita n.º {statement.id} · {statement.person.fullName}
        {statement.person.status === "draft" && " (persona en borrador)"} · <DateText date={statement.statedOn} />
        {statement.isDemo && " · Demostración (ficticia)"} · Último cambio:{" "}
        <time dateTime={statement.updatedAt} className={styles.instant}>
          {formatDateTime(statement.updatedAt)}
        </time>
      </span>
    </li>
  );
}

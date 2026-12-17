import type { Metadata } from "next";
import Link from "next/link";
import { connection } from "next/server";
import shell from "@/app/_components/public-page.module.css";
import { DateText } from "@/app/_components/source";
import {
  listPanelAssetDeclarations,
  type PanelAssetDeclarationSummary,
  type PanelStatementStatus,
} from "@/lib/panel-api";
import { Breadcrumbs, LoadFailure } from "../_components/panel-page";

export const metadata: Metadata = {
  title: "Bienes declarados · Panel · Archivo Munin",
};

// Como el resto del panel: se pide a la API en cada visita, sin caché (D-23).
export const instant = false;

const groups: { status: PanelStatementStatus; title: string; intro: string; empty: string }[] = [
  {
    status: "draft",
    title: "Borradores",
    intro: "No se ven en la web. Ábrelas, compáralas con el documento oficial y publícalas si coinciden.",
    empty: "No hay borradores.",
  },
  {
    status: "published",
    title: "Publicadas",
    intro: "Se ven en la ficha de la persona, si está publicada.",
    empty: "No hay declaraciones publicadas.",
  },
  {
    status: "retired",
    title: "Retiradas",
    intro: "No se ven en la web. Se conservan aquí con su historial.",
    empty: "No hay declaraciones retiradas.",
  },
];

export default async function PanelAssetDeclarationsPage() {
  await connection();
  const result = await listPanelAssetDeclarations();

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <Breadcrumbs items={[{ href: "/panel", label: "Panel" }]} />
        <h1>Bienes declarados</h1>
        <p className={shell.lead}>
          Las declaraciones de bienes cargadas desde un lote revisado (datos/congreso/xv/bienes-piloto), por estado y,
          dentro de cada uno, por persona y de la más reciente a la más antigua. Aquí se publican o se retiran; sus
          partidas no se editan en el panel.
        </p>
      </header>

      {result.kind !== "ok" ? (
        <LoadFailure result={result} />
      ) : (
        groups.map((group) => {
          const declarations = result.data.filter((declaration) => declaration.status === group.status);
          const headingId = `bienes-${group.status}`;
          return (
            <section key={group.status} aria-labelledby={headingId}>
              <h2 id={headingId}>
                {group.title} ({declarations.length})
              </h2>
              {declarations.length === 0 ? (
                <p className={shell.empty}>{group.empty}</p>
              ) : (
                <>
                  <p className={shell.sectionIntro}>{group.intro}</p>
                  <ul className={shell.records}>
                    {declarations.map((declaration) => (
                      <DeclarationRow key={declaration.id} declaration={declaration} />
                    ))}
                  </ul>
                </>
              )}
            </section>
          );
        })
      )}
    </main>
  );
}

function DeclarationRow({ declaration }: { declaration: PanelAssetDeclarationSummary }) {
  return (
    <li>
      <span className={shell.recordTitle}>
        <Link href={`/panel/bienes/${declaration.id}`}>
          {declaration.person.fullName}: declaración del <DateText date={declaration.declaredOn} />
        </Link>
      </span>
      <span className={shell.recordLine}>
        {declaration.itemCount === 1 ? "1 partida" : `${declaration.itemCount} partidas`}
      </span>
      <span className={`${shell.recordLine} ${shell.small}`}>
        {declaration.person.status === "draft" && "Persona en borrador · "}
        {declaration.isDemo && "Demostración (ficticia) · "}
        Declaración n.º {declaration.id}, versión {declaration.version}
      </span>
    </li>
  );
}

import type { Metadata } from "next";
import Link from "next/link";
import { connection } from "next/server";
import shell from "@/app/_components/public-page.module.css";
import { formatDateTime } from "@/lib/format";
import { listPanelParties } from "@/lib/panel-api";
import { Breadcrumbs, LoadFailure, StatusBadge } from "../_components/panel-page";
import styles from "../panel.module.css";

export const metadata: Metadata = {
  title: "Partidos · Panel · Archivo Munin",
};

// Como el resto del panel: se pide a la API en cada visita, sin caché, y la página espera a
// tenerlo (D-21 y D-22).
export const instant = false;

export default async function PanelPartiesPage() {
  await connection();
  const result = await listPanelParties();

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <Breadcrumbs items={[{ href: "/panel", label: "Panel" }]} />
        <h1>Partidos</h1>
        <p className={shell.lead}>
          Todos los partidos, publicados y en borrador. Un borrador no se ve en la web; para publicarlo hace falta la fuente
          de su nombre y sus siglas.
        </p>
      </header>

      {result.kind !== "ok" ? (
        <LoadFailure result={result} />
      ) : (
        <>
          <p className={styles.toolbar}>
            <Link href="/panel/partidos/nuevo" className={`${shell.button} ${styles.linkButton}`}>
              Nuevo partido
            </Link>
          </p>
          {result.data.length === 0 ? (
            <p className={shell.empty}>Aún no hay partidos.</p>
          ) : (
            <ul className={shell.records}>
              {result.data.map((party) => (
                <li key={party.id}>
                  <span className={shell.recordTitle}>
                    <Link href={`/panel/partidos/${party.id}`}>{party.name}</Link>
                    {party.shortName && <span className={shell.muted}> ({party.shortName})</span>}
                  </span>
                  <span className={`${shell.recordLine} ${shell.small}`}>
                    <StatusBadge status={party.status} />
                    {party.isDemo && " · Demostración (ficticio)"} · Último cambio:{" "}
                    <time dateTime={party.updatedAt} className={styles.instant}>
                      {formatDateTime(party.updatedAt)}
                    </time>
                  </span>
                </li>
              ))}
            </ul>
          )}
        </>
      )}
    </main>
  );
}

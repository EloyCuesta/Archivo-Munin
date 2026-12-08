import type { Metadata } from "next";
import Link from "next/link";
import { connection } from "next/server";
import shell from "@/app/_components/public-page.module.css";
import { formatDateTime } from "@/lib/format";
import { listPanelPeople } from "@/lib/panel-api";
import { Breadcrumbs, LoadFailure, StatusBadge } from "../_components/panel-page";
import styles from "../panel.module.css";

export const metadata: Metadata = {
  title: "Personas · Panel · Archivo Munin",
};

// Como el resto del panel: se pide a la API en cada visita, sin caché, y la página espera a
// tenerlo (D-23 y D-24).
export const instant = false;

export default async function PanelPeoplePage() {
  await connection();
  const result = await listPanelPeople();

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <Breadcrumbs items={[{ href: "/panel", label: "Panel" }]} />
        <h1>Personas</h1>
        <p className={shell.lead}>
          Todas las personas, publicadas y en borrador. Un borrador no se ve en la web; para publicarlo hace falta la fuente
          de su nombre y, si tiene un cargo importado del Congreso, que conste la comprobación de su ficha.
        </p>
      </header>

      {result.kind !== "ok" ? (
        <LoadFailure result={result} />
      ) : (
        <>
          <p className={styles.toolbar}>
            <Link href="/panel/personas/nueva" className={`${shell.button} ${styles.linkButton}`}>
              Nueva persona
            </Link>
          </p>
          {result.data.length === 0 ? (
            <p className={shell.empty}>Aún no hay personas.</p>
          ) : (
            <ul className={shell.records}>
              {result.data.map((person) => (
                <li key={person.id}>
                  <span className={shell.recordTitle}>
                    <Link href={`/panel/personas/${person.id}`}>{person.fullName}</Link>
                  </span>
                  <span className={`${shell.recordLine} ${shell.small}`}>
                    <StatusBadge status={person.status} />
                    {person.isDemo && " · Demostración (ficticia)"} · Enlace: /politicos/{person.slug} · Último cambio:{" "}
                    <time dateTime={person.updatedAt} className={styles.instant}>
                      {formatDateTime(person.updatedAt)}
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

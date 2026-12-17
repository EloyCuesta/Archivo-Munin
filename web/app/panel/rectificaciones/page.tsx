import type { Metadata } from "next";
import Link from "next/link";
import { connection } from "next/server";
import shell from "@/app/_components/public-page.module.css";
import { formatDateTime } from "@/lib/format";
import { listPanelRectifications, type PanelRectificationSummary, type RectificationStatus } from "@/lib/panel-api";
import { Breadcrumbs, LoadFailure } from "../_components/panel-page";
import styles from "../panel.module.css";
import { statusLabels, targetLabel } from "./target";

export const metadata: Metadata = {
  title: "Solicitudes de rectificación · Panel · Archivo Munin",
};

// Como el resto del panel: se pide a la API en cada visita, sin caché (D-23).
export const instant = false;

const groups: { statuses: RectificationStatus[]; id: string; title: string; intro: string; empty: string }[] = [
  {
    statuses: ["received", "in-review"],
    id: "abiertas",
    title: "Abiertas",
    intro: "Por orden de llegada. Ábrelas, compara lo que dicen con la fuente y resuélvelas con una nota.",
    empty: "No hay solicitudes abiertas.",
  },
  {
    statuses: ["accepted", "rejected"],
    id: "resueltas",
    title: "Resueltas",
    intro: "Se conservan con su rastro y su nota. El contacto se borró al resolverlas.",
    empty: "No hay solicitudes resueltas.",
  },
];

export default async function PanelRectificationsPage() {
  await connection();
  const result = await listPanelRectifications();

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <Breadcrumbs items={[{ href: "/panel", label: "Panel" }]} />
        <h1>Solicitudes de rectificación</h1>
        <p className={shell.lead}>
          Llegan desde el enlace «Solicitar rectificación» de cada dato publicado. Son privadas: la web no muestra ni su
          texto ni el contacto.
        </p>
      </header>

      {result.kind !== "ok" ? (
        <LoadFailure result={result} />
      ) : (
        groups.map((group) => {
          const requests = result.data.filter((request) => group.statuses.includes(request.status));
          const headingId = `rectificaciones-${group.id}`;
          return (
            <section key={group.id} aria-labelledby={headingId}>
              <h2 id={headingId}>
                {group.title} ({requests.length})
              </h2>
              {requests.length === 0 ? (
                <p className={shell.empty}>{group.empty}</p>
              ) : (
                <>
                  <p className={shell.sectionIntro}>{group.intro}</p>
                  <ul className={shell.records}>
                    {requests.map((request) => (
                      <RequestRow key={request.id} request={request} />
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

function RequestRow({ request }: { request: PanelRectificationSummary }) {
  return (
    <li>
      <span className={shell.recordTitle}>
        <Link href={`/panel/rectificaciones/${request.id}`}>
          Solicitud n.º {request.id}: {targetLabel(request.target)}
        </Link>
      </span>
      <span className={`${shell.recordLine} ${shell.small}`}>
        {statusLabels[request.status]} · Recibida el{" "}
        <time dateTime={request.receivedAt} className={styles.instant}>
          {formatDateTime(request.receivedAt)}
        </time>
        {request.target.isDemo && " · Dato de demostración"}
      </span>
    </li>
  );
}

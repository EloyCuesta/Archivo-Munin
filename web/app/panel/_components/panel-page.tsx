import Link from "next/link";
import shell from "@/app/_components/public-page.module.css";
import type { PanelResult, PanelStatus } from "@/lib/panel-api";
import styles from "../panel.module.css";

// Lo que comparten las páginas de partidos y personas del panel: dónde se está, el estado de
// un registro y lo que se muestra cuando la API no da los datos.

type Crumb = { href: string; label: string };

/** «Panel › Partidos»: los niveles por encima de la página, enlazados. */
export function Breadcrumbs({ items }: { items: Crumb[] }) {
  return (
    <nav aria-label="Ruta del panel" className={styles.breadcrumbs}>
      <ol>
        {items.map((item) => (
          <li key={item.href}>
            <Link href={item.href}>{item.label}</Link>
          </li>
        ))}
      </ol>
    </nav>
  );
}

const statusLabels: Record<PanelStatus, string> = {
  draft: "Borrador",
  published: "Publicado",
};

/** El estado de un registro, con texto: no se distingue solo por el color. */
export function StatusBadge({ status }: { status: PanelStatus }) {
  return (
    <span className={`${styles.badge} ${status === "published" ? styles.badgePublished : styles.badgeDraft}`}>
      {statusLabels[status]}
    </span>
  );
}

/**
 * Lo que se ve cuando la API no devuelve los datos. La página lo pinta ella misma: con Cache
 * Components, un redirect() o un notFound() en una página no funcionan sin JavaScript
 * (web/AGENTS.md, «Trampas»).
 */
export function LoadFailure({
  result,
  notFound,
}: {
  result: Exclude<PanelResult<unknown>, { kind: "ok" }>;
  notFound?: { text: string; back: Crumb };
}) {
  switch (result.kind) {
    case "unauthorized":
      return (
        <>
          <p className={shell.error}>La sesión ha caducado o se ha cerrado.</p>
          <p>
            <Link href="/panel/entrar">Volver a entrar</Link>
          </p>
        </>
      );
    case "not-found":
      return (
        <>
          <p className={shell.error}>{notFound?.text ?? "No se ha encontrado."}</p>
          {notFound && (
            <p>
              <Link href={notFound.back.href}>{notFound.back.label}</Link>
            </p>
          )}
        </>
      );
    case "invalid":
    case "unavailable":
      return (
        <p className={shell.error}>
          La API no responde o ha devuelto un error, así que no se pueden cargar los datos. Inténtalo de nuevo en unos
          segundos.
        </p>
      );
  }
}

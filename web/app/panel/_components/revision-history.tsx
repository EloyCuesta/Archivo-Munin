import Link from "next/link";
import type { ReactNode } from "react";
import shell from "@/app/_components/public-page.module.css";
import { DateText } from "@/app/_components/source";
import { formatDateTime } from "@/lib/format";
import type { PanelRevision, RevisionAction } from "@/lib/panel-api";
import styles from "../panel.module.css";

// El historial de cambios de un registro en el panel (D-25): cada alta, guardado, publicación,
// corrección y retirada, con la cuenta, la fecha y la hora, el motivo y los campos que cambiaron.
// Solo se ve en el panel: la web marca la fecha de la corrección de una cita, no su historial.

/** De qué es el historial: cambian los nombres de los campos y el género de los estados. */
export type RevisionRecord = "party" | "person" | "statement" | "concept" | "assetDeclaration";

const actionLabels: Record<RevisionAction, string> = {
  created: "Alta del borrador",
  edited: "Cambios en el borrador",
  published: "Publicación",
  corrected: "Corrección",
  retired: "Retirada",
};

/**
 * Los campos que guarda la API en el historial (`Panel/Revisions.cs`), con su nombre en la página y
 * en el orden del formulario.
 */
const fieldLabels: Record<RevisionRecord, Record<string, string>> = {
  party: {
    name: "Nombre",
    shortName: "Siglas",
    slug: "Enlace",
    source: "Fuente del nombre y las siglas",
    reference: "Referencia",
    status: "Estado",
  },
  person: {
    fullName: "Nombre completo",
    slug: "Enlace",
    source: "Fuente del nombre",
    reference: "Referencia",
    status: "Estado",
  },
  statement: {
    person: "Quién la dijo",
    text: "Texto de la cita",
    statedOn: "Fecha en que se dijo",
    source: "Fuente de la cita",
    reference: "Referencia",
    status: "Estado",
  },
  concept: {
    name: "Concepto",
    nature: "Naturaleza de la cifra",
    institutionId: "Institución (número)",
    role: "Cargo según la norma",
    positionId: "Cargo de la persona (número)",
    amount: "Importe",
    currency: "Moneda",
    unit: "Unidad",
    startsOn: "Desde",
    endsOn: "Hasta",
    source: "Fuente del importe",
    reference: "Referencia",
    status: "Estado",
  },
  assetDeclaration: {
    status: "Estado",
  },
};

const statusLabels: Record<RevisionRecord, Record<string, string>> = {
  party: { draft: "Borrador", published: "Publicado" },
  person: { draft: "Borrador", published: "Publicada" },
  statement: { draft: "Borrador", published: "Publicada", retired: "Retirada" },
  concept: { draft: "Borrador", published: "Publicado", retired: "Retirado" },
  assetDeclaration: { draft: "Borrador", published: "Publicada", retired: "Retirada" },
};

/**
 * Los cambios en el orden del formulario. MySQL guarda las claves de un JSON por longitud (`text`
 * antes que `person`), así que el orden en que llegan no significa nada. Las que no conoce, al final.
 */
function orderedChanges(changes: PanelRevision["changes"], record: RevisionRecord) {
  const order = Object.keys(fieldLabels[record]);
  const rank = (field: string) => (order.includes(field) ? order.indexOf(field) : order.length);
  return Object.entries(changes).sort(([a], [b]) => rank(a) - rank(b));
}

function isObject(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function asText(value: unknown): string {
  return typeof value === "string" ? value : JSON.stringify(value);
}

/** Una fuente del historial: su título, quién la publica, sus fechas (sin partirse) y su URL. */
function SourceValue({ source }: { source: Record<string, unknown> }) {
  const parts: ReactNode[] = [asText(source.title)];
  if (typeof source.publisher === "string") {
    parts.push(source.publisher);
  }
  if (typeof source.publishedOn === "string") {
    parts.push(
      <>
        documento del <DateText date={source.publishedOn} />
      </>,
    );
  }
  if (typeof source.accessedOn === "string") {
    parts.push(
      <>
        consultada el <DateText date={source.accessedOn} />
      </>,
    );
  }
  parts.push(
    <span key="url" className={styles.revisionUrl}>
      {asText(source.url)}
    </span>,
  );
  return parts.map((part, index) => (
    <span key={index}>
      {index > 0 && " · "}
      {part}
    </span>
  ));
}

/** Un valor del historial como lo lee una persona. Vacío, lo dice. */
function RevisionValue({ field, value, record }: { field: string; value: unknown; record: RevisionRecord }) {
  if (value === null || value === undefined) {
    return <span className={styles.emptyValue}>(vacío)</span>;
  }
  switch (field) {
    case "status":
      return statusLabels[record][asText(value)] ?? asText(value);
    case "statedOn":
    case "startsOn":
    case "endsOn":
      return typeof value === "string" ? <DateText date={value} /> : asText(value);
    case "text":
      return `«${asText(value)}»`;
    case "person":
      return isObject(value) ? asText(value.fullName) : asText(value);
    case "source":
      return isObject(value) ? <SourceValue source={value} /> : asText(value);
    default:
      return asText(value);
  }
}

/**
 * El historial, del cambio más reciente al más antiguo. En un alta, cada campo con su valor; en
 * lo demás, el valor antes y después.
 */
export function RevisionHistory({
  revisions,
  record,
  idPrefix,
}: {
  revisions: PanelRevision[];
  record: RevisionRecord;
  /** El prefijo de los id de la página, para el título de la sección. */
  idPrefix: string;
}) {
  const headingId = `${idPrefix}-historial`;
  return (
    <section className={styles.panelSection} aria-labelledby={headingId}>
      <h2 id={headingId}>Historial de cambios</h2>
      {revisions.length === 0 ? (
        <p className={shell.empty}>
          No hay cambios registrados. El historial recoge lo que se hace en el panel desde que existe; lo anterior, la
          carga de la demo y las importaciones de diputados no quedan en él.
        </p>
      ) : (
        <>
          <p className={shell.sectionIntro}>Del más reciente al más antiguo, en hora peninsular. Solo se ve en el panel.</p>
          <ol className={styles.revisions}>
            {revisions.map((revision) => (
              <li key={revision.id}>
                <h3 className={styles.revisionTitle}>
                  {actionLabels[revision.action] ?? revision.action}
                  {" · "}
                  <time dateTime={revision.createdAt} className={styles.instant}>
                    {formatDateTime(revision.createdAt)}
                  </time>
                </h3>
                <p className={styles.revisionMeta}>Cuenta: {revision.account}</p>
                {revision.reason && (
                  <p className={styles.revisionReason}>
                    <span className={styles.revisionLabel}>Motivo:</span> {revision.reason}
                  </p>
                )}
                {revision.rectificationRequestId !== null && (
                  <p className={styles.revisionMeta}>
                    Responde a la{" "}
                    <Link href={`/panel/rectificaciones/${revision.rectificationRequestId}`}>
                      solicitud de rectificación n.º {revision.rectificationRequestId}
                    </Link>
                    .
                  </p>
                )}
                <dl className={styles.changes}>
                  {orderedChanges(revision.changes, record).map(([field, change]) => (
                    <div key={field}>
                      <dt>{fieldLabels[record][field] ?? field}</dt>
                      {revision.action === "created" ? (
                        <dd>
                          <RevisionValue field={field} value={change.after} record={record} />
                        </dd>
                      ) : (
                        <>
                          <dd>
                            <span className={styles.revisionLabel}>Antes:</span>{" "}
                            <RevisionValue field={field} value={change.before} record={record} />
                          </dd>
                          <dd>
                            <span className={styles.revisionLabel}>Después:</span>{" "}
                            <RevisionValue field={field} value={change.after} record={record} />
                          </dd>
                        </>
                      )}
                    </div>
                  ))}
                </dl>
              </li>
            ))}
          </ol>
        </>
      )}
    </section>
  );
}

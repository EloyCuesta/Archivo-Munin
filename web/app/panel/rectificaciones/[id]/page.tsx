import type { Metadata } from "next";
import Link from "next/link";
import { connection } from "next/server";
import shell from "@/app/_components/public-page.module.css";
import { formatDateTime } from "@/lib/format";
import { getPanelRectification, type PanelRectification, type RectificationChange } from "@/lib/panel-api";
import { FormNotices, TextAreaField } from "../../_components/form";
import { Breadcrumbs, LoadFailure } from "../../_components/panel-page";
import { limits, rectificationFieldNames, revisionFieldNames } from "../../_lib/fields";
import { readNotices, rectificationNotices, type PageNotices } from "../../_lib/notices";
import styles from "../../panel.module.css";
import { acceptRectificationAction, rejectRectificationAction, reviewRectificationAction } from "../actions";
import { recordStatusLabels, statusLabels, targetLabel, targetPanelHref } from "../target";

export const metadata: Metadata = {
  title: "Solicitud de rectificación · Panel · Archivo Munin",
};

// Como el resto del panel: sin caché, y la página espera a tener los datos (D-23).
export const instant = false;

const crumbs = [
  { href: "/panel", label: "Panel" },
  { href: "/panel/rectificaciones", label: "Solicitudes de rectificación" },
];

export default async function PanelRectificationPage({ params, searchParams }: PageProps<"/panel/rectificaciones/[id]">) {
  await connection();
  const [{ id }, query] = await Promise.all([params, searchParams]);
  const number = /^[1-9][0-9]{0,9}$/.test(id) ? Number(id) : null;
  const result = number === null ? { kind: "not-found" as const } : await getPanelRectification(number);

  if (result.kind !== "ok") {
    return (
      <main className={shell.page}>
        <header className={shell.header}>
          <Breadcrumbs items={crumbs} />
          <h1>Solicitud de rectificación</h1>
        </header>
        <LoadFailure
          result={result}
          notFound={{
            text: "No hay ninguna solicitud de rectificación con ese número.",
            back: { href: "/panel/rectificaciones", label: "Ver las solicitudes" },
          }}
        />
      </main>
    );
  }

  const request = result.data;
  const notices = readNotices(query, rectificationNotices, `rectificacion-${request.id}`);
  const open = request.status === "received" || request.status === "in-review";

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <Breadcrumbs items={crumbs} />
        <h1>
          Solicitud n.º {request.id}: {targetLabel(request.target)}
        </h1>
        <p className={shell.lead}>
          Estado: {statusLabels[request.status].toLowerCase()}. Recibida el{" "}
          <time dateTime={request.receivedAt} className={styles.instant}>
            {formatDateTime(request.receivedAt)}
          </time>{" "}
          (hora peninsular). Versión {request.version}.
        </p>
      </header>

      <FormNotices notices={notices} />

      <TargetSection request={request} notices={notices} />
      <SubmissionSection request={request} notices={notices} />

      {open ? (
        <>
          {request.status === "received" && <ReviewSection request={request} notices={notices} />}
          <AcceptSection request={request} notices={notices} />
          <RejectSection request={request} notices={notices} />
        </>
      ) : (
        <ResolutionSection request={request} notices={notices} />
      )}

      <TrailSection request={request} notices={notices} />
    </main>
  );
}

type SectionProps = { request: PanelRectification; notices: PageNotices };

function TargetSection({ request, notices }: SectionProps) {
  const { target } = request;
  const headingId = `${notices.idPrefix}-dato`;
  return (
    <section className={styles.panelSection} aria-labelledby={headingId}>
      <h2 id={headingId}>El dato</h2>
      <p>
        {targetLabel(target)}. Ahora está {recordStatusLabels[target.status] ?? target.status}
        {target.isDemo && "; es de demostración y la próxima carga de la demo borrará esta solicitud"}.
      </p>
      {target.excerpt && (
        <blockquote>
          <p>{target.excerpt}</p>
        </blockquote>
      )}
      <p>
        {/* Sin precarga: generaría la página antes del cambio (web/AGENTS.md, «Trampas»). */}
        <Link href={targetPanelHref(target)} prefetch={false}>
          Abrir el dato en el panel
        </Link>{" "}
        para corregirlo o retirarlo con su motivo, como siempre.
      </p>
    </section>
  );
}

function SubmissionSection({ request, notices }: SectionProps) {
  const headingId = `${notices.idPrefix}-envio`;
  const open = request.status === "received" || request.status === "in-review";
  return (
    <section className={styles.panelSection} aria-labelledby={headingId}>
      <h2 id={headingId}>Lo que se envió</h2>
      <p className={shell.sectionIntro}>Privado: no se publica en ninguna parte.</p>
      <dl className={styles.changes}>
        <div>
          <dt>Motivo</dt>
          <dd>{request.reason}</dd>
        </div>
        <div>
          <dt>Evidencia</dt>
          <dd>
            {request.evidenceUrl ? (
              // Una URL que escribió alguien de fuera: se abre sin pasarle la página de origen.
              <a href={request.evidenceUrl} rel="nofollow noopener noreferrer">
                {request.evidenceUrl}
              </a>
            ) : (
              <span className={styles.emptyValue}>(no aporta)</span>
            )}
          </dd>
        </div>
        <div>
          <dt>Contacto</dt>
          <dd>
            {request.contact ?? (
              <span className={styles.emptyValue}>{open ? "(no lo dejó)" : "(borrado al resolver la solicitud)"}</span>
            )}
          </dd>
        </div>
      </dl>
      {open && request.contact && (
        <p className={styles.hint}>
          Úsalo solo para preguntar por esta solicitud. Se borra al aceptarla o rechazarla (D-43).
        </p>
      )}
    </section>
  );
}

function ReviewSection({ request, notices }: SectionProps) {
  const headingId = `${notices.idPrefix}-revisar`;
  return (
    <section className={styles.panelSection} aria-labelledby={headingId}>
      <h2 id={headingId}>Pasar a revisión</h2>
      <form action={reviewRectificationAction} className={`${styles.form} ${styles.wide}`} aria-labelledby={headingId}>
        <input type="hidden" name="id" value={request.id} />
        <input type="hidden" name={revisionFieldNames.version} value={request.version} />
        <div className={styles.actions}>
          <button type="submit" className={shell.button}>
            Pasar a revisión
          </button>
          <span className={styles.hint}>Deja constancia en el rastro de que tu cuenta la está revisando.</span>
        </div>
      </form>
    </section>
  );
}

function changeLabel(change: RectificationChange): string {
  return `${change.action === "retired" ? "Retirada" : "Corrección"} del ${formatDateTime(change.createdAt)} por ${change.account}`;
}

function AcceptSection({ request, notices }: SectionProps) {
  const headingId = `${notices.idPrefix}-aceptar`;
  const changeId = `${notices.idPrefix}-${rectificationFieldNames.change}`;
  const invalid = notices.invalidFields.has(rectificationFieldNames.change);
  return (
    <section className={styles.panelSection} aria-labelledby={headingId}>
      <h2 id={headingId}>Aceptar</h2>
      <p className={shell.sectionIntro}>
        Primero corrige o retira el dato desde su página, con el motivo: así pasa por el historial de siempre y la web lo
        muestra. Después elige aquí ese cambio, que quedará enlazado a esta solicitud.
      </p>
      {request.candidates.length === 0 ? (
        <p className={invalid ? shell.error : shell.empty}>
          El dato no tiene ninguna corrección ni retirada desde que llegó la solicitud.{" "}
          <Link href={targetPanelHref(request.target)} prefetch={false}>
            Abrir el dato en el panel
          </Link>
          .
        </p>
      ) : (
        <form action={acceptRectificationAction} className={`${styles.form} ${styles.wide}`} aria-labelledby={headingId}>
          <input type="hidden" name="id" value={request.id} />
          <input type="hidden" name={revisionFieldNames.version} value={request.version} />
          <fieldset className={styles.fieldset}>
            <legend>Cambio que responde a la solicitud</legend>
            {request.candidates.map((change, index) => {
              const id = `${changeId}-${change.source}-${change.id}`;
              return (
                <div key={id}>
                  <input
                    type="radio"
                    id={id}
                    name={rectificationFieldNames.change}
                    value={`${change.source}:${change.id}`}
                    required
                    autoFocus={notices.focusField === rectificationFieldNames.change && index === 0}
                  />{" "}
                  <label htmlFor={id}>{changeLabel(change)}</label>
                  {change.reason && <p className={styles.hint}>Motivo: {change.reason}</p>}
                </div>
              );
            })}
          </fieldset>
          <TextAreaField
            name={rectificationFieldNames.acceptNote}
            label="Nota editorial"
            hint="Qué se ha cambiado y por qué. Queda en la solicitud y en su rastro."
            rows={3}
            required
            maxLength={limits.note}
            notices={notices}
          />
          <div className={styles.actions}>
            <button type="submit" className={shell.button}>
              Aceptar
            </button>
            <span className={styles.hint}>El contacto se borra al aceptarla.</span>
          </div>
        </form>
      )}
    </section>
  );
}

function RejectSection({ request, notices }: SectionProps) {
  const headingId = `${notices.idPrefix}-rechazar`;
  return (
    <section className={styles.panelSection} aria-labelledby={headingId}>
      <h2 id={headingId}>Rechazar</h2>
      <p className={shell.sectionIntro}>El dato no cambia. La nota explica por qué.</p>
      <form action={rejectRectificationAction} className={`${styles.form} ${styles.wide}`} aria-labelledby={headingId}>
        <input type="hidden" name="id" value={request.id} />
        <input type="hidden" name={revisionFieldNames.version} value={request.version} />
        <TextAreaField
          name={rectificationFieldNames.rejectNote}
          label="Nota editorial"
          rows={3}
          required
          maxLength={limits.note}
          notices={notices}
        />
        <div className={styles.actions}>
          <button type="submit" className={shell.button}>
            Rechazar
          </button>
          <span className={styles.hint}>El contacto se borra al rechazarla.</span>
        </div>
      </form>
    </section>
  );
}

function ResolutionSection({ request, notices }: SectionProps) {
  const headingId = `${notices.idPrefix}-resolucion`;
  const change = request.appliedChange;
  return (
    <section className={styles.panelSection} aria-labelledby={headingId}>
      <h2 id={headingId}>Resolución</h2>
      <dl className={styles.changes}>
        <div>
          <dt>Estado</dt>
          <dd>{statusLabels[request.status]}</dd>
        </div>
        <div>
          <dt>Nota editorial</dt>
          <dd>{request.editorialNote}</dd>
        </div>
        {change && (
          <div>
            <dt>Cambio aplicado</dt>
            <dd>
              {changeLabel(change)}
              {change.reason && <>. Motivo: {change.reason}</>}.{" "}
              <Link href={targetPanelHref(request.target)} prefetch={false}>
                Ver el historial del dato
              </Link>
            </dd>
          </div>
        )}
      </dl>
    </section>
  );
}

function TrailSection({ request, notices }: SectionProps) {
  const headingId = `${notices.idPrefix}-rastro`;
  return (
    <section className={styles.panelSection} aria-labelledby={headingId}>
      <h2 id={headingId}>Rastro</h2>
      <p className={shell.sectionIntro}>Del más antiguo al más reciente, en hora peninsular. Solo se ve en el panel.</p>
      <ol className={styles.revisions}>
        {request.events.map((event, index) => (
          <li key={index}>
            <h3 className={styles.revisionTitle}>
              {statusLabels[event.status]}
              {" · "}
              <time dateTime={event.createdAt} className={styles.instant}>
                {formatDateTime(event.createdAt)}
              </time>
            </h3>
            <p className={styles.revisionMeta}>
              {event.account ? `Cuenta: ${event.account}` : "Desde la web, sin cuenta"}
            </p>
            {event.note && (
              <p className={styles.revisionReason}>
                <span className={styles.revisionLabel}>Nota:</span> {event.note}
              </p>
            )}
          </li>
        ))}
      </ol>
    </section>
  );
}

import type { Metadata } from "next";
import Link from "next/link";
import { connection } from "next/server";
import { cache } from "react";
import shell from "@/app/_components/public-page.module.css";
import { DateText, SourceLink } from "@/app/_components/source";
import { formatDate } from "@/lib/format";
import {
  getPanelStatement,
  listPanelPeople,
  type PanelPersonSummary,
  type PanelResult,
  type PanelStatement,
} from "@/lib/panel-api";
import { FormNotices, SourceFieldset, TextAreaField } from "../../_components/form";
import { Breadcrumbs, LoadFailure } from "../../_components/panel-page";
import { RevisionHistory } from "../../_components/revision-history";
import { PersonSelect, StatedOnField, StatementTextField } from "../../_components/statement-fields";
import { limits, revisionFieldNames, statementFieldNames } from "../../_lib/fields";
import { readNotices, retiredStatementNotices, statementNotices, type PageNotices } from "../../_lib/notices";
import styles from "../../panel.module.css";
import { retireStatementAction, saveStatementAction, saveStatementAndPublishAction } from "../actions";

/**
 * El título de la pestaña lleva el número de la cita, quién la dijo y cuándo, para distinguir
 * varias abiertas a la vez.
 */
export async function generateMetadata({ params }: PageProps<"/panel/citas/[id]">): Promise<Metadata> {
  await connection();
  const result = await loadStatement((await params).id);
  return {
    title: result.kind === "ok" ? `${heading(result.data)} · Panel · Archivo Munin` : "Cita · Panel · Archivo Munin",
  };
}

// Lo que se edita se lee siempre de la API, sin caché, y la página espera a tenerlo (D-25).
export const instant = false;

const crumbs = [
  { href: "/panel", label: "Panel" },
  { href: "/panel/citas", label: "Citas" },
];

/**
 * El id de la URL: un número entero positivo; lo demás no se pide a la API. Con `cache`, la página
 * y su título hacen una sola petición por visita.
 */
const loadStatement = cache((id: string): Promise<PanelResult<PanelStatement>> =>
  /^[1-9][0-9]{0,9}$/.test(id) && Number(id) <= 2147483647
    ? getPanelStatement(Number(id))
    : Promise.resolve({ kind: "not-found" }),
);

/**
 * «Cita n.º 9 de…»: el número es el que se escribe en el motivo cuando una cita sustituye a otra
 * (docs/fuentes-y-evidencias.md, «Estados de un dato»).
 */
function heading(statement: PanelStatement): string {
  return `Cita n.º ${statement.id} de ${statement.person.fullName}, ${formatDate(statement.statedOn)}`;
}

/**
 * Si se puede cambiar quién la dijo: solo en un borrador, y no en uno de la demo, cuyas citas son
 * las que carga `cargar-demo` (D-25). La API lo comprueba también.
 */
function personCanChange(statement: PanelStatement): boolean {
  return statement.status === "draft" && !statement.isDemo;
}

export default async function PanelStatementPage({ params, searchParams }: PageProps<"/panel/citas/[id]">) {
  await connection();
  const [{ id }, query] = await Promise.all([params, searchParams]);
  const result = await loadStatement(id);
  // En un borrador que no es de la demo se puede cambiar la persona: hace falta la lista.
  const people = result.kind === "ok" && personCanChange(result.data) ? await listPanelPeople() : null;

  if (result.kind !== "ok" || (people !== null && people.kind !== "ok")) {
    return (
      <main className={shell.page}>
        <header className={shell.header}>
          <Breadcrumbs items={crumbs} />
          <h1>Cita</h1>
        </header>
        {result.kind !== "ok" ? (
          <LoadFailure
            result={result}
            notFound={{
              text: "No hay ninguna cita con ese número.",
              back: { href: "/panel/citas", label: "Ver las citas" },
            }}
          />
        ) : (
          people !== null && people.kind !== "ok" && <LoadFailure result={people} />
        )}
      </main>
    );
  }

  const statement = result.data;
  const notices = readNotices(
    query,
    statement.status === "retired" ? retiredStatementNotices : statementNotices,
    `cita-${statement.id}`,
  );

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <Breadcrumbs items={crumbs} />
        {/* Como `heading`, con la fecha entera en una línea. */}
        <h1>
          Cita n.º {statement.id} de {statement.person.fullName}, <DateText date={statement.statedOn} />
        </h1>
        <StatementStatusLine statement={statement} />
        {statement.isDemo && (
          <p className={shell.notice} role="note">
            Cita de demostración: es ficticia, y la próxima carga de la demo deshará los cambios que se guarden aquí y
            borrará su historial.
          </p>
        )}
      </header>

      <FormNotices notices={notices} />

      {statement.status === "retired" ? (
        <RetiredStatement statement={statement} />
      ) : (
        <>
          <StatementForm statement={statement} people={people?.kind === "ok" ? people.data : []} notices={notices} />
          <RetireSection statement={statement} notices={notices} />
        </>
      )}

      <RevisionHistory revisions={statement.revisions} record="statement" idPrefix={notices.idPrefix} />
    </main>
  );
}

/** Bajo el título: el estado, qué significa y, si se ve en la web, dónde. */
function StatementStatusLine({ statement }: { statement: PanelStatement }) {
  const { person } = statement;
  const personPage = `/panel/personas/${person.id}`;
  switch (statement.status) {
    case "draft":
      return person.status === "published" ? (
        <p className={shell.lead}>Estado: borrador. No se ve en la web hasta que se publique.</p>
      ) : (
        <p className={shell.lead}>
          Estado: borrador. No se ve en la web hasta que se publique, y{" "}
          <Link href={personPage}>la persona que la dijo</Link> también está en borrador.
        </p>
      );
    case "published":
      return person.status === "published" ? (
        <p className={shell.lead}>
          Estado: publicada. Se ve en la web:{" "}
          {/* Sin precarga: generaría la ficha antes de corregir o retirar la cita y podría guardarla
              después de que la acción invalide la caché (D-42). */}
          <Link href={`/politicos/${person.slug}`} prefetch={false}>
            ver la ficha de {person.fullName}
          </Link>
          .
        </p>
      ) : (
        <p className={shell.lead}>
          Estado: publicada, pero no se ve en la web: <Link href={personPage}>la persona que la dijo</Link> está en
          borrador. Se verá cuando se publique.
        </p>
      );
    case "retired":
      return (
        <p className={shell.lead}>
          Estado: retirada. Ya no se ve en la web y no se puede editar ni volver a publicar; se conserva aquí con su
          historial.
        </p>
      );
  }
}

/**
 * El formulario de una cita. En un borrador, «Guardar borrador» y «Guardar y publicar»; en una
 * publicada, «Guardar corrección», que exige el motivo y se ve en la web al guardarla, con su fecha.
 */
function StatementForm({
  statement,
  people,
  notices,
}: {
  statement: PanelStatement;
  people: PanelPersonSummary[];
  notices: PageNotices;
}) {
  const published = statement.status === "published";
  const actionsHintId = `${notices.idPrefix}-botones-ayuda`;

  return (
    // La clave cambia con cada guardado: el formulario se vuelve a crear con lo que hay en la
    // base, también cuando se navega con JavaScript.
    <form
      key={statement.updatedAt}
      action={saveStatementAction}
      className={`${styles.form} ${styles.wide}`}
      aria-label="Datos de la cita"
    >
      <input type="hidden" name="id" value={statement.id} />
      <input type="hidden" name={revisionFieldNames.version} value={statement.updatedAt} />

      {personCanChange(statement) ? (
        <PersonSelect people={people} selectedId={statement.person.id} notices={notices} />
      ) : (
        <div className={styles.field}>
          <span className={styles.fieldLabel}>Quién la dijo</span>
          <p className={styles.fixedValue}>{statement.person.fullName}</p>
          <p className={styles.hint}>
            {published
              ? "No cambia en una cita publicada: si se le atribuyó por error, crea otra cita con quien la dijo y retira esta, con el número de la nueva en el motivo."
              : "No cambia en una cita de la demo."}
          </p>
          <input type="hidden" name={statementFieldNames.person} value={statement.person.id} />
        </div>
      )}

      <StatementTextField defaultValue={statement.text} notices={notices} />
      <StatedOnField defaultValue={statement.statedOn} notices={notices} />

      {statement.topics.length > 0 && (
        <div className={styles.field}>
          <span className={styles.fieldLabel}>
            {statement.topics.length === 1 ? "Tema del archivo" : "Temas del archivo"}
          </span>
          <p className={styles.fixedValue}>{statement.topics.join(", ")}</p>
          <p className={styles.hint}>Los temas aún no se asignan desde el panel.</p>
        </div>
      )}

      <SourceFieldset
        legend="Fuente de la cita"
        hint="Donde se recoge: el Diario de Sesiones o la página oficial de la intervención. Para publicar hacen falta la URL, el título y la fecha de consulta."
        referenceHint="Dónde está la cita dentro de la fuente: página, sección o minuto de la grabación."
        source={statement.source}
        reference={statement.reference}
        required={published}
        notices={notices}
      />

      {published ? (
        <>
          <TextAreaField
            name={revisionFieldNames.reason}
            label="Motivo de la corrección"
            hint={`Qué se corrige y por qué, en un párrafo de hasta ${limits.reason} caracteres y sin datos personales de terceros. Si has vuelto a abrir la fuente, actualiza también su fecha de consulta. Queda en el historial del panel; la web solo indica la fecha de la corrección.`}
            required
            rows={3}
            maxLength={limits.reason}
            notices={notices}
          />
          <div className={styles.actions}>
            <button type="submit" className={shell.button} aria-describedby={actionsHintId}>
              Guardar corrección
            </button>
            <span id={actionsHintId} className={styles.hint}>
              La corrección se ve en la web al guardarla.
            </span>
          </div>
        </>
      ) : (
        <div className={styles.actions}>
          {/* El primero es el que envía Intro: guardar sin publicar. */}
          <button type="submit" className={shell.button}>
            Guardar borrador
          </button>
          <button
            type="submit"
            formAction={saveStatementAndPublishAction}
            className={shell.button}
            aria-describedby={actionsHintId}
          >
            Guardar y publicar
          </button>
          <span id={actionsHintId} className={styles.hint}>
            {statement.person.status === "published"
              ? "Publicar la pone en la web, y hace falta la fuente."
              : "Para publicar hace falta la fuente. No se verá en la web hasta que se publique la persona que la dijo."}
          </span>
        </div>
      )}
    </form>
  );
}

/**
 * «Retirar», en su propio formulario: el motivo es obligatorio y no tiene vuelta atrás (D-25). Lo
 * que se haya escrito en el formulario de arriba no se guarda.
 */
function RetireSection({ statement, notices }: { statement: PanelStatement; notices: PageNotices }) {
  const headingId = `${notices.idPrefix}-retirar`;
  const draft = statement.status === "draft";
  const title = draft ? "Retirar el borrador" : "Retirar la cita";

  return (
    <section className={styles.panelSection} aria-labelledby={headingId}>
      <h2 id={headingId}>{title}</h2>
      <p className={shell.sectionIntro}>
        {draft
          ? "Retíralo si no se va a publicar. No se puede deshacer: el borrador se queda aquí, retirado, con su historial."
          : "No volverá a verse en la ficha ni en la búsqueda, y no se puede deshacer: se queda aquí, retirada, con su historial. Si hay un error que se puede arreglar, corrígela en lugar de retirarla."}
      </p>
      <form
        key={statement.updatedAt}
        action={retireStatementAction}
        className={`${styles.form} ${styles.wide}`}
        aria-labelledby={headingId}
      >
        <input type="hidden" name="id" value={statement.id} />
        <input type="hidden" name={revisionFieldNames.version} value={statement.updatedAt} />
        <TextAreaField
          name={revisionFieldNames.retireReason}
          label="Motivo de la retirada"
          hint={`Por qué se retira, en un párrafo de hasta ${limits.reason} caracteres y sin datos personales de terceros. Si la sustituye otra cita, indica su número, el que lleva en su título («Cita n.º…»). Queda en el historial del panel; no se ve en la web.`}
          required
          rows={3}
          maxLength={limits.reason}
          notices={notices}
        />
        <div className={styles.actions}>
          <button type="submit" className={shell.button}>
            {title}
          </button>
        </div>
      </form>
    </section>
  );
}

/** Una cita retirada ya no se edita: sus datos, tal como quedaron. */
function RetiredStatement({ statement }: { statement: PanelStatement }) {
  const { source } = statement;
  return (
    <dl className={styles.facts}>
      <div>
        <dt>Quién la dijo</dt>
        <dd>{statement.person.fullName}</dd>
      </div>
      <div>
        <dt>Texto de la cita</dt>
        <dd>
          <blockquote className={styles.quote}>
            <p>{statement.text}</p>
          </blockquote>
        </dd>
      </div>
      <div>
        <dt>Fecha en que se dijo</dt>
        <dd>
          <DateText date={statement.statedOn} />
        </dd>
      </div>
      <div>
        <dt>Fuente de la cita</dt>
        <dd>
          {source === null ? (
            "Sin fuente"
          ) : (
            <>
              <SourceLink source={source} />
              {source.publisher && ` · ${source.publisher}`} · consultada el <DateText date={source.accessedOn} />
            </>
          )}
        </dd>
      </div>
      {statement.reference && (
        <div>
          <dt>Referencia</dt>
          <dd>{statement.reference}</dd>
        </div>
      )}
    </dl>
  );
}

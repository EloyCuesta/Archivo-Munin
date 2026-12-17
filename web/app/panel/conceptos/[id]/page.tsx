import type { Metadata } from "next";
import { connection } from "next/server";
import shell from "@/app/_components/public-page.module.css";
import { natureLabels } from "@/lib/economic-concepts";
import { getPanelConcept, getPanelConceptOptions, type PanelEconomicConcept } from "@/lib/panel-api";
import { FormNotices, TextAreaField } from "../../_components/form";
import { Breadcrumbs, LoadFailure } from "../../_components/panel-page";
import { RevisionHistory } from "../../_components/revision-history";
import { limits, revisionFieldNames } from "../../_lib/fields";
import { conceptNotices, readNotices, type PageNotices } from "../../_lib/notices";
import styles from "../../panel.module.css";
import { retireConceptAction, saveConceptAction, saveConceptAndPublishAction } from "../actions";
import { ConceptFields } from "../concept-fields";

export const metadata: Metadata = {
  title: "Concepto · Panel · Archivo Munin",
};

// Como el resto del panel: sin caché, y la página espera a tener los datos (D-23).
export const instant = false;

const crumbs = [
  { href: "/panel", label: "Panel" },
  { href: "/panel/conceptos", label: "Retribuciones y pagos" },
];

const statusLabels = { draft: "Borrador", published: "Publicado", retired: "Retirado" } as const;

export default async function PanelConceptPage({ params, searchParams }: PageProps<"/panel/conceptos/[id]">) {
  await connection();
  const [{ id }, query] = await Promise.all([params, searchParams]);
  const number = /^[1-9][0-9]{0,9}$/.test(id) ? Number(id) : null;
  const [result, options] = await Promise.all([
    number === null ? Promise.resolve({ kind: "not-found" as const }) : getPanelConcept(number),
    getPanelConceptOptions(),
  ]);

  if (result.kind !== "ok" || options.kind !== "ok") {
    return (
      <main className={shell.page}>
        <header className={shell.header}>
          <Breadcrumbs items={crumbs} />
          <h1>Concepto</h1>
        </header>
        <LoadFailure
          result={result.kind !== "ok" ? result : (options as Exclude<typeof options, { kind: "ok" }>)}
          notFound={{
            text: "No hay ningún concepto con ese número.",
            back: { href: "/panel/conceptos", label: "Ver los conceptos" },
          }}
        />
      </main>
    );
  }

  const concept = result.data;
  const notices = readNotices(query, conceptNotices, `concepto-${concept.id}`);

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <Breadcrumbs items={crumbs} />
        <h1>
          {concept.name} (n.º {concept.id})
        </h1>
        <p className={shell.lead}>
          {statusLabels[concept.status]} · {natureLabels[concept.nature].name} · versión {concept.version}
        </p>
        {concept.isDemo && (
          <p className={shell.notice} role="note">
            Concepto de demostración: es ficticio, y la próxima carga de la demo deshará los cambios que se guarden aquí y
            borrará su historial. Su fuente es de demostración, así que no se puede publicar desde el panel.
          </p>
        )}
      </header>

      <FormNotices notices={notices} />

      {concept.status === "retired" ? (
        <p className={shell.empty}>Concepto retirado: no se edita ni se vuelve a publicar. Si hace falta, crea otro.</p>
      ) : (
        <>
          <form
            key={concept.version}
            action={saveConceptAction}
            className={`${styles.form} ${styles.wide}`}
            aria-label="Datos del concepto"
          >
            <input type="hidden" name="id" value={concept.id} />
            <input type="hidden" name={revisionFieldNames.version} value={concept.version} />
            <ConceptFields concept={concept} options={options.data} notices={notices} />
            <Buttons concept={concept} notices={notices} />
          </form>
          <RetireSection concept={concept} notices={notices} />
        </>
      )}

      <RevisionHistory revisions={concept.revisions} record="concept" idPrefix={notices.idPrefix} />
    </main>
  );
}

function Buttons({ concept, notices }: { concept: PanelEconomicConcept; notices: PageNotices }) {
  const hintId = `${notices.idPrefix}-botones-ayuda`;
  if (concept.status === "published") {
    return (
      <>
        <TextAreaField
          name={revisionFieldNames.reason}
          label="Motivo de la corrección"
          hint={`Qué se corrige y por qué, en un párrafo de hasta ${limits.reason} caracteres. Queda en el historial del panel.`}
          rows={3}
          maxLength={limits.reason}
          notices={notices}
        />
        <div className={styles.actions}>
          <button type="submit" className={shell.button} aria-describedby={hintId}>
            Guardar corrección
          </button>
          <span id={hintId} className={styles.hint}>
            La corrección se ve en la web al guardarla.
          </span>
        </div>
      </>
    );
  }
  return (
    <div className={styles.actions}>
      <button type="submit" className={shell.button}>
        Guardar borrador
      </button>
      <button type="submit" formAction={saveConceptAndPublishAction} className={shell.button} aria-describedby={hintId}>
        Guardar y publicar
      </button>
      <span id={hintId} className={styles.hint}>
        Publicar lo pone en la web, y hace falta una fuente que no sea de demostración.
      </span>
    </div>
  );
}

/** «Retirar», en su propio formulario: el motivo es obligatorio y no tiene vuelta atrás. */
function RetireSection({ concept, notices }: { concept: PanelEconomicConcept; notices: PageNotices }) {
  const headingId = `${notices.idPrefix}-retirar`;
  return (
    <section className={styles.panelSection} aria-labelledby={headingId}>
      <h2 id={headingId}>Retirar el concepto</h2>
      <p className={shell.sectionIntro}>
        Deja de verse en la web y no se puede deshacer: se queda aquí, retirado, con su historial. Si hay un error que se
        puede arreglar, corrígelo en lugar de retirarlo.
      </p>
      <form
        key={concept.version}
        action={retireConceptAction}
        className={`${styles.form} ${styles.wide}`}
        aria-labelledby={headingId}
      >
        <input type="hidden" name="id" value={concept.id} />
        <input type="hidden" name={revisionFieldNames.version} value={concept.version} />
        <TextAreaField
          name={revisionFieldNames.retireReason}
          label="Motivo de la retirada"
          rows={3}
          required
          maxLength={limits.reason}
          notices={notices}
        />
        <div className={styles.actions}>
          <button type="submit" className={shell.button}>
            Retirar
          </button>
        </div>
      </form>
    </section>
  );
}

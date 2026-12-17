import type { Metadata } from "next";
import { connection } from "next/server";
import shell from "@/app/_components/public-page.module.css";
import { getPanelConceptOptions } from "@/lib/panel-api";
import { FormNotices } from "../../_components/form";
import { Breadcrumbs, LoadFailure } from "../../_components/panel-page";
import { newConceptNotices, readNotices } from "../../_lib/notices";
import styles from "../../panel.module.css";
import { createConceptAction } from "../actions";
import { ConceptFields } from "../concept-fields";

export const metadata: Metadata = {
  title: "Nuevo concepto · Panel · Archivo Munin",
};

// Las listas de instituciones y cargos se piden a la API y el aviso depende de la URL (D-23).
export const instant = false;

export default async function NewConceptPage({ searchParams }: PageProps<"/panel/conceptos/nuevo">) {
  await connection();
  const [query, options] = await Promise.all([searchParams, getPanelConceptOptions()]);
  const notices = readNotices(query, newConceptNotices, "nuevo-concepto", true);

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <Breadcrumbs
          items={[
            { href: "/panel", label: "Panel" },
            { href: "/panel/conceptos", label: "Retribuciones y pagos" },
          ]}
        />
        <h1>Nuevo concepto</h1>
        <p className={shell.lead}>
          Se crea como borrador, que no se ve en la web. Después, en su página, se revisa y se publica.
        </p>
      </header>

      {options.kind !== "ok" ? (
        <LoadFailure result={options} />
      ) : (
        <>
          <FormNotices notices={notices} />
          <form action={createConceptAction} className={`${styles.form} ${styles.wide}`} aria-label="Nuevo concepto">
            <ConceptFields concept={null} options={options.data} notices={notices} />
            <div className={styles.actions}>
              <button type="submit" className={shell.button}>
                Crear borrador
              </button>
            </div>
          </form>
        </>
      )}
    </main>
  );
}

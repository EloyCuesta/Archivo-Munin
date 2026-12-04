import type { Metadata } from "next";
import { connection } from "next/server";
import shell from "@/app/_components/public-page.module.css";
import { Field, FormNotices } from "../../_components/form";
import { Breadcrumbs } from "../../_components/panel-page";
import { limits } from "../../_lib/fields";
import { newPersonNotices, readNotices } from "../../_lib/notices";
import styles from "../../panel.module.css";
import { createPersonAction } from "../actions";

export const metadata: Metadata = {
  title: "Nueva persona · Panel · Archivo Munin",
};

// El aviso depende de la URL: la página espera a leerla, también sin JavaScript (D-19).
export const instant = false;

export default async function NewPersonPage({ searchParams }: PageProps<"/panel/personas/nueva">) {
  await connection();
  const notices = readNotices(await searchParams, newPersonNotices, "nueva-persona", true);

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <Breadcrumbs
          items={[
            { href: "/panel", label: "Panel" },
            { href: "/panel/personas", label: "Personas" },
          ]}
        />
        <h1>Nueva persona</h1>
        <p className={shell.lead}>
          Se crea como borrador, que no se ve en la web. Después, en su página, se añaden la fuente y su enlace, y se
          publica.
        </p>
      </header>

      <FormNotices notices={notices} />

      <form action={createPersonAction} className={`${styles.form} ${styles.wide}`} aria-label="Nueva persona">
        <Field
          name="nombre"
          label="Nombre completo"
          hint="Tal como figura en la ficha oficial de su cargo en la institución o en el BOE. Dos personas pueden llamarse igual: su enlace las distingue."
          required
          maxLength={limits.personName}
          autoComplete="off"
          notices={notices}
        />
        <div className={styles.actions}>
          <button type="submit" className={shell.button}>
            Crear borrador
          </button>
        </div>
      </form>
    </main>
  );
}

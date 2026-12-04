import type { Metadata } from "next";
import { connection } from "next/server";
import shell from "@/app/_components/public-page.module.css";
import { Field, FormNotices } from "../../_components/form";
import { Breadcrumbs } from "../../_components/panel-page";
import { limits } from "../../_lib/fields";
import { newPartyNotices, readNotices } from "../../_lib/notices";
import styles from "../../panel.module.css";
import { createPartyAction } from "../actions";

export const metadata: Metadata = {
  title: "Nuevo partido · Panel · Archivo Munin",
};

// El aviso depende de la URL: la página espera a leerla, también sin JavaScript (D-19).
export const instant = false;

export default async function NewPartyPage({ searchParams }: PageProps<"/panel/partidos/nuevo">) {
  await connection();
  const notices = readNotices(await searchParams, newPartyNotices, "nuevo-partido", true);

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <Breadcrumbs
          items={[
            { href: "/panel", label: "Panel" },
            { href: "/panel/partidos", label: "Partidos" },
          ]}
        />
        <h1>Nuevo partido</h1>
        <p className={shell.lead}>
          Se crea como borrador, que no se ve en la web. Después, en su página, se añaden la fuente y su enlace, y se
          publica.
        </p>
      </header>

      <FormNotices notices={notices} />

      <form action={createPartyAction} className={`${styles.form} ${styles.wide}`} aria-label="Nuevo partido">
        <Field
          name="nombre"
          label="Nombre"
          hint="Tal como figura en el Registro de Partidos Políticos del Ministerio del Interior o en el BOE."
          required
          maxLength={limits.partyName}
          notices={notices}
        />
        <Field
          name="siglas"
          label="Siglas (opcional)"
          maxLength={limits.shortName}
          autoCapitalize="characters"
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

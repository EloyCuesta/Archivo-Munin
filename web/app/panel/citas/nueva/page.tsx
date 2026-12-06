import type { Metadata } from "next";
import Link from "next/link";
import { connection } from "next/server";
import shell from "@/app/_components/public-page.module.css";
import { listPanelPeople } from "@/lib/panel-api";
import { FormNotices } from "../../_components/form";
import { Breadcrumbs, LoadFailure } from "../../_components/panel-page";
import {
  PersonSelect,
  quotablePeople,
  StatedOnField,
  StatementTextField,
} from "../../_components/statement-fields";
import { newStatementNotices, readNotices } from "../../_lib/notices";
import styles from "../../panel.module.css";
import { createStatementAction } from "../actions";

export const metadata: Metadata = {
  title: "Nueva cita · Panel · Archivo Munin",
};

// La lista de personas se pide a la API y el aviso depende de la URL: la página espera a tener
// las dos cosas, también sin JavaScript (D-19 y D-25).
export const instant = false;

export default async function NewStatementPage({ searchParams }: PageProps<"/panel/citas/nueva">) {
  await connection();
  const [query, people] = await Promise.all([searchParams, listPanelPeople()]);
  const notices = readNotices(query, newStatementNotices, "nueva-cita", true);

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <Breadcrumbs
          items={[
            { href: "/panel", label: "Panel" },
            { href: "/panel/citas", label: "Citas" },
          ]}
        />
        <h1>Nueva cita</h1>
        <p className={shell.lead}>
          Se crea como borrador, que no se ve en la web. Después, en su página, se añade la fuente que la recoge y se
          publica.
        </p>
      </header>

      {people.kind !== "ok" ? (
        <LoadFailure result={people} />
      ) : quotablePeople(people.data).length === 0 ? (
        <p className={shell.empty}>
          Aún no hay personas a las que atribuir una cita: las de la demo solo tienen las citas de la demo. Para crear una
          cita, <Link href="/panel/personas/nueva">crea antes la persona</Link> que la dijo.
        </p>
      ) : (
        <>
          <FormNotices notices={notices} />
          <form action={createStatementAction} className={`${styles.form} ${styles.wide}`} aria-label="Nueva cita">
            <PersonSelect people={people.data} selectedId={null} notices={notices} />
            <StatementTextField defaultValue="" notices={notices} />
            <StatedOnField defaultValue="" notices={notices} />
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

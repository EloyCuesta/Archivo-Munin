import type { Metadata } from "next";
import Link from "next/link";
import { connection } from "next/server";
import { ApiUnavailable } from "@/app/_components/api-unavailable";
import shell from "@/app/_components/public-page.module.css";
import { listPeople, type PublicPersonSummary } from "@/lib/people";

export const metadata: Metadata = {
  title: "Políticos · Archivo Munin",
};

// El listado se pide en cada visita, nunca al compilar (la compilación no tiene API), y la
// página espera a tenerlo en lugar de mostrar antes un texto de espera: así llega entero en
// el HTML, también a quien navega sin JavaScript (D-19).
export const instant = false;

export default async function PeoplePage() {
  await connection();

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <h1>Políticos</h1>
        <p className={shell.lead}>
          Las personas con ficha en Archivo Munin, por orden alfabético del nombre. No es una lista completa: la web cubre una
          muestra de perfiles revisados. Cada ficha muestra sus cargos, sus grupos y partidos y sus declaraciones, con
          la fuente de cada dato.
        </p>
      </header>
      <PeopleList />
    </main>
  );
}

/** El listado, o un aviso en su lugar si la API no responde. */
async function PeopleList() {
  let people: PublicPersonSummary[];
  try {
    people = await listPeople();
  } catch (error) {
    console.error("No se ha podido cargar el listado de personas:", error);
    return <ApiUnavailable />;
  }

  if (people.length === 0) {
    return <p className={shell.empty}>Aún no hay personas publicadas.</p>;
  }

  return (
    <>
      {people.some((person) => person.isDemo) && (
        <p className={shell.notice} role="note">
          El listado incluye fichas de demostración, con datos ficticios.
        </p>
      )}
      <ul className={shell.records}>
        {people.map((person) => (
          <li key={person.slug}>
            <Link href={`/politicos/${person.slug}`}>{person.fullName}</Link>
          </li>
        ))}
      </ul>
    </>
  );
}

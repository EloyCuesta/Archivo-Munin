import type { Metadata } from "next";
import Link from "next/link";
import { connection } from "next/server";
import { ApiUnavailable } from "@/app/_components/api-unavailable";
import shell from "@/app/_components/public-page.module.css";
import { listParties } from "@/lib/parties";
import type { PublicParty } from "@/lib/people";

export const metadata: Metadata = {
  title: "Partidos · Archivo Munin",
};

// Como el de personas: se pide en cada visita y llega entero en el HTML (D-19).
export const instant = false;

export default async function PartiesPage() {
  await connection();

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <h1>Partidos</h1>
        <p className={shell.lead}>
          Los partidos con ficha en Archivo Munin, por orden alfabético del nombre. No es una lista completa: la web cubre una
          muestra de perfiles revisados. Cada ficha muestra las personas cuya pertenencia al partido consta en la
          fuente oficial de su cargo, con su periodo.
        </p>
      </header>
      <PartyList />
    </main>
  );
}

/** El listado, o un aviso en su lugar si la API no responde. */
async function PartyList() {
  let parties: PublicParty[];
  try {
    parties = await listParties();
  } catch (error) {
    console.error("No se ha podido cargar el listado de partidos:", error);
    return <ApiUnavailable />;
  }

  if (parties.length === 0) {
    return <p className={shell.empty}>Aún no hay partidos publicados.</p>;
  }

  return (
    <>
      {parties.some((party) => party.isDemo) && (
        <p className={shell.notice} role="note">
          El listado incluye fichas de demostración, con datos ficticios.
        </p>
      )}
      <ul className={shell.records}>
        {parties.map((party) => (
          <li key={party.slug}>
            <Link href={`/partidos/${party.slug}`}>{party.name}</Link>
            {party.shortName && <span className={shell.muted}> · {party.shortName}</span>}
          </li>
        ))}
      </ul>
    </>
  );
}

import type { Metadata } from "next";
import Link from "next/link";
import { connection } from "next/server";
import { ApiUnavailable } from "@/app/_components/api-unavailable";
import shell from "@/app/_components/public-page.module.css";
import { listRegionalInstitutions, type PublicInstitutionSummary } from "@/lib/institutions";

export const metadata: Metadata = {
  title: "Parlamentos autonómicos · Archivo Munin",
};

// Como el listado de políticos (D-19): se pide en cada visita y llega entero en el HTML.
export const instant = false;

export default async function RegionalPage() {
  await connection();

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <h1>Parlamentos autonómicos</h1>
        <p className={shell.lead}>
          Las cámaras autonómicas que cubre Archivo Munin, con sus grupos y sus diputados. Cada cámara muestra solo sus
          cargos; el listado completo de personas está en <Link href="/politicos">Políticos</Link>.
        </p>
      </header>
      <InstitutionList />
    </main>
  );
}

/** El listado, o un aviso en su lugar si la API no responde. */
async function InstitutionList() {
  let institutions: PublicInstitutionSummary[];
  try {
    institutions = await listRegionalInstitutions();
  } catch (error) {
    console.error("No se ha podido cargar el listado de instituciones:", error);
    return <ApiUnavailable />;
  }

  if (institutions.length === 0) {
    return <p className={shell.empty}>Aún no hay parlamentos autonómicos registrados.</p>;
  }

  return (
    <>
      {institutions.some((institution) => institution.isDemo) && (
        <p className={shell.notice} role="note">
          El listado incluye una cámara de demostración, con datos ficticios.
        </p>
      )}
      <ul className={shell.records}>
        {institutions.map((institution) => (
          <li key={institution.slug}>
            <span className={shell.recordTitle}>
              <Link href={`/autonomicos/${institution.slug}`}>{institution.name}</Link>
            </span>
            {institution.territory && <span className={shell.recordLine}>{institution.territory}</span>}
          </li>
        ))}
      </ul>
    </>
  );
}

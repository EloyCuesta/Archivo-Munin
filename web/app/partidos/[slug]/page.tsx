import { SubjectPolicies } from "@/app/temas/policies";
import { Suspense } from "react";
import type { Metadata } from "next";
import Link from "next/link";
import { notFound } from "next/navigation";
import { NameOrigin, Origin, Period } from "@/app/_components/source";
import { RectifyLink } from "@/app/_components/rectify-link";
import shell from "@/app/_components/public-page.module.css";
import { getParty, type PublicPartyPerson } from "@/lib/parties";

// Como la ficha de una persona (D-14): la página completa es estática y la primera visita
// espera a generarla, para que un slug que no existe dé un 404 de verdad (web/AGENTS.md).
export const ensureStatic = "navigation";
export const instant = false;

// Un marcador que nunca es un slug válido: la compilación no llama a la API.
const BUILD_PLACEHOLDER = "__compilacion__";

export function generateStaticParams() {
  return [{ slug: BUILD_PLACEHOLDER }];
}

function loadParty(slug: string) {
  return slug === BUILD_PLACEHOLDER ? Promise.resolve(null) : getParty(slug);
}

export async function generateMetadata({ params }: PageProps<"/partidos/[slug]">): Promise<Metadata> {
  const party = await loadParty((await params).slug);
  if (!party) {
    notFound();
  }
  return { title: `${party.name} · Archivo Munin` };
}

export default async function PartyPage({ params }: PageProps<"/partidos/[slug]">) {
  const party = await loadParty((await params).slug);
  if (!party) {
    notFound();
  }

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <h1>{party.name}</h1>
        {party.shortName && <p className={shell.lead}>Siglas: {party.shortName}</p>}
        <p className={`${shell.lead} ${shell.small}`}>
          <NameOrigin
            label={party.shortName ? "Fuente del nombre y las siglas" : "Fuente del nombre"}
            source={party.source}
            reference={party.reference}
          />
        </p>
        <RectifyLink kind="party" refValue={party.slug} about={`de la ficha de ${party.name}`} />
        {party.isDemo && (
          <p className={shell.notice} role="note">
            Ficha de demostración: el partido y todos sus datos (personas, periodos y fuentes) son ficticios.
          </p>
        )}
      </header>

      <section aria-labelledby="personas">
        <h2 id="personas">Personas</h2>
        <p className={shell.sectionIntro}>
          Personas con ficha cuya pertenencia a este partido consta en la fuente oficial de su cargo, por orden
          alfabético y con cada periodo.
        </p>
        {party.people.length === 0 ? (
          <p className={shell.empty}>Aún no hay personas con pertenencia documentada a este partido.</p>
        ) : (
          <ul className={shell.records}>
            {party.people.map((entry) => (
              <PersonItem key={entry.person.slug} entry={entry} />
            ))}
          </ul>
        )}
      </section>
      <section aria-labelledby="temas">
        <h2 id="temas">Posiciones por tema</h2>
        <Suspense fallback={<p>Consultando evidencias…</p>}>
          <SubjectPolicies slug={party.slug} party={true} />
        </Suspense>
      </section>
    </main>
  );
}

/** Una persona, enlazada a su ficha, con cada periodo de pertenencia y su fuente. */
function PersonItem({ entry }: { entry: PublicPartyPerson }) {
  return (
    <li>
      <span className={shell.recordTitle}>
        <Link href={`/politicos/${entry.person.slug}`}>{entry.person.fullName}</Link>
      </span>
      <ul className={shell.periods}>
        {entry.periods.map((period, index) => (
          <li key={index}>
            <span className={shell.recordLine}>
              <Period startsOn={period.startsOn} endsOn={period.endsOn} />
            </span>
            <div className={shell.small}>
              <Origin source={period.source} reference={period.reference} />
            </div>
          </li>
        ))}
      </ul>
    </li>
  );
}

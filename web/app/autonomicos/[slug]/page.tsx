import type { Metadata } from "next";
import Link from "next/link";
import { notFound } from "next/navigation";
import shell from "@/app/_components/public-page.module.css";
import { FixedText, NameOrigin, Origin, Period } from "@/app/_components/source";
import {
  getInstitution,
  type PublicInstitutionGroup,
  type PublicInstitutionLegislature,
  type PublicInstitutionPerson,
} from "@/lib/institutions";
import styles from "./regional.module.css";

// Como la ficha de una persona (web/AGENTS.md): la página completa es estática y la primera
// visita espera a generarla, para que una cámara que no existe dé un 404 de verdad.
export const ensureStatic = "navigation";
export const instant = false;

// Un marcador que nunca es un slug válido: la compilación no llama a la API.
const BUILD_PLACEHOLDER = "__compilacion__";

export function generateStaticParams() {
  return [{ slug: BUILD_PLACEHOLDER }];
}

/** Una cámara autonómica que existe, o null. Una institución estatal no tiene apartado aquí. */
async function loadRegional(slug: string) {
  if (slug === BUILD_PLACEHOLDER) {
    return null;
  }
  const institution = await getInstitution(slug);
  return institution?.scope === "regional" ? institution : null;
}

export async function generateMetadata({ params }: PageProps<"/autonomicos/[slug]">): Promise<Metadata> {
  const institution = await loadRegional((await params).slug);
  if (!institution) {
    notFound();
  }
  return { title: `${institution.name} · Archivo Munin` };
}

export default async function RegionalInstitutionPage({ params }: PageProps<"/autonomicos/[slug]">) {
  const institution = await loadRegional((await params).slug);
  if (!institution) {
    notFound();
  }

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <p className={`${shell.lead} ${shell.small}`}>
          <Link href="/autonomicos" className={styles.up}>
            Parlamentos autonómicos
          </Link>
        </p>
        <h1>{institution.name}</h1>
        {institution.territory && <p className={shell.lead}>Cámara autonómica de {institution.territory}.</p>}
        <p className={`${shell.lead} ${shell.small}`}>
          <NameOrigin label="Fuente del nombre" source={institution.source} reference={institution.reference} />
        </p>
        <p className={shell.small}>
          <Link href={`/instituciones/${institution.slug}/retribuciones`}>Retribuciones según la norma</Link>: lo que
          corresponde a cada cargo de esta cámara.
        </p>
        {institution.isDemo && (
          <p className={shell.notice} role="note">
            Cámara de demostración: la institución y todos sus datos (legislaturas, grupos, personas y fuentes) son
            ficticios.
          </p>
        )}
      </header>

      <section aria-labelledby="diputados">
        <h2 id="diputados">Diputados</h2>
        <p className={shell.sectionIntro}>
          Las personas con ficha y un cargo en esta cámara, por orden alfabético, con cada cargo y su periodo. Solo los
          cargos de esta cámara. Para ver quién lo tenía en una fecha,{" "}
          <Link href={`/politicos?camara=${institution.slug}`}>filtra en Políticos</Link>.
        </p>
        {institution.people.length === 0 ? (
          <p className={shell.empty}>Aún no hay diputados con ficha en esta cámara.</p>
        ) : (
          <ul className={shell.records}>
            {institution.people.map((entry) => (
              <PersonItem key={entry.person.slug} entry={entry} />
            ))}
          </ul>
        )}
      </section>

      <section aria-labelledby="grupos">
        <h2 id="grupos">Legislaturas y grupos</h2>
        <p className={shell.sectionIntro}>
          Cada legislatura con su periodo y sus grupos parlamentarios, con la fuente de cada uno. Un grupo es de una sola
          legislatura y no es un partido.
        </p>
        {institution.legislatures.length === 0 ? (
          <p className={shell.empty}>Aún no hay legislaturas registradas en esta cámara.</p>
        ) : (
          institution.legislatures.map((legislature) => (
            <LegislatureBlock key={legislature.name} legislature={legislature} />
          ))
        )}
      </section>
    </main>
  );
}

/** Una persona, enlazada a su ficha, con cada cargo en la cámara, su periodo y su fuente. */
function PersonItem({ entry }: { entry: PublicInstitutionPerson }) {
  return (
    <li>
      <span className={shell.recordTitle}>
        <Link href={`/politicos/${entry.person.slug}`}>{entry.person.fullName}</Link>
      </span>
      <ul className={shell.periods}>
        {entry.positions.map((position, index) => (
          <li key={index}>
            <span className={shell.recordLine}>
              {position.title}, {position.legislature}
            </span>
            <span className={shell.recordLine}>
              <Period startsOn={position.startsOn} endsOn={position.endsOn} />
            </span>
            <div className={shell.small}>
              <Origin source={position.source} reference={position.reference} />
            </div>
          </li>
        ))}
      </ul>
    </li>
  );
}

/** Una legislatura con su periodo, su fuente y sus grupos. */
function LegislatureBlock({ legislature }: { legislature: PublicInstitutionLegislature }) {
  return (
    <div className={styles.legislature}>
      <h3>{legislature.name}</h3>
      <p className={shell.small}>
        {legislature.source ? (
          <Origin source={legislature.source} reference={legislature.reference}>
            <Period startsOn={legislature.startsOn} endsOn={legislature.endsOn} />
          </Origin>
        ) : (
          <>
            <Period startsOn={legislature.startsOn} endsOn={legislature.endsOn} />. Fuente:{" "}
            <FixedText text="Pendiente de revisar" />
          </>
        )}
      </p>
      {legislature.groups.length === 0 ? (
        <p className={shell.empty}>Aún no hay grupos registrados en esta legislatura.</p>
      ) : (
        <ul className={shell.records}>
          {legislature.groups.map((group) => (
            <GroupItem key={group.name} group={group} />
          ))}
        </ul>
      )}
    </div>
  );
}

/** Un grupo con su periodo y su fuente, y el partido de su lista si está publicado (D-32). */
function GroupItem({ group }: { group: PublicInstitutionGroup }) {
  return (
    <li>
      <span className={shell.recordTitle}>
        {group.name}
        {group.shortName && <span className={shell.muted}> ({group.shortName})</span>}
      </span>
      <div className={shell.small}>
        {group.source ? (
          <Origin source={group.source} reference={group.reference}>
            <Period startsOn={group.startsOn} endsOn={group.endsOn} />
          </Origin>
        ) : (
          <>
            <Period startsOn={group.startsOn} endsOn={group.endsOn} />. Fuente:{" "}
            <FixedText text="Pendiente de revisar" />
          </>
        )}
      </div>
      {group.parties.length === 0 ? (
        <span className={shell.recordLine}>
          Partido de su lista:{" "}
          <FixedText text={group.unpublishedParties > 0 ? "Pendiente de revisar" : "Sin dato publicado"} />
        </span>
      ) : (
        <>
          {group.parties.map((link) => (
          <div key={link.party.slug}>
            <span className={shell.recordLine}>
              Partido de su lista: <Link href={`/partidos/${link.party.slug}`}>{link.party.name}</Link>
            </span>
            <div className={shell.small}>
              <Origin source={link.source} reference={link.reference} />
            </div>
          </div>
          ))}
          {/* Una lista de varios partidos con alguno en borrador: no se da por completa. */}
          {group.unpublishedParties > 0 && (
            <span className={shell.recordLine}>
              Otro partido de su lista: <FixedText text="Pendiente de revisar" />
            </span>
          )}
        </>
      )}
    </li>
  );
}

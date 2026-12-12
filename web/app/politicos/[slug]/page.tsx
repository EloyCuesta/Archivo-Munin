import { SubjectPolicies } from "@/app/temas/policies";
import { Suspense } from "react";
import { VotingList } from "@/app/votaciones/voting-list";
import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { NameOrigin, Origin, Period } from "@/app/_components/source";
import { MembershipName, StatementItem, StatementList } from "@/app/_components/statement";
import shell from "@/app/_components/public-page.module.css";
import { getPerson, type PublicMembership, type PublicPosition } from "@/lib/people";

// La ficha completa es estática: la primera visita a un slug espera a que se genere,
// en lugar de enviar antes una estructura vacía. Así un slug que no existe devuelve un
// 404 de verdad también la primera vez (web/AGENTS.md). Obliga a que todo lo que lee la
// página esté en caché («use cache» con una vida de al menos cinco minutos).
export const ensureStatic = "navigation";
// Por lo mismo, navegar a una ficha espera a tenerla entera en lugar de mostrar antes un
// esqueleto: se declara para que Next.js no lo señale como navegación lenta.
export const instant = false;

// generateStaticParams debe dar al menos un valor. Este nunca es un slug válido (lleva
// guiones bajos): la compilación no llama a la API y lo trata como «no encontrado».
// Las fichas reales se generan en su primera visita y se guardan para las siguientes.
const BUILD_PLACEHOLDER = "__compilacion__";

export function generateStaticParams() {
  return [{ slug: BUILD_PLACEHOLDER }];
}

function loadPerson(slug: string) {
  return slug === BUILD_PLACEHOLDER ? Promise.resolve(null) : getPerson(slug);
}

export async function generateMetadata({ params }: PageProps<"/politicos/[slug]">): Promise<Metadata> {
  const person = await loadPerson((await params).slug);
  if (!person) {
    notFound();
  }
  return { title: `${person.fullName} · Archivo Munin` };
}

export default async function PersonPage({ params }: PageProps<"/politicos/[slug]">) {
  const person = await loadPerson((await params).slug);
  if (!person) {
    notFound();
  }

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <h1>{person.fullName}</h1>
        <p className={`${shell.lead} ${shell.small}`}>
          <NameOrigin label="Fuente del nombre" source={person.source} reference={person.reference} />
        </p>
        {person.isDemo && (
          <p className={shell.notice} role="note">
            Ficha de demostración: la persona y todos sus datos (cargos, grupos, partidos, citas y fuentes) son ficticios.
          </p>
        )}
      </header>

      <section aria-labelledby="cargos">
        <h2 id="cargos">Cargos</h2>
        {person.positions.length === 0 ? (
          <p className={shell.empty}>Aún no hay cargos documentados de esta persona.</p>
        ) : (
          <ul className={shell.records}>
            {person.positions.map((position, index) => (
              <PositionItem key={index} position={position} />
            ))}
          </ul>
        )}
      </section>

      <section aria-labelledby="grupos-y-partidos">
        <h2 id="grupos-y-partidos">Grupos y partidos</h2>
        <p className={shell.sectionIntro}>
          Los grupos parlamentarios y los partidos que constan en la fuente oficial de su cargo, con su periodo.
        </p>
        {person.memberships.length === 0 ? (
          <p className={shell.empty}>Aún no hay grupos ni partidos documentados de esta persona.</p>
        ) : (
          <ul className={shell.records}>
            {person.memberships.map((membership, index) => (
              <MembershipItem key={index} membership={membership} />
            ))}
          </ul>
        )}
      </section>

      <section aria-labelledby="votos">
        <h2 id="votos">Votaciones del Congreso</h2>
        <Suspense fallback={<p>Consultando actas…</p>}><VotingList person={person.slug} /></Suspense>
      </section>

      <section aria-labelledby="declaraciones">
        <h2 id="declaraciones">Declaraciones</h2>
        {person.statements.length === 0 ? (
          <p className={shell.empty}>Aún no hay declaraciones publicadas de esta persona.</p>
        ) : (
          <StatementList>
            {person.statements.map((statement) => (
              <StatementItem key={statement.id} statement={statement} />
            ))}
          </StatementList>
        )}
      </section>
      <section aria-labelledby="temas">
        <h2 id="temas">Posiciones por tema</h2>
        <Suspense fallback={<p>Consultando evidencias…</p>}>
          <SubjectPolicies slug={person.slug} party={false} />
        </Suspense>
      </section>
    </main>
  );
}

/** Un cargo: qué, dónde, cuándo y de qué fuente sale. */
function PositionItem({ position }: { position: PublicPosition }) {
  return (
    <li>
      <span className={shell.recordTitle}>{position.title}</span>
      <span className={shell.recordLine}>
        {position.institution} · {position.legislature}
      </span>
      <span className={shell.recordLine}>
        <Period startsOn={position.startsOn} endsOn={position.endsOn} />
      </span>
      <div className={shell.small}>
        <Origin source={position.source} reference={position.reference} />
      </div>
    </li>
  );
}

/** Una pertenencia a un grupo o a un partido, con su periodo y su fuente. */
function MembershipItem({ membership }: { membership: PublicMembership }) {
  return (
    <li>
      <span className={shell.recordTitle}>
        <MembershipName membership={membership} />
      </span>
      <span className={shell.recordLine}>
        {membership.kind === "group"
          ? `Grupo parlamentario · ${membership.parliamentaryGroup.institution} · ${membership.parliamentaryGroup.legislature}`
          : "Partido"}
      </span>
      <span className={shell.recordLine}>
        <Period startsOn={membership.startsOn} endsOn={membership.endsOn} />
      </span>
      <div className={shell.small}>
        <Origin source={membership.source} reference={membership.reference} />
      </div>
    </li>
  );
}

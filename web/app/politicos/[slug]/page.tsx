import { SubjectPolicies } from "@/app/temas/policies";
import { Suspense } from "react";
import { VotingList } from "@/app/votaciones/voting-list";
import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { NameOrigin, Origin, Period } from "@/app/_components/source";
import { RectifyLink } from "@/app/_components/rectify-link";
import { MembershipName, StatementItem, StatementList } from "@/app/_components/statement";
import shell from "@/app/_components/public-page.module.css";
import Link from "next/link";
import { ConceptItem, NatureGlossary } from "@/app/_components/economic-concept";
import groups from "@/app/_components/economic-concept.module.css";
import { listPersonAmounts, type PublicEconomicConcept } from "@/lib/economic-concepts";
import { getPerson, type PublicMembership, type PublicPosition } from "@/lib/people";
import { AssetDeclarationItem } from "@/app/_components/asset-declaration";
import { listPersonAssetDeclarations } from "@/lib/asset-declarations";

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

/** Lo declarado y lo pagado, agrupado por el cargo al que se refiere, en el orden que da la API. */
function byPosition(amounts: PublicEconomicConcept[]): [string, PublicEconomicConcept[]][] {
  const positions = new Map<string, PublicEconomicConcept[]>();
  for (const amount of amounts) {
    const key = amount.position
      ? `${amount.position.title} · ${amount.institution.name} · ${amount.position.legislature}`
      : amount.institution.name;
    positions.set(key, [...(positions.get(key) ?? []), amount]);
  }
  return [...positions];
}

/** Las instituciones de sus cargos, sin repetir, para enlazar a sus baremos. */
function institutionsOf(positions: PublicPosition[]): { slug: string; name: string }[] {
  const seen = new Map<string, string>();
  for (const position of positions) {
    seen.set(position.institutionSlug, position.institution);
  }
  return [...seen].map(([slug, name]) => ({ slug, name }));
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
  const [amounts, assetDeclarations] = await Promise.all([
    listPersonAmounts(person.slug),
    listPersonAssetDeclarations(person.slug),
  ]);
  const institutions = institutionsOf(person.positions);

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <h1>{person.fullName}</h1>
        <p className={`${shell.lead} ${shell.small}`}>
          <NameOrigin label="Fuente del nombre" source={person.source} reference={person.reference} />
        </p>
        <RectifyLink kind="person" refValue={person.slug} about={`de la ficha de ${person.fullName}`} />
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

      <section aria-labelledby="retribuciones">
        <h2 id="retribuciones">Retribuciones y pagos</h2>
        <NatureGlossary natures={["scale", "declared", "paid"]} />
        <p className={shell.sectionIntro}>
          Las cifras que declara esta persona y los pagos documentados, por el cargo al que se refieren, cada uno con su
          periodo y su fuente. No se suman ni se convierten en totales.
        </p>
        {amounts.length === 0 ? (
          <p className={shell.empty}>Aún no hay cifras declaradas ni pagos documentados publicados de esta persona.</p>
        ) : (
          byPosition(amounts).map(([position, items]) => (
            <div key={position} className={groups.group}>
              <h3>{position}</h3>
              <ul className={shell.records}>
                {items.map((amount) => (
                  <ConceptItem key={amount.id} concept={amount} />
                ))}
              </ul>
            </div>
          ))
        )}
        {institutions.length > 0 && (
          <p>
            Lo que corresponde a cada cargo según la norma (los baremos) está en la ficha de la institución:{" "}
            {institutions.map((institution, index) => (
              <span key={institution.slug}>
                {index > 0 && ", "}
                <Link href={`/instituciones/${institution.slug}/retribuciones`}>
                  retribuciones según la norma en {institution.name}
                </Link>
              </span>
            ))}
            .
          </p>
        )}
      </section>

      <section aria-labelledby="bienes">
        <h2 id="bienes">Bienes declarados</h2>
        <p className={shell.sectionIntro}>
          Las declaraciones de bienes que presenta esta persona ante su institución, de la más reciente a la más
          antigua. De cada documento se recogen solo las líneas que figuran en él, en su orden, con el alcance y la
          cifra que declara: no se suman ni se estima con ellas un patrimonio. Lo que el documento no dice figura
          como «Sin dato publicado», y no se recogen ingresos, direcciones, matrículas ni entidades. Un documento
          puede remitir a una declaración anterior: abre la fuente para leerlo entero.
        </p>
        {assetDeclarations.length === 0 ? (
          <p className={shell.empty}>Aún no hay declaraciones de bienes publicadas de esta persona.</p>
        ) : (
          assetDeclarations.map((declaration) => (
            <AssetDeclarationItem key={declaration.id} declaration={declaration} />
          ))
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

import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { formatDate } from "@/lib/format";
import { getPerson, type PublicAffiliation, type PublicSource, type PublicStatement } from "@/lib/people";
import styles from "./person.module.css";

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

/** Uno de los textos fijos de docs/fuentes-y-evidencias.md para lo que falta, con su estilo discreto. */
function FixedText({ text }: { text: "Sin dato publicado" | "Pendiente de revisar" }) {
  return <span className={styles.missing}>{text}</span>;
}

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
    <main className={styles.page}>
      <header className={styles.header}>
        <h1>{person.fullName}</h1>
        {person.isDemo && (
          <p className={styles.notice} role="note">
            Ficha de demostración: la persona y todos sus datos (citas, grupos, partidos y fuentes) son ficticios.
          </p>
        )}
      </header>

      <section aria-labelledby="declaraciones">
        <h2 id="declaraciones">Declaraciones</h2>
        {person.statements.length === 0 ? (
          <p className={styles.empty}>Aún no hay declaraciones publicadas de esta persona.</p>
        ) : (
          <ol className={styles.statements}>
            {person.statements.map((statement) => (
              <StatementItem key={statement.id} statement={statement} />
            ))}
          </ol>
        )}
      </section>
    </main>
  );
}

function StatementItem({ statement }: { statement: PublicStatement }) {
  const { source } = statement;

  return (
    <li className={styles.statement}>
      <blockquote className={styles.quote} cite={source.url}>
        <p>{statement.text}</p>
      </blockquote>
      <dl className={styles.meta}>
        <div>
          <dt>Fecha</dt>
          <dd>
            <time dateTime={statement.statedOn}>{formatDate(statement.statedOn)}</time>
          </dd>
        </div>
        <div>
          <dt>Fuente</dt>
          <dd>
            <SourceLink source={source} />
            {source.publisher && <span className={styles.publisher}> · {source.publisher}</span>}
          </dd>
        </div>
        {statement.reference && (
          <div>
            <dt>Referencia</dt>
            <dd>{statement.reference}</dd>
          </div>
        )}
        <div>
          <dt>Consultada</dt>
          <dd>
            <time dateTime={source.accessedOn}>{formatDate(source.accessedOn)}</time>
          </dd>
        </div>
        {/* El grupo y el partido de ese día, no los actuales, cada uno con su propia fuente
            (docs/fuentes-y-evidencias.md): no salen de la fuente de la cita. */}
        <div>
          <dt>Grupo parlamentario</dt>
          <dd>
            <AffiliationValue affiliation={statement.parliamentaryGroup} />
          </dd>
        </div>
        <div>
          <dt>Partido</dt>
          <dd>
            <AffiliationValue affiliation={statement.party} />
          </dd>
        </div>
      </dl>
    </li>
  );
}

/**
 * El grupo o el partido de la fecha de una cita, con el periodo y la fuente de la pertenencia
 * que lo acredita. Si no consta, o constan varias a la vez, el texto fijo que corresponde.
 */
function AffiliationValue({ affiliation }: { affiliation: PublicAffiliation }) {
  if (affiliation.status === "missing") {
    return <FixedText text="Sin dato publicado" />;
  }
  if (affiliation.status === "conflict") {
    return <FixedText text="Pendiente de revisar" />;
  }

  const { membership } = affiliation;
  const name = membership.kind === "group" ? membership.parliamentaryGroup.name : membership.party.name;
  return (
    <>
      {name}
      <span className={styles.detail}>
        <Period startsOn={membership.startsOn} endsOn={membership.endsOn} /> · <SourceLink source={membership.source} />
        {membership.reference && <> · {membership.reference}</>} · consultada el <DateText date={membership.source.accessedOn} />
      </span>
    </>
  );
}

/**
 * Un periodo cuyas fechas pueden faltar. Dice siempre cuál falta, para que un fin que no
 * consta no se lea como «sigue»: «Del 10 ene 2026 al 28 feb 2026», «Desde el 1 mar 2026, sin
 * fecha de fin publicada» o «Hasta el 9 ene 2026, sin fecha de inicio publicada».
 */
function Period({ startsOn, endsOn }: { startsOn: string | null; endsOn: string | null }) {
  if (startsOn && endsOn) {
    return (
      <>
        Del <DateText date={startsOn} /> al <DateText date={endsOn} />
      </>
    );
  }
  if (startsOn) {
    return (
      <>
        Desde el <DateText date={startsOn} />, sin fecha de fin publicada
      </>
    );
  }
  if (endsOn) {
    return (
      <>
        Hasta el <DateText date={endsOn} />, sin fecha de inicio publicada
      </>
    );
  }
  return <FixedText text="Sin dato publicado" />;
}

/** Una fecha de calendario de la API, legible y sin partirse entre dos líneas. */
function DateText({ date }: { date: string }) {
  return (
    <time className={styles.date} dateTime={date}>
      {formatDate(date)}
    </time>
  );
}

/** El enlace a una fuente externa, avisando a los lectores de pantalla de que sale de la web. */
function SourceLink({ source }: { source: PublicSource }) {
  return (
    <a href={source.url}>
      {source.title}
      <span aria-hidden="true"> ↗</span>
      <span className="visually-hidden"> (web externa)</span>
    </a>
  );
}

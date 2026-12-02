import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { formatDate } from "@/lib/format";
import { getPerson, type PublicStatement } from "@/lib/people";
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
            Ficha de demostración: la persona, sus citas y sus fuentes son ficticias.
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
            <a href={source.url}>
              {source.title}
              <span aria-hidden="true"> ↗</span>
              <span className="visually-hidden"> (web externa)</span>
            </a>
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
      </dl>
    </li>
  );
}

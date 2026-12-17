import Link from "next/link";
import type { ReactNode } from "react";
import { RectifyLink } from "@/app/_components/rectify-link";
import { DateText, FixedText, Origin, Period, SourceLink } from "@/app/_components/source";
import { formatDate } from "@/lib/format";
import type { PublicAffiliation, PublicMembership, PublicPersonSummary, PublicStatement } from "@/lib/people";
import type { PublicTopic } from "@/lib/topics";
import styles from "./statement.module.css";

// La tarjeta de una cita publicada, la misma en la ficha de persona y en la búsqueda
// (docs/diseno.md): el texto, su fecha, su fuente, si se ha corregido, el grupo y el partido de
// ese día y sus temas.

/** Una lista de citas, cada una en su tarjeta. */
export function StatementList({ children }: { children: ReactNode }) {
  return <ol className={styles.statements}>{children}</ol>;
}

/** La tarjeta de una cita. Con `person`, muestra antes quién la dijo, enlazado a su ficha. */
export function StatementItem({ statement, person }: { statement: PublicStatement; person?: PublicPersonSummary }) {
  const { source } = statement;

  return (
    <li className={styles.statement}>
      {person && (
        <p className={styles.author}>
          <Link href={`/politicos/${person.slug}`}>{person.fullName}</Link>
        </p>
      )}
      <blockquote className={styles.quote} cite={source.url}>
        <p>{statement.text}</p>
      </blockquote>
      <dl className={styles.meta}>
        <div>
          <dt>Fecha</dt>
          <dd>
            <DateText date={statement.statedOn} />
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
            <DateText date={source.accessedOn} />
          </dd>
        </div>
        {/* La última actualización de los datos que da la institución, si la da (D-28). «Datos
            actualizados», para que no se lea como un cambio de la cita o del archivo. */}
        {source.lastUpdatedOn && (
          <div>
            <dt>Datos actualizados</dt>
            <dd>
              <DateText date={source.lastUpdatedOn} />
            </dd>
          </div>
        )}
        {/* Una corrección del archivo después de publicarla (D-25): la fecha, no lo que cambió.
            «En el archivo», para que no se lea como una rectificación de quien la dijo. */}
        {statement.correctedOn && (
          <div>
            <dt>Corregida en el archivo</dt>
            <dd>
              <DateText date={statement.correctedOn} />
            </dd>
          </div>
        )}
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
        {/* Los temas son una clasificación del archivo, no un dato de la fuente ni una
            posición (D-20): la etiqueta lo dice. Si no tiene ninguno, la fila no sale. */}
        {statement.topics.length > 0 && (
          <div>
            <dt>{statement.topics.length === 1 ? "Tema del archivo" : "Temas del archivo"}</dt>
            <dd>
              <TopicLinks topics={statement.topics} />
            </dd>
          </div>
        )}
      </dl>
      <RectifyLink kind="statement" refValue={statement.id} about={`de la cita del ${formatDate(statement.statedOn)}`} />
    </li>
  );
}

/** Cada tema enlaza a la búsqueda de las citas con ese tema. */
function TopicLinks({ topics }: { topics: PublicTopic[] }) {
  return topics.map((topic, index) => (
    <span key={topic.slug}>
      {index > 0 && ", "}
      <Link href={`/buscar?tema=${encodeURIComponent(topic.slug)}`}>{topic.name}</Link>
    </span>
  ));
}

/** El nombre del grupo, o el del partido enlazado a su ficha. */
export function MembershipName({ membership }: { membership: PublicMembership }) {
  if (membership.kind === "group") {
    return membership.parliamentaryGroup.name;
  }
  return <Link href={`/partidos/${membership.party.slug}`}>{membership.party.name}</Link>;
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
  return (
    <>
      <MembershipName membership={membership} />
      <Origin source={membership.source} reference={membership.reference}>
        <Period startsOn={membership.startsOn} endsOn={membership.endsOn} />
      </Origin>
    </>
  );
}

import type { ReactNode } from "react";
import { formatDate } from "@/lib/format";
import type { PublicSource } from "@/lib/people";
import styles from "./source.module.css";

type OriginSource = Pick<PublicSource, "title" | "url" | "accessedOn"> & Partial<Pick<PublicSource, "lastUpdatedOn">>;

// Las piezas con las que se muestra el origen de un dato publicado (docs/diseno.md):
// su fuente enlazada, su periodo, sus fechas y los textos fijos de lo que falta.

/**
 * Espacio que no se parte: «consultada el 3 dic 2026» o «Desde el 1 mar 2026» no se separan de su
 * fecha, la flecha de un enlace no empieza una línea y el «·» que separa las piezas de un origen
 * cierra la línea en lugar de abrir la siguiente.
 */
const NBSP = "\u00a0";

/** Uno de los textos fijos de docs/fuentes-y-evidencias.md para lo que falta, con su estilo discreto. */
export function FixedText({ text }: { text: "Sin dato publicado" | "Pendiente de revisar" }) {
  return <span className={styles.missing}>{text}</span>;
}

/** Una fecha de calendario de la API, legible y sin partirse entre dos líneas. */
export function DateText({ date }: { date: string }) {
  return (
    <time className={styles.date} dateTime={date}>
      {formatDate(date)}
    </time>
  );
}

/**
 * Un periodo cuyas fechas pueden faltar. Dice siempre cuál falta, para que un fin que no
 * consta no se lea como «sigue»: «Del 10 ene 2026 al 28 feb 2026», «Desde el 1 mar 2026, sin
 * fecha de fin publicada» o «Hasta el 9 ene 2026, sin fecha de inicio publicada».
 */
export function Period({ startsOn, endsOn }: { startsOn: string | null; endsOn: string | null }) {
  if (startsOn && endsOn) {
    return (
      <>
        Del{NBSP}<DateText date={startsOn} /> al{NBSP}<DateText date={endsOn} />
      </>
    );
  }
  if (startsOn) {
    return (
      <>
        Desde{NBSP}el{NBSP}<DateText date={startsOn} />, sin fecha de fin publicada
      </>
    );
  }
  if (endsOn) {
    return (
      <>
        Hasta{NBSP}el{NBSP}<DateText date={endsOn} />, sin fecha de inicio publicada
      </>
    );
  }
  return <FixedText text="Sin dato publicado" />;
}

/** El enlace a una fuente externa, avisando a los lectores de pantalla de que sale de la web. */
export function SourceLink({ source }: { source: Pick<PublicSource, "url" | "title"> }) {
  return (
    <a href={source.url}>
      {source.title}
      <span aria-hidden="true">{NBSP}↗</span>
      <span className="visually-hidden"> (web externa)</span>
    </a>
  );
}

/**
 * Las fechas que siguen al enlace de una fuente: la de consulta y, si la institución la da, la de
 * la última actualización de sus datos, que pide citar el aviso legal del Congreso (D-28). Dice
 * «datos actualizados» y no «actualizada»: la fecha es la de los datos que publica la institución
 * (en el Congreso, sus ficheros abiertos), no la de la página enlazada.
 */
function SourceDates({ source }: { source: OriginSource }) {
  return (
    <>
      {NBSP}· consultada{NBSP}el{NBSP}<DateText date={source.accessedOn} />
      {source.lastUpdatedOn && (
        <>
          {NBSP}· datos{NBSP}actualizados{NBSP}el{NBSP}<DateText date={source.lastUpdatedOn} />
        </>
      )}
    </>
  );
}

/**
 * La línea discreta bajo un dato con su origen: lo que se pase delante (un periodo, por
 * ejemplo), la fuente enlazada, la referencia si existe y sus fechas.
 */
export function Origin({
  source,
  reference,
  children,
}: {
  source: OriginSource;
  reference: string | null;
  children?: ReactNode;
}) {
  return (
    <span className={styles.detail}>
      {children && <>{children}{NBSP}· </>}
      <SourceLink source={source} />
      {reference && <>{NBSP}· {reference}</>}
      <SourceDates source={source} />
    </span>
  );
}

/**
 * Bajo el título de una ficha, de dónde salen el nombre (y las siglas) de la persona o el
 * partido (D-24): la fuente enlazada, la referencia y sus fechas. Algo publicado siempre tiene
 * esta fuente (lo garantiza la base); si no llegara, el nombre que se ve está sin contrastar, y
 * se dice con el texto fijo.
 */
export function NameOrigin({
  label,
  source,
  reference,
}: {
  /** «Fuente del nombre» o «Fuente del nombre y las siglas». */
  label: string;
  source: PublicSource | null;
  reference: string | null;
}) {
  if (!source) {
    return (
      <span className={styles.detail}>
        {label}: <FixedText text="Pendiente de revisar" />
      </span>
    );
  }
  return (
    <span className={styles.detail}>
      {label}: <SourceLink source={source} />
      {reference && <>{NBSP}· {reference}</>}
      <SourceDates source={source} />
    </span>
  );
}

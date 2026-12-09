import type { Metadata } from "next";
import Form from "next/form";
import Link from "next/link";
import { connection } from "next/server";
import { ApiUnavailable } from "@/app/_components/api-unavailable";
import shell from "@/app/_components/public-page.module.css";
import { ResultsHeading } from "@/app/_components/results-heading";
import { DateText } from "@/app/_components/source";
import { listInstitutions, type PublicInstitutionSummary } from "@/lib/institutions";
import { filterPeople, listPeople, type PeopleFilters, type PublicPersonSummary } from "@/lib/people";
import styles from "./people.module.css";

export const metadata: Metadata = {
  title: "Políticos · Archivo Munin",
};

// El listado se pide en cada visita, nunca al compilar (la compilación no tiene API), y la
// página espera a tenerlo en lugar de mostrar antes un texto de espera: así llega entero en
// el HTML, también a quien navega sin JavaScript (D-19). Con filtros, sin caché: dependen de
// la URL (CAN03).
export const instant = false;

type Params = Record<string, string | string[] | undefined>;

/** El identificador del aviso del listado, al que remite un campo con un valor no válido. */
const statusId = "politicos-estado";

/** Los filtros de la URL («camara» y «fecha»). Si uno llega repetido, cuenta el primero. */
function readFilters(params: Params): PeopleFilters {
  const first = (value: string | string[] | undefined) => (Array.isArray(value) ? value[0] : value)?.trim() ?? "";
  return { institution: first(params.camara), on: first(params.fecha) };
}

export default async function PeoplePage({ searchParams }: PageProps<"/politicos">) {
  await connection();
  const filters = readFilters(await searchParams);

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <h1>Políticos</h1>
        <p className={shell.lead}>
          Las personas con ficha en Archivo Munin, por orden alfabético del nombre. No es una lista completa: la web cubre una
          muestra de perfiles revisados. Cada ficha muestra sus cargos, sus grupos y partidos y sus declaraciones, con
          la fuente de cada dato.
        </p>
      </header>
      <PeopleList filters={filters} />
    </main>
  );
}

type Outcome =
  | { kind: "list"; people: PublicPersonSummary[] }
  | { kind: "invalid-date" }
  | { kind: "unknown-institution" };

/** El formulario y el listado, o un aviso en su lugar si la API no responde. */
async function PeopleList({ filters }: { filters: PeopleFilters }) {
  const hasFilters = Boolean(filters.institution || filters.on);
  let institutions: PublicInstitutionSummary[];
  let outcome: Outcome;
  try {
    institutions = await listInstitutions();
    const known = !filters.institution || institutions.some((i) => i.slug === filters.institution);
    if (!known) {
      outcome = { kind: "unknown-institution" };
    } else if (!hasFilters) {
      outcome = { kind: "list", people: await listPeople() };
    } else {
      const people = await filterPeople(filters);
      outcome = people === "invalid" ? { kind: "invalid-date" } : { kind: "list", people };
    }
  } catch (error) {
    console.error("No se ha podido cargar el listado de personas:", error);
    return <ApiUnavailable />;
  }

  const institution = institutions.find((i) => i.slug === filters.institution);
  const people = outcome.kind === "list" ? outcome.people : [];

  return (
    <>
      {/* La clave vuelve a crear el formulario al cambiar la URL: los campos muestran sus filtros. */}
      <Form
        key={`${filters.institution}|${filters.on}`}
        action="/politicos"
        scroll={false}
        className={styles.form}
        aria-label="Filtrar el listado"
      >
        <div className={styles.field}>
          <label htmlFor="camara">Cámara</label>
          <select
            id="camara"
            name="camara"
            defaultValue={filters.institution}
            aria-describedby={outcome.kind === "unknown-institution" ? `camara-ayuda ${statusId}` : "camara-ayuda"}
            aria-invalid={outcome.kind === "unknown-institution" || undefined}
          >
            <option value="">Todas</option>
            {institutions.map((option) => (
              <option key={option.slug} value={option.slug}>
                {option.name}
              </option>
            ))}
            {outcome.kind === "unknown-institution" && <option value={filters.institution}>Valor no reconocido</option>}
          </select>
          <p id="camara-ayuda" className={styles.hint}>
            Quien tiene o tuvo un cargo en ella.
          </p>
        </div>
        <div className={styles.field}>
          <label htmlFor="fecha">En una fecha</label>
          <input
            id="fecha"
            name="fecha"
            type="date"
            defaultValue={outcome.kind === "invalid-date" ? "" : filters.on}
            aria-describedby={outcome.kind === "invalid-date" ? `fecha-ayuda ${statusId}` : "fecha-ayuda"}
            aria-invalid={outcome.kind === "invalid-date" || undefined}
          />
          <p id="fecha-ayuda" className={styles.hint}>
            Quien tenía un cargo ese día, según su fuente.
          </p>
        </div>
        <div className={`${styles.actions} ${styles.wide}`}>
          <button type="submit" className={shell.button}>
            Filtrar
          </button>
          {hasFilters && <Link href="/politicos">Quitar filtros</Link>}
        </div>
      </Form>

      {/* Al filtrar sin recargar, la vista y el foco van al título: el formulario se vuelve a crear. */}
      <ResultsHeading id="personas" filters={`${filters.institution}|${filters.on}`}>
        Personas
      </ResultsHeading>
      {/* El aviso es siempre el mismo párrafo con role="status": así se anuncia cada cambio. */}
      <p
        id={statusId}
        role="status"
        className={`${styles.status} ${outcome.kind === "list" ? shell.muted : shell.error}`}
      >
        <Status outcome={outcome} filters={filters} institutionName={institution?.name} />
      </p>

      {people.some((person) => person.isDemo) && (
        <p className={shell.notice} role="note">
          El listado incluye fichas de demostración, con datos ficticios.
        </p>
      )}
      {people.length > 0 && (
        <ul className={shell.records}>
          {people.map((person) => (
            <li key={person.slug}>
              <Link href={`/politicos/${person.slug}`}>{person.fullName}</Link>
            </li>
          ))}
        </ul>
      )}
    </>
  );
}

const count = new Intl.NumberFormat("es-ES");

/** El texto del aviso: el recuento con los filtros, que no hay nadie o qué filtro no vale. */
function Status({
  outcome,
  filters,
  institutionName,
}: {
  outcome: Outcome;
  filters: PeopleFilters;
  institutionName: string | undefined;
}) {
  if (outcome.kind === "unknown-institution") {
    return <>Esa cámara no está en el archivo: elige una de la lista.</>;
  }
  if (outcome.kind === "invalid-date") {
    return <>La fecha no es válida: escríbela como día, mes y año.</>;
  }
  const total = outcome.people.length;
  if (!filters.institution && !filters.on) {
    return total === 0 ? <>Aún no hay personas publicadas.</> : <>{count.format(total)} {total === 1 ? "persona" : "personas"}.</>;
  }
  const where = institutionName ? <> en la cámara «{institutionName}»</> : null;
  // Sin fecha, el filtro incluye los cargos ya terminados.
  const verb = filters.on ? "tenía" : "tiene o tuvo";
  const when = filters.on ? (
    <>
      {" "}el <DateText date={filters.on} />
    </>
  ) : null;
  if (total === 0) {
    return (
      <>
        Nadie con ficha {verb} un cargo{where}
        {when}.
      </>
    );
  }
  return (
    <>
      {count.format(total)} {total === 1 ? "persona" : "personas"}{" "}
      {filters.on ? "con un cargo" : total === 1 ? "que tiene o tuvo un cargo" : "que tienen o tuvieron un cargo"}
      {where}
      {when}.
    </>
  );
}

import type { Metadata } from "next";
import Form from "next/form";
import Link from "next/link";
import { connection } from "next/server";
import { ApiUnavailable } from "@/app/_components/api-unavailable";
import { ResultsHeading } from "@/app/_components/results-heading";
import shell from "@/app/_components/public-page.module.css";
import { StatementItem, StatementList } from "@/app/_components/statement";
import { listParties } from "@/lib/parties";
import { listPeople } from "@/lib/people";
import { searchStatements, type SearchOutcome, type StatementFilters } from "@/lib/statements";
import { listTopics } from "@/lib/topics";
import styles from "./search.module.css";

export const metadata: Metadata = {
  title: "Buscar declaraciones · Archivo Munin",
};

// Los resultados dependen de la URL y se piden en cada visita, sin caché. La página espera a
// tenerlos en lugar de mostrar antes un texto de espera: así llegan enteros en el HTML, también
// a quien navega sin JavaScript (D-19 y D-20).
export const instant = false;

type Filter = keyof StatementFilters;
type Params = Record<string, string | string[] | undefined>;

const filterNames = ["q", "persona", "partido", "tema", "desde", "hasta"] as const satisfies Filter[];

/** El identificador del aviso de los resultados, al que remite un campo con un valor no válido. */
const statusId = "busqueda-estado";

/** Los filtros de la URL. Si uno llega repetido, cuenta el primero. */
function readFilters(params: Params): StatementFilters {
  const filters = {} as StatementFilters;
  for (const name of filterNames) {
    const value = params[name];
    filters[name] = (Array.isArray(value) ? value[0] : value)?.trim() ?? "";
  }
  return filters;
}

/** La dirección de una búsqueda, solo con los filtros que tienen valor. Identifica la búsqueda. */
function searchHref(filters: StatementFilters): string {
  const query = new URLSearchParams();
  for (const name of filterNames) {
    if (filters[name]) {
      query.set(name, filters[name]);
    }
  }
  const text = query.toString();
  return text ? `/buscar?${text}` : "/buscar";
}

export default async function SearchPage({ searchParams }: PageProps<"/buscar">) {
  // Antes que nada: en producción, Next.js prerenderiza la página con la URL ya conocida, y ahí
  // la búsqueda (que no tiene caché) nunca termina y se daría por fallida. connection() hace
  // que esa pasada se detenga aquí y que todo se pida en la visita.
  await connection();
  const filters = readFilters(await searchParams);

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <h1>Buscar declaraciones</h1>
        <p className={shell.lead}>
          Las declaraciones publicadas en Archivo Munin, cada una con su fuente. No es una recopilación completa: la web
          cubre una muestra de perfiles y de intervenciones revisadas. Los filtros se pueden combinar, y la dirección de la
          página guarda la búsqueda: se puede compartir.
        </p>
      </header>
      <Search filters={filters} />
    </main>
  );
}

/** El formulario y sus resultados, o un aviso en su lugar si la API no responde. */
async function Search({ filters }: { filters: StatementFilters }) {
  let catalogues;
  let outcome;
  try {
    [catalogues, outcome] = await Promise.all([
      Promise.all([listPeople(), listParties(), listTopics()]),
      searchStatements(filters),
    ]);
  } catch (error) {
    console.error("No se ha podido hacer la búsqueda:", error);
    return <ApiUnavailable what="la búsqueda" />;
  }
  const [people, parties, topics] = catalogues;
  const key = searchHref(filters);
  const hasFilters = key !== "/buscar";
  const invalid = outcome.kind === "invalid" ? outcome.fields : [];
  const status = describe(outcome, hasFilters);

  /** Los atributos de un campo: su ayuda y, si su valor no vale, el aviso que lo explica. */
  const described = (name: Filter, hintId: string) => ({
    "aria-invalid": invalid.includes(name) || undefined,
    "aria-describedby": invalid.includes(name) ? `${hintId} ${statusId}` : hintId,
  });

  return (
    <>
      {/* La clave hace que el formulario se vuelva a crear al cambiar la URL: al quitar los
          filtros o volver «Atrás», los campos muestran la búsqueda de la URL. Sin desplazar la
          página: ResultsHeading lleva la vista y el foco a los resultados. */}
      <Form
        key={key}
        action="/buscar"
        scroll={false}
        className={styles.form}
        role="search"
        aria-label="Declaraciones"
      >
        <div className={`${styles.field} ${styles.wide}`}>
          <label htmlFor="q">Texto</label>
          <input id="q" name="q" type="search" defaultValue={filters.q} maxLength={200} {...described("q", "q-ayuda")} />
          <p id="q-ayuda" className={styles.hint}>
            Encuentra las citas con todas las palabras, o con palabras que empiezan por ellas («vivienda» encuentra
            «viviendas», pero no al revés), sin distinguir tildes ni mayúsculas. No se buscan las palabras de menos de tres
            letras, tampoco las siglas de dos, y las muy comunes, como «los» o «para», solo cuando no hay otras.
          </p>
        </div>
        <Select
          name="persona"
          label="Persona"
          all="Todas"
          value={filters.persona}
          options={people.map((person) => ({ value: person.slug, label: person.fullName }))}
        />
        <Select
          name="partido"
          label="Partido"
          all="Todos"
          value={filters.partido}
          options={parties.map((party) => ({ value: party.slug, label: party.name }))}
          hint="El que tenía la persona el día de la cita, no el actual, según la fuente oficial de su cargo. Las citas en las que no consta el partido de ese día no aparecen con este filtro."
        />
        <Select
          name="tema"
          label="Tema"
          all="Todos"
          value={filters.tema}
          options={topics.map((topic) => ({ value: topic.slug, label: topic.name }))}
          hint="Clasificación de Archivo Munin, no de la fuente. Solo encuentra las citas a las que se ha asignado el tema y no indica la posición de nadie."
        />
        <fieldset className={styles.field}>
          <legend>Fecha de la cita</legend>
          <div className={styles.dates}>
            <div className={styles.field}>
              <label htmlFor="desde">Desde</label>
              <input id="desde" name="desde" type="date" defaultValue={filters.desde} {...described("desde", "fechas-ayuda")} />
            </div>
            <div className={styles.field}>
              <label htmlFor="hasta">Hasta</label>
              <input id="hasta" name="hasta" type="date" defaultValue={filters.hasta} {...described("hasta", "fechas-ayuda")} />
            </div>
          </div>
          <p id="fechas-ayuda" className={styles.hint}>
            La fecha en que se dijo la cita. Se incluyen los dos días.
          </p>
        </fieldset>
        <div className={`${styles.actions} ${styles.wide}`}>
          <button type="submit" className={shell.button}>
            Buscar
          </button>
          {hasFilters && <Link href="/buscar">Quitar filtros</Link>}
        </div>
      </Form>

      {/* El aviso es siempre el mismo párrafo con role="status", en el mismo sitio, tras el
          título: así un lector de pantalla anuncia cada cambio de la búsqueda. Lo demás va
          después, fuera del aviso. */}
      <section aria-labelledby="resultados" className={styles.results}>
        <ResultsHeading id="resultados" filters={key} />
        <p id={statusId} role="status" className={`${styles.status} ${status.isError ? shell.error : shell.muted}`}>
          {status.text}
        </p>
        <ResultsBody outcome={outcome} hasFilters={hasFilters} />
      </section>
    </>
  );
}

const count = new Intl.NumberFormat("es-ES");

/** El texto del aviso: el recuento, que no hay coincidencias o qué filtro no vale. */
function describe(outcome: SearchOutcome, hasFilters: boolean): { text: string; isError: boolean } {
  if (outcome.kind === "invalid") {
    return { text: outcome.detail, isError: true };
  }
  const { total, limit } = outcome.search;
  if (total === 0) {
    const text = hasFilters
      ? "No hay declaraciones publicadas que coincidan con la búsqueda. Prueba a quitar algún filtro o a buscar otras palabras."
      : "Aún no hay declaraciones publicadas.";
    return { text, isError: false };
  }
  const found = hasFilters
    ? `${count.format(total)} ${total === 1 ? "declaración coincide" : "declaraciones coinciden"} con la búsqueda.`
    : `${count.format(total)} ${total === 1 ? "declaración publicada" : "declaraciones publicadas"}.`;
  const order =
    total > limit
      ? `Se muestran las ${count.format(limit)} más recientes; para ver otras, acota la búsqueda.`
      : "De la más reciente a la más antigua.";
  return { text: `${found} ${order}`, isError: false };
}

/** Lo que va tras el aviso: el aviso de demo y las citas o, si no hay ninguna, qué hacer. */
function ResultsBody({ outcome, hasFilters }: { outcome: SearchOutcome; hasFilters: boolean }) {
  if (outcome.kind === "invalid") {
    return null;
  }
  const { total, statements } = outcome.search;

  if (total === 0) {
    return (
      hasFilters && (
        <>
          <p className={shell.empty}>
            Que no haya resultados no significa que nadie lo haya dicho: el archivo recoge solo una selección de
            declaraciones.
          </p>
          <p>
            <Link href="/buscar">Quitar filtros</Link>
          </p>
        </>
      )
    );
  }

  // Una cita real podría colgar de una persona o una fuente de demostración: se avisa igual.
  const hasDemo = statements.some(
    ({ person, statement }) => person.isDemo || statement.isDemo || statement.source.isDemo,
  );

  return (
    <>
      {hasDemo && (
        <p className={`${shell.notice} ${styles.resultsNotice}`} role="note">
          El resultado incluye declaraciones de demostración, con datos ficticios.
        </p>
      )}
      <StatementList>
        {statements.map(({ person, statement }) => (
          <StatementItem key={statement.id} statement={statement} person={person} />
        ))}
      </StatementList>
    </>
  );
}

type Option = { value: string; label: string };

/**
 * Un desplegable de filtro con su opción «Todas» o «Todos». Si la URL trae un valor que no
 * está en la lista, se muestra como «Valor no reconocido», sin copiar en la página lo que trae
 * la URL: cualquiera puede escribirla. La lista puede llevar unos minutos de retraso (tiene
 * caché), así que no se afirma que no exista.
 */
function Select({
  name,
  label,
  all,
  value,
  options,
  hint,
}: {
  name: Filter;
  label: string;
  all: "Todas" | "Todos";
  value: string;
  options: Option[];
  hint?: string;
}) {
  const known = value === "" || options.some((option) => option.value === value);
  const hintId = `${name}-ayuda`;
  return (
    <div className={styles.field}>
      <label htmlFor={name}>{label}</label>
      <select id={name} name={name} defaultValue={value} aria-describedby={hint ? hintId : undefined}>
        <option value="">{all}</option>
        {options.map((option) => (
          <option key={option.value} value={option.value}>
            {option.label}
          </option>
        ))}
        {!known && <option value={value}>Valor no reconocido</option>}
      </select>
      {hint && (
        <p id={hintId} className={styles.hint}>
          {hint}
        </p>
      )}
    </div>
  );
}

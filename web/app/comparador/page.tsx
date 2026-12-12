import Link from "next/link";
import { connection } from "next/server";
import { formatDate } from "@/lib/format";
import { listParties } from "@/lib/parties";
import { listTopics } from "@/lib/topics";
import { listPolicies } from "@/lib/policies";
import { periodKey, compareProgrammes } from "@/lib/comparison";
import { ApiUnavailable } from "@/app/_components/api-unavailable";
import shell from "@/app/_components/public-page.module.css";
import styles from "./comparison.module.css";

export const instant = false;
export const metadata = { title: "Comparador de partidos · Archivo Munin" };

export default async function ComparePage({ searchParams }: PageProps<"/comparador">) {
  await connection();
  const [query, catalog, topics, items] = await Promise.all([
    searchParams, listParties().catch(() => null), listTopics().catch(() => null), listPolicies().catch(() => null),
  ]);
  if (!catalog || !topics || !items) {
    return <main className={shell.page}><h1>Comparador de partidos</h1><ApiUnavailable /></main>;
  }
  const parties = catalog.filter((p) => !p.isDemo);
  const programmes = items.filter((p) => p.kind === "programme");
  const periods = new Map(programmes.map((p) => [periodKey(p), p]));
  const value = (key: string) => typeof query[key] === "string" ? query[key] : "";
  const a = value("a");
  const b = value("b");
  const topic = topics.find((t) => t.slug === value("tema"));
  const period = periods.get(value("periodo"));
  const submitted = ["a", "b", "periodo"].some((key) => key in query);
  const sides = topic && period ? compareProgrammes(programmes, parties, a, b, topic.slug, periodKey(period)) : null;
  const ready = parties.length >= 2 && periods.size > 0;
  const uneven = sides && (sides[0].rows.length !== sides[1].rows.length || sides[0].documents !== sides[1].documents);

  return (
    <main className={styles.page}>
      <header className={styles.heading}>
        <p>Archivo Munin · Elecciones generales</p>
        <h1>Comparador de partidos</h1>
        <span>Elige dos partidos para leer sus propuestas sobre el mismo tema y en el mismo periodo.</span>
      </header>
      {!ready ? (
        <p className={shell.notice}>Para comparar hacen falta dos partidos publicados y al menos una propuesta documentada. <Link href="/temas">Consultar temas</Link></p>
      ) : (
        <form className={styles.form} action="/comparador" method="get">
          {["a", "b"].map((key, index) => (
            <label key={key}>{index === 0 ? "Primer partido" : "Segundo partido"}
              <select name={key} required defaultValue={value(key)}>
                <option value="">Elige un partido</option>
                {parties.map((p) => <option key={p.slug} value={p.slug}>{p.name}</option>)}
              </select>
            </label>
          ))}
          <label>Tema
            <select name="tema" required defaultValue={topic?.slug ?? ""}>
              <option value="">Elige un tema</option>
              {topics.map((t) => <option key={t.slug} value={t.slug}>{t.name}</option>)}
            </select>
          </label>
          <label>Periodo y elección
            <select name="periodo" required defaultValue={period ? periodKey(period) : periods.size === 1 ? [...periods.keys()][0] : ""}>
              <option value="">Elige un periodo</option>
              {[...periods].map(([key, p]) => (
                <option key={key} value={key}>{formatDate(p.startsOn)} – {formatDate(p.endsOn)} · {formatDate(p.date)}</option>
              ))}
            </select>
          </label>
          <div className={styles.actions}>
            <button type="submit">Comparar propuestas</button>
            <Link href="/comparador">Limpiar selección</Link>
          </div>
        </form>
      )}
      {ready && submitted && (!sides || !topic || !period) && (
        <p role="alert" className={shell.error}>{a && a === b ? "Elige dos partidos distintos." :
          "Revisa los dos partidos, el tema y el periodo de la comparación."}</p>
      )}
      {sides && topic && period && (
        <section aria-labelledby="resultado">
          <h2 id="resultado">{topic.name} · {formatDate(period.startsOn)} – {formatDate(period.endsOn)}</h2>
          <p>Programas de las elecciones del {formatDate(period.date)}. Las declaraciones y los votos individuales se consultan en <Link href={"/temas/" + topic.slug}>la ficha del tema</Link>.</p>
          {uneven && <p className={styles.warning}><strong>Cobertura desigual.</strong> El archivo reúne distinta cantidad de información sobre cada partido.</p>}
          {sides.some((s) => !s.rows.length) && <p>La falta de evidencia no implica oposición a una propuesta.</p>}
          <div className={styles.columns}>
            {sides.map(({ party, rows, documents }) => (
              <article key={party.slug} className={styles.column}>
                <h3><Link href={"/partidos/" + party.slug}>{party.name}</Link></h3>
                {!rows.length ? <p className={shell.empty}>Sin posición documentada</p> : (
                  <>
                    <p className={styles.count}>{documents} {documents === 1 ? "programa" : "programas"} · {rows.length} {rows.length === 1 ? "síntesis editorial" : "síntesis editoriales"}</p>
                    <ul className={shell.records}>
                      {rows.map((p) => (
                        <li key={p.id}>
                          <p className={styles.summary}>{p.summary}</p>
                          <p className={shell.small}>Programa electoral de {p.author} · {formatDate(p.date)}</p>
                          <a href={p.url}>{p.title}</a>
                          <p className={shell.small}>{p.reference} · Consulta del {formatDate(p.accessedOn)}</p>
                        </li>
                      ))}
                    </ul>
                  </>
                )}
              </article>
            ))}
          </div>
        </section>
      )}
    </main>
  );
}

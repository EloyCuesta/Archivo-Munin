"use client";

import { useEffect, useRef } from "react";
import Link from "next/link";
import { useSearchParams } from "next/navigation";
import { DateText, Origin, SourceLink } from "@/app/_components/source";
import { areas, categories, evidenceYears, filterEntries } from "./model";
import type { Entry, Filters } from "./model";
import { Wheel } from "./wheel";
import { Coverage, Search } from "./filters";
import { Icon } from "./artwork";
import styles from "./circle.module.css";

const pageSize = 6;
const emptyFilters = { q: "", year: "", area: "", category: "" };

function Evidence({ entry }: { entry: Entry }) {
  const { evidence } = entry;
  if (!evidence) return null;
  return (
    <>
      <div className={styles.excerpt}>
        <strong><DateText date={evidence.date} />{entry.area && " · " + areas[entry.area]}</strong>
        <p><Origin source={evidence.source} reference={evidence.reference} /></p>
        {evidence.motionUrl && <SourceLink source={{ url: evidence.motionUrl, title: "Texto de la iniciativa" }} />}
      </div>
      {evidence.limit && <p>{evidence.limit}</p>}
    </>
  );
}

function Introduction() {
  return (
    <>
      <span className={styles.meta}>Cantabria · España</span>
      <h1>Sigue la pista <em>del dinero.</em></h1>
      <p>Elige un símbolo para abrir los documentos o ver qué falta.</p>
      <p className={styles.notice}>Aún sin datos de financiación ni pagos personales. Un vínculo público no acredita un pago.</p>
    </>
  );
}

export function Explorer({ entries, partial }: { entries: Entry[]; partial: boolean }) {
  const params = useSearchParams();
  const filters = {
    q: params.get("nombre") ?? "", year: params.get("anio") ?? "",
    category: params.get("tipo") ?? "", area: params.get("ambito") ?? "",
  };
  const list = params.get("vista") === "lista";
  const path = params.getAll("abrir");
  const current = params.toString();
  const target = useRef<HTMLDivElement>(null);
  const last = useRef(current);
  useEffect(() => {
    if (last.current === current) return;
    last.current = current;
    target.current?.focus({ preventScroll: true });
    window.scrollTo(0, 0);
  }, [current]);

  // La ruta identifica entradas publicadas, nunca índices de una lista reordenable.
  const trail: Entry[] = [];
  let options = filterEntries(entries, filters);
  for (const id of path) {
    const row = options.find((entry) => entry.id === id);
    if (!row) break;
    trail.push(row);
    if (!row.children?.length) break;
    options = row.children;
  }
  const active = trail.at(-1);
  const leaf = active && !active.children?.length ? active : undefined;
  const center = leaf ? trail.at(-2) : active;
  const count = Math.ceil(options.length / pageSize);
  const page = leaf ? Math.floor(options.indexOf(leaf) / pageSize)
    : Math.max(0, Math.min(count - 1, Math.trunc(Number(params.get("pagina"))) || 0));
  const visible = options.slice(page * pageSize, (page + 1) * pageSize);
  const applied = [
    filters.q, new Map(Object.entries(areas)).get(filters.area),
    new Map(Object.entries(categories)).get(filters.category), filters.year,
  ].filter(Boolean);

  function navigate(ids: string[], nextPage = 0, asList = list, next: Filters = filters) {
    const search = new URLSearchParams();
    if (asList) search.set("vista", "lista");
    if (next.q) search.set("nombre", next.q);
    if (next.area) search.set("ambito", next.area);
    if (next.category) search.set("tipo", next.category);
    if (next.year) search.set("anio", next.year);
    ids.forEach((id) => search.append("abrir", id));
    if (nextPage) search.set("pagina", String(nextPage));
    window.history.pushState(null, "", search.size ? "/?" + search : "/");
  }

  function select(entry: Entry) {
    navigate([...path.slice(0, center ? trail.indexOf(center) + 1 : 0), entry.id]);
  }

  function back() {
    const parent = trail.at(-2);
    const siblings = parent?.children ?? filterEntries(entries, filters);
    const index = siblings.findIndex((entry) => entry.id === active?.id);
    navigate(path.slice(0, -1), Math.max(0, Math.floor(index / pageSize)));
  }

  const missing = path.length !== trail.length || !options.length;
  const section = leaf ? "Cobertura del archivo" : "Elige una entrada";
  const clear = () => navigate([], 0, list, emptyFilters);
  return (
    <>
      <div className={styles.controls}>
        <div className={styles.switch} role="group" aria-label="Vista">
          <button aria-pressed={!list} onClick={() => navigate(path, page, false)}><Icon name="circle" /> Círculo</button>
          <button aria-pressed={list} onClick={() => navigate(path, page, true)}><Icon name="lines" /> Lista</button>
        </div>
        <div className={styles.switch}>
          <Search key={current} filters={filters} years={evidenceYears(entries)} onApply={(next) => navigate([], 0, list, next)} />
          <Coverage />
        </div>
      </div>
      {partial && <p className={styles.notice} role="status">No se pudo cargar parte de la API. Puedes consultar los documentos institucionales. <button onClick={() => window.location.reload()}>Reintentar</button></p>}
      {applied.length > 0 && <p className={styles.applied}>{applied.join(" · ")} <button className={styles.reset} onClick={clear}>Quitar filtros</button></p>}
      <div ref={target} role="group" aria-label={missing ? "Entrada no disponible" : active?.title ?? "Índice del archivo"} tabIndex={-1} className={styles.content} onKeyDown={(event) => {
        if (event.key === "Escape" && active) back();
      }}>
        {missing ? (
          <section className={styles.story}>
            <h1 className={styles.sub}>{path.length ? "Entrada no disponible" : "Sin coincidencias"}</h1>
            <p>Esta selección no tiene resultados en el círculo. La cobertura es parcial.</p>
            <button className={styles.back} onClick={clear}>Volver al inicio sin filtros</button>
          </section>
        ) : (
          <div className={list ? styles.list : styles.scene + (leaf ? " " + styles.reading : "")}>
            <section className={styles.story}>
              {active ? (
                <div className={styles.proof}>
                  <button className={styles.back} onClick={back}>← Volver a {trail.at(-2)?.title ?? "la portada"}</button>
                  <span className={styles.meta}>{active.category ? categories[active.category] : section}</span>
                  <h1 className={styles.sub}>{active.title}</h1>
                  <p>{active.text}</p>
                  <Evidence entry={active} />
                  {active.href && <Link className={styles.jump} href={active.href}>Abrir {active.href === "/votaciones" ? "votaciones" : active.href.split("/").length > 2 ? "ficha" : "directorio"}</Link>}
                </div>
              ) : list ? <h1 className={styles.sub}>Índice del archivo</h1> : <Introduction />}
            </section>
            {list ? !leaf && visible.map((entry) => (
              <button key={entry.id} onClick={() => select(entry)}>
                <Icon name={entry.icon} />
                <span><b>{entry.title}</b>{entry.evidence && <small><DateText date={entry.evidence.date} /> · {entry.evidence.source.title}</small>}</span>
              </button>
            )) : (
              <Wheel entries={visible} center={center} selected={leaf} depth={trail.length}
                onSelect={select} onCenter={() => navigate([], 0, !center)} />
            )}
          </div>
        )}
        {!missing && !leaf && count > 1 && (
          <nav aria-label="Páginas del círculo" className={styles.pager}>
            <button disabled={page === 0} onClick={() => navigate(path, page - 1)}>Anterior</button>
            <span>{page + 1} de {count}</span>
            <button disabled={page === count - 1} onClick={() => navigate(path, page + 1)}>Siguiente</button>
          </nav>
        )}
      </div>
    </>
  );
}

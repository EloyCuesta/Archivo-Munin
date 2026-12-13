import { useRef } from "react";
import Link from "next/link";
import { areas, categories } from "./model";
import type { Filters } from "./model";
import { Icon } from "./artwork";
import styles from "./circle.module.css";

export function Search({ filters, years, onApply }: {
  filters: Filters;
  years: string[];
  onApply: (filters: Filters) => void;
}) {
  const dialog = useRef<HTMLDialogElement>(null);
  const input = useRef<HTMLInputElement>(null);
  return (
    <>
      <button onClick={() => {
        dialog.current?.showModal();
        input.current?.focus();
      }}><Icon name="search" /> Buscar</button>
      <dialog ref={dialog} aria-labelledby="circle-search">
        <div className={styles.row}>
          <h2 id="circle-search">Buscar en el círculo</h2>
          <button className={styles.close} aria-label="Cerrar búsqueda" onClick={() => dialog.current?.close()}>×</button>
        </div>
        <form onSubmit={(event) => {
          event.preventDefault();
          const data = new FormData(event.currentTarget);
          dialog.current?.close();
          onApply({
            q: String(data.get("q")).trim(), area: String(data.get("area")),
            category: String(data.get("category")), year: String(data.get("year")),
          });
        }}>
          <label>Nombre o título
            <input ref={input} name="q" type="search" defaultValue={filters.q} maxLength={120} placeholder="Ej. Parlamento" />
          </label>
          <label>Ámbito
            <select name="area" defaultValue={filters.area}>
              <option value="">Todos los ámbitos</option>
              {Object.entries(areas).map(([id, name]) => <option key={id} value={id}>{name}</option>)}
            </select>
          </label>
          <label>Tipo de dato
            <select name="category" defaultValue={filters.category}>
              <option value="">Todos los datos</option>
              {Object.entries(categories).map(([id, name]) => <option key={id} value={id}>{name}</option>)}
            </select>
          </label>
          <label>Año del hecho
            <select name="year" defaultValue={filters.year}>
              <option value="">Todos los años</option>
              {years.map((year) => <option key={year}>{year}</option>)}
            </select>
          </label>
          <p>Los filtros de ámbito y año solo incluyen datos con ese contexto documentado.</p>
          <div className={styles.row}>
            <Link href="/buscar">Buscar en las citas</Link>
            <button type="submit" className={styles.primary}>Ver resultados</button>
          </div>
        </form>
      </dialog>
    </>
  );
}

export function Coverage() {
  const dialog = useRef<HTMLDialogElement>(null);
  return (
    <>
      <button onClick={() => dialog.current?.showModal()}>Cobertura</button>
      <dialog ref={dialog} aria-labelledby="circle-coverage">
        <div className={styles.row}>
          <h2 id="circle-coverage">Cobertura</h2>
          <button className={styles.close} aria-label="Cerrar cobertura" onClick={() => dialog.current?.close()}>×</button>
        </div>
        <p>Los nombres del círculo son entradas al archivo. Su proximidad no acredita una relación.</p>
        <h3>Cantabria</h3>
        <p>El archivo local incluye referencias del INE y de la XI legislatura del Parlamento.
          Falta cubrir la actividad de los ayuntamientos y del Gobierno de Cantabria.</p>
        <h3>España</h3>
        <p>El archivo local contiene una selección de actas del Congreso. El Gobierno de España y el seguimiento completo de compromisos quedan pendientes.</p>
        <h3>Personas y partidos</h3>
        <p>El círculo excluye la demo. Las fichas, programas, votos nominales y las últimas declaraciones disponibles
          dependen de la publicación en la API. El buscador de citas permite consultar otros periodos.</p>
        <p>Sin dato publicado sobre financiación de partidos, pagos personales o reuniones con empresas.
          Un cargo, una declaración o un voto no acreditan un pago.</p>
      </dialog>
    </>
  );
}

import Link from "next/link";
import { Suspense } from "react";
import { ApiStatus } from "./api-status";
import styles from "./page.module.css";

export default function Home() {
  return (
    <main className={styles.page}>
      <header className={styles.header}>
        <h1>Archivo Munin</h1>
        <p>
          Declaraciones, votos y datos económicos de cargos públicos, cada dato con su fuente.
          Proyecto en construcción.
        </p>
      </header>

      <section className={styles.panel} aria-labelledby="apartados">
        <h2 id="apartados">Apartados</h2>
        <ul className={styles.sections}>
          <li><Link href="/comparador">Comparar partidos</Link><span className={styles.sectionNote}>Dos programas electorales, un tema y un periodo común.</span></li>
          <li><Link href="/temas">Posiciones por tema</Link><span className={styles.sectionNote}>Propuestas, declaraciones y votos con sus fuentes.</span></li>
          <li><Link href="/votaciones">Votaciones</Link><span className={styles.sectionNote}>Qué se votó en el Congreso y el acta de cada decisión.</span></li>
          <li>
            <Link href="/politicos">Políticos</Link>
            <span className={styles.sectionNote}>Las personas con ficha, sus cargos y sus declaraciones.</span>
          </li>
          <li>
            <Link href="/autonomicos">Parlamentos autonómicos</Link>
            <span className={styles.sectionNote}>Las cámaras autonómicas, empezando por el Parlamento de Cantabria, con sus grupos y sus diputados.</span>
          </li>
        </ul>
      </section>

      <section className={styles.panel} aria-labelledby="estado-entorno">
        <h2 id="estado-entorno">Estado del entorno de desarrollo</h2>
        <Suspense fallback={<p className={styles.pending}>Comprobando la API…</p>}>
          <ApiStatus />
        </Suspense>
      </section>
    </main>
  );
}

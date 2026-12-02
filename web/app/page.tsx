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

      <section className={styles.panel} aria-labelledby="estado-entorno">
        <h2 id="estado-entorno">Estado del entorno de desarrollo</h2>
        <Suspense fallback={<p className={styles.pending}>Comprobando la API…</p>}>
          <ApiStatus />
        </Suspense>
      </section>
    </main>
  );
}

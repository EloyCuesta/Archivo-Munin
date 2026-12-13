import Link from "next/link";
import { connection } from "next/server";
import { Suspense } from "react";
import { ApiStatus } from "./api-status";
import { Artwork } from "./_circle/artwork";
import { loadCatalog } from "./_circle/catalog";
import { Explorer } from "./_circle/explorer";
import styles from "./_circle/circle.module.css";

async function Circle() {
  await connection();
  return <Explorer {...await loadCatalog()} />;
}

export default function Home() {
  return (
    <main data-munin="" className={styles.root}>
      <Artwork />
      <div className={styles.page}>
        <Suspense fallback={<div className={styles.loading}><h1>Archivo Munin</h1><p role="status">Abriendo el círculo…</p></div>}>
          <Circle />
        </Suspense>
        <footer className={styles.end}>
          <details>
            <summary>Consultas del archivo</summary>
            <nav aria-label="Consultas del archivo">
              <Link href="/autonomicos">Parlamentos autonómicos</Link>
              <Link href="/votaciones">Votaciones del Congreso</Link>
              <Link href="/temas">Posiciones por tema</Link>
              <Link href="/comparador">Comparar partidos</Link>
            </nav>
          </details>
          <details>
            <summary>Estado del servicio</summary>
            <Suspense fallback={<p>Comprobando la API…</p>}><ApiStatus /></Suspense>
          </details>
        </footer>
      </div>
    </main>
  );
}

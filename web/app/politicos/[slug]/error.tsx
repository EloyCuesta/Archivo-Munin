"use client";

import styles from "./person.module.css";

// Se muestra si la API falla al cargar la ficha (no si la persona no existe: eso es un 404).
export default function PersonError({ retry }: { error: unknown; retry: () => void }) {
  return (
    <main className={styles.page}>
      <title>Error al cargar la ficha · Archivo Munin</title>
      <header className={styles.header}>
        <h1>No se ha podido cargar la ficha</h1>
      </header>
      <p>La API no responde o ha devuelto un error. Inténtalo de nuevo en unos segundos.</p>
      <button type="button" className={styles.button} onClick={() => retry()}>
        Reintentar
      </button>
    </main>
  );
}

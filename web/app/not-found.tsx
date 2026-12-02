import type { Metadata } from "next";
import Link from "next/link";
import styles from "./not-found.module.css";

export const metadata: Metadata = {
  title: "Página no encontrada · Archivo Munin",
};

export default function NotFound() {
  return (
    <main className={styles.page}>
      <p className={styles.code}>Error 404</p>
      <h1>No hemos encontrado esta página</h1>
      <p>Puede que la dirección esté mal escrita o que el contenido no esté publicado.</p>
      <p>
        <Link href="/">Volver a la portada</Link>
      </p>
    </main>
  );
}

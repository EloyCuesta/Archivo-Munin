import type { Metadata } from "next";
import Link from "next/link";
import { connection } from "next/server";
import shell from "@/app/_components/public-page.module.css";
import { formatDateTime } from "@/lib/format";
import { readSession, type SessionCheck } from "@/lib/session";
import { logOutAction } from "./actions";
import styles from "./panel.module.css";

export const metadata: Metadata = {
  title: "Panel · Archivo Munin",
};

// La sesión se comprueba con la API en cada visita, sin caché: la página espera a saberlo
// en lugar de mostrar antes un texto de espera (D-19 y D-23).
export const instant = false;

export default async function PanelPage() {
  await connection();
  const check = await readSession();

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <h1>Panel</h1>
      </header>
      <PanelBody check={check} />
    </main>
  );
}

function PanelBody({ check }: { check: SessionCheck }) {
  switch (check.kind) {
    case "valid":
      return (
        <>
          <p>
            Sesión iniciada como <strong>{check.session.username}</strong>. Caduca el{" "}
            <time dateTime={check.session.expiresAt} className={styles.instant}>
              {formatDateTime(check.session.expiresAt)}
            </time>{" "}
            (hora peninsular); después hay que volver a entrar.
          </p>
          <nav aria-label="Secciones del panel">
            <ul className={shell.records}>
              <li>
                <span className={shell.recordTitle}>
                  <Link href="/panel/partidos">Partidos</Link>
                </span>
                <span className={shell.recordLine}>
                  Crear, corregir y publicar partidos, con la fuente de su nombre y sus siglas y el historial de cada
                  cambio.
                </span>
              </li>
              <li>
                <span className={shell.recordTitle}>
                  <Link href="/panel/personas">Personas</Link>
                </span>
                <span className={shell.recordLine}>
                  Crear, corregir y publicar personas, con la fuente de su nombre y el historial de cada cambio.
                </span>
              </li>
              <li>
                <span className={shell.recordTitle}>
                  <Link href="/panel/conceptos">Retribuciones y pagos</Link>
                </span>
                <span className={shell.recordLine}>
                  Crear, publicar, corregir y retirar baremos, cifras declaradas y pagos documentados, con su periodo, su
                  fuente y el historial de cada cambio.
                </span>
              </li>
              <li>
                <span className={shell.recordTitle}>
                  <Link href="/panel/bienes">Bienes declarados</Link>
                </span>
                <span className={shell.recordLine}>
                  Comparar con el documento oficial, publicar y retirar las declaraciones de bienes cargadas desde un
                  lote revisado, con el historial de cada cambio.
                </span>
              </li>
              <li>
                <span className={shell.recordTitle}>
                  <Link href="/panel/posiciones">Posiciones por tema</Link> ·
                  <Link href="/panel/citas">Citas</Link>
                </span>
                <span className={shell.recordLine}>
                  Crear, publicar, corregir y retirar citas, con su fuente y el historial de cada cambio.
                </span>
              </li>
              <li>
                <span className={shell.recordTitle}>
                  <Link href="/panel/rectificaciones">Solicitudes de rectificación</Link>
                </span>
                <span className={shell.recordLine}>
                  Revisar lo que llega desde la web, aceptarlo enlazando la corrección o la retirada del dato, o
                  rechazarlo con una nota.
                </span>
              </li>
            </ul>
          </nav>
          <LogOutButton />
        </>
      );
    case "invalid":
      return (
        <>
          <p className={shell.error}>La sesión ha caducado o se ha cerrado.</p>
          <p>
            <Link href="/panel/entrar">Volver a entrar</Link>
          </p>
        </>
      );
    case "unavailable":
      return (
        <>
          <p className={shell.error}>
            La API no responde o ha devuelto un error, así que no se puede comprobar la sesión. Inténtalo de nuevo en unos
            segundos.
          </p>
          <LogOutButton />
        </>
      );
    case "none":
      return (
        <p>
          No has entrado en este navegador. <Link href="/panel/entrar">Entrar</Link>
        </p>
      );
  }
}

/** «Cerrar sesión». También cuando la API no responde: así se puede salir de un equipo compartido. */
function LogOutButton() {
  return (
    <form action={logOutAction} className={styles.logout}>
      <button type="submit" className={shell.button}>
        Cerrar sesión
      </button>
    </form>
  );
}

"use client";

import { useEffect, useRef } from "react";
import shell from "./public-page.module.css";

/**
 * La pantalla de una ficha que no se ha podido cargar porque la API no responde o ha
 * devuelto un error (no porque no exista: eso es un 404). Al aparecer, también tras pulsar
 * «Reintentar» sin éxito, lleva el foco al título para que se anuncie qué ha pasado.
 */
export function LoadError({ retry }: { retry: () => void }) {
  const heading = useRef<HTMLHeadingElement>(null);
  useEffect(() => {
    heading.current?.focus();
  }, []);

  return (
    <main className={shell.page}>
      <title>Error al cargar la ficha · Archivo Munin</title>
      <header className={shell.header}>
        <h1 ref={heading} tabIndex={-1}>
          No se ha podido cargar la ficha
        </h1>
      </header>
      <p>La API no responde o ha devuelto un error. Inténtalo de nuevo en unos segundos.</p>
      <button type="button" className={shell.button} onClick={() => retry()}>
        Reintentar
      </button>
    </main>
  );
}

"use client";

import { useEffect } from "react";

/**
 * Tras un rechazo, el foco va al primer campo que revisar (`autoFocus`), pero al navegar con
 * JavaScript Next.js deja la vista arriba, y en móvil el campo queda fuera de la pantalla. Esto lo
 * trae a la vista, con su error debajo. Sin JavaScript no hace falta: el navegador ya lleva la
 * vista al campo con `autofocus`.
 */
export function RevealFocus() {
  useEffect(() => {
    // Un fotograma después, cuando Next.js ya ha colocado la vista.
    const frame = requestAnimationFrame(() => {
      const active = document.activeElement;
      if (
        active instanceof HTMLInputElement ||
        active instanceof HTMLTextAreaElement ||
        active instanceof HTMLSelectElement
      ) {
        active.scrollIntoView({ block: "center" });
      }
    });
    return () => cancelAnimationFrame(frame);
  }, []);
  return null;
}

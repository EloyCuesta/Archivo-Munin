"use client";

import { useEffect, useRef } from "react";

/**
 * El título de unos resultados («Resultados» en la búsqueda, «Personas» en el listado de
 * políticos). Cuando cambian los filtros sin recargar la página (el formulario, «Quitar
 * filtros», un tema o «Atrás»), lleva a él la vista y el foco: así quien usa el teclado o un
 * lector de pantalla sigue en los resultados, y en móvil se ven sin desplazarse. En la primera
 * carga no hace nada. `filters` identifica los filtros.
 */
export function ResultsHeading({
  id,
  filters,
  children = "Resultados",
}: {
  id: string;
  filters: string;
  children?: string;
}) {
  const heading = useRef<HTMLHeadingElement>(null);
  const shown = useRef(filters);

  useEffect(() => {
    if (shown.current === filters) {
      return;
    }
    shown.current = filters;
    heading.current?.scrollIntoView({ block: "start" });
    heading.current?.focus({ preventScroll: true });
  }, [filters]);

  return (
    <h2 id={id} ref={heading} tabIndex={-1}>
      {children}
    </h2>
  );
}

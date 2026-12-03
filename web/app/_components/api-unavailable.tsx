import shell from "./public-page.module.css";

/**
 * Lo que ve la persona en lugar de un listado (o de los resultados de una búsqueda) cuando la
 * API no responde o devuelve un error.
 */
export function ApiUnavailable({ what = "el listado" }: { what?: "el listado" | "la búsqueda" }) {
  return (
    <p className={shell.error}>
      La API no responde o ha devuelto un error, así que no se puede mostrar {what}. Inténtalo de nuevo en unos
      segundos.
    </p>
  );
}

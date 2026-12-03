import shell from "./public-page.module.css";

/** Lo que ve la persona en lugar de un listado cuando la API no responde o devuelve un error. */
export function ApiUnavailable() {
  return (
    <p className={shell.error}>
      La API no responde o ha devuelto un error, así que no se puede mostrar el listado. Inténtalo de nuevo en unos
      segundos.
    </p>
  );
}

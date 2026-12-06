import "server-only";
import { redirect } from "next/navigation";
import type { PanelResult, SourceInput } from "@/lib/panel-api";
import { revisionFieldNames, sourceFieldNames } from "./fields";

/**
 * Lo que comparten las Server Actions de partidos, personas y citas: leer el formulario y salir de
 * la acción según la respuesta de la API. No es un archivo «use server»: estas funciones no se
 * pueden llamar desde el navegador.
 */

/** Un campo de texto del formulario, tal cual: la API recorta los espacios y lo comprueba. */
export function text(formData: FormData, name: string): string {
  const value = formData.get(name);
  return typeof value === "string" ? value : "";
}

/**
 * Un id del formulario: el del registro, del campo oculto `id`, u otro (la persona de una cita).
 * Null si no es un número entero positivo.
 */
export function readId(formData: FormData, name = "id"): number | null {
  const value = text(formData, name);
  return /^[1-9][0-9]{0,9}$/.test(value) && Number(value) <= 2147483647 ? Number(value) : null;
}

/** Los campos de la fuente. Si todos van vacíos, la API entiende que no hay fuente. */
export function readSource(formData: FormData): SourceInput {
  return {
    url: text(formData, sourceFieldNames.url),
    title: text(formData, sourceFieldNames.title),
    publisher: text(formData, sourceFieldNames.publisher),
    publishedOn: text(formData, sourceFieldNames.publishedOn),
    accessedOn: text(formData, sourceFieldNames.accessedOn),
  };
}

/**
 * El motivo y la versión que leyó el formulario (D-25). La API compara la versión con la de la
 * base y, si otra petición ha cambiado el registro desde entonces, no guarda nada (409).
 */
export function readRevision(formData: FormData): { reason: string; updatedAt: string } {
  return { reason: text(formData, revisionFieldNames.reason), updatedAt: readVersion(formData) };
}

/** La versión que leyó el formulario, del campo oculto. */
export function readVersion(formData: FormData): string {
  return text(formData, revisionFieldNames.version);
}

/**
 * Si un guardado no ha cambiado nada: la API lo devuelve con la misma versión que leyó el
 * formulario, escrita igual, y sin nada nuevo en el historial.
 */
export function unchanged(sentVersion: string, saved: { updatedAt: string }): boolean {
  return sentVersion !== "" && sentVersion === saved.updatedAt;
}

/** Los códigos de error de la URL a partir de las claves de error de la API, sin repetir. */
function errorCodes(fields: string[], apiFields: ReadonlyMap<string, string>): string {
  const codes = new Set(fields.map((field) => apiFields.get(field) ?? "datos"));
  return codes.size === 0 ? "datos" : [...codes].join(",");
}

/**
 * Sale de la acción cuando la API no ha hecho lo que se pedía: vuelve a `page` con el motivo
 * en la URL, o a «Entrar» si la sesión ya no vale. Una página que no existe lo dice ella misma.
 */
export function leaveOnFailure(
  result: Exclude<PanelResult<unknown>, { kind: "ok" }>,
  page: string,
  apiFields: ReadonlyMap<string, string>,
): never {
  switch (result.kind) {
    case "unauthorized":
      redirect("/panel/entrar?sesion=caducada");
    case "invalid":
      redirect(`${page}?error=${errorCodes(result.fields, apiFields)}`);
    case "not-found":
      redirect(page);
    case "conflict":
      redirect(`${page}?error=conflicto`);
    case "unavailable":
      redirect(`${page}?error=api`);
  }
}

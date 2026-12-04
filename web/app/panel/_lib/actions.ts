import "server-only";
import { redirect } from "next/navigation";
import type { PanelResult, SourceInput } from "@/lib/panel-api";
import { sourceFieldNames } from "./fields";

/**
 * Lo que comparten las Server Actions de partidos y personas: leer el formulario y salir de la
 * acción según la respuesta de la API. No es un archivo «use server»: estas funciones no se
 * pueden llamar desde el navegador.
 */

/** Un campo de texto del formulario, tal cual: la API recorta los espacios y lo comprueba. */
export function text(formData: FormData, name: string): string {
  const value = formData.get(name);
  return typeof value === "string" ? value : "";
}

/** El id del registro, del campo oculto `id`. Null si no es un número entero positivo. */
export function readId(formData: FormData): number | null {
  const value = text(formData, "id");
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

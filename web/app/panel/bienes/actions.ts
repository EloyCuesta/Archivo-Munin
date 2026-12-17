"use server";

import { updateTag } from "next/cache";
import { redirect } from "next/navigation";
import { directoryCacheTag } from "@/lib/directory-cache";
import { publishPanelAssetDeclaration, retirePanelAssetDeclaration } from "@/lib/panel-api";
import { leaveOnFailure, readId, text } from "../_lib/actions";
import { retireApiFields, revisionFieldNames } from "../_lib/fields";

/*
 * Las acciones de las declaraciones de bienes (T20): publicar y retirar. El panel no las crea ni
 * cambia sus partidas, que llegan revisadas con `cargar-bienes`. Como las demás, avisan con un
 * código en la URL para que funcionen sin JavaScript e invalidan la caché del directorio, que
 * incluye la ficha de la persona.
 */

/** La versión que leyó la página (un entero), o -1 si no llega: la API responde entonces 409 o 400. */
function readVersion(formData: FormData): number {
  const value = text(formData, revisionFieldNames.version);
  return /^[0-9]{1,9}$/.test(value) ? Number(value) : -1;
}

export async function publishAssetDeclarationAction(formData: FormData): Promise<void> {
  const id = readId(formData);
  if (id === null) {
    redirect("/panel/bienes");
  }
  const page = `/panel/bienes/${id}`;
  const result = await publishPanelAssetDeclaration(id, readVersion(formData));
  if (result.kind === "invalid") {
    redirect(`${page}?error=publicar-sin-fuente`);
  }
  if (result.kind === "conflict") {
    redirect(`${page}?error=publicar-conflicto`);
  }
  if (result.kind === "unavailable") {
    redirect(`${page}?error=publicar-api`);
  }
  if (result.kind !== "ok") {
    leaveOnFailure(result, page, new Map());
  }
  updateTag(directoryCacheTag);
  redirect(`${page}?guardado=publicado${result.data.person.status === "draft" ? "-sin-persona" : ""}`);
}

/** «Retirar»: con el motivo, deja de verse en la web, sin vuelta atrás. */
export async function retireAssetDeclarationAction(formData: FormData): Promise<void> {
  const id = readId(formData);
  if (id === null) {
    redirect("/panel/bienes");
  }
  const page = `/panel/bienes/${id}`;
  const result = await retirePanelAssetDeclaration(id, {
    reason: text(formData, revisionFieldNames.retireReason),
    version: readVersion(formData),
  });
  if (result.kind === "conflict") {
    redirect(`${page}?error=retirar-conflicto`);
  }
  if (result.kind === "unavailable") {
    redirect(`${page}?error=retirar-api`);
  }
  if (result.kind !== "ok") {
    leaveOnFailure(result, page, retireApiFields);
  }
  updateTag(directoryCacheTag);
  redirect(`${page}?guardado=retirado`);
}

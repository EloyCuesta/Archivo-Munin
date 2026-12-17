"use server";

import { redirect } from "next/navigation";
import {
  acceptPanelRectification,
  rejectPanelRectification,
  reviewPanelRectification,
} from "@/lib/panel-api";
import { leaveOnFailure, readId, text } from "../_lib/actions";
import { rectificationFieldNames, revisionFieldNames } from "../_lib/fields";

/*
 * Las acciones de una solicitud de rectificación (T21, D-43): pasarla a revisión, aceptarla y
 * rechazarla. Ninguna cambia el dato publicado: la corrección o la retirada se hacen antes desde la
 * página del dato, que ya invalida la caché de la web. Como las demás, avisan con un código en la URL.
 */

/** La versión que leyó la página (un entero), o -1 si no llega: la API responde entonces 409. */
function readVersion(formData: FormData): number {
  const value = text(formData, revisionFieldNames.version);
  return /^[0-9]{1,9}$/.test(value) ? Number(value) : -1;
}

function pageOf(formData: FormData): { id: number; page: string } {
  const id = readId(formData);
  if (id === null) {
    redirect("/panel/rectificaciones");
  }
  return { id, page: `/panel/rectificaciones/${id}` };
}

export async function reviewRectificationAction(formData: FormData): Promise<void> {
  const { id, page } = pageOf(formData);
  const result = await reviewPanelRectification(id, readVersion(formData));
  if (result.kind !== "ok") {
    leaveOnFailure(result, page, new Map());
  }
  redirect(`${page}?guardado=revision`);
}

/** El cambio elegido, «revision:12» o «policy-revision:3». Null si no llega ninguno válido. */
function readChange(formData: FormData): { source: string; id: number } | null {
  const match = /^(revision|policy-revision):([1-9][0-9]{0,9})$/.exec(text(formData, rectificationFieldNames.change));
  return match ? { source: match[1], id: Number(match[2]) } : null;
}

export async function acceptRectificationAction(formData: FormData): Promise<void> {
  const { id, page } = pageOf(formData);
  const result = await acceptPanelRectification(id, {
    version: readVersion(formData),
    note: text(formData, rectificationFieldNames.acceptNote),
    change: readChange(formData),
  });
  if (result.kind !== "ok") {
    leaveOnFailure(
      result,
      page,
      new Map([
        ["note", rectificationFieldNames.acceptNote],
        ["change", rectificationFieldNames.change],
        ["version", "conflicto"],
      ]),
    );
  }
  redirect(`${page}?guardado=aceptada`);
}

export async function rejectRectificationAction(formData: FormData): Promise<void> {
  const { id, page } = pageOf(formData);
  const result = await rejectPanelRectification(id, {
    version: readVersion(formData),
    note: text(formData, rectificationFieldNames.rejectNote),
  });
  if (result.kind !== "ok") {
    leaveOnFailure(
      result,
      page,
      new Map([
        ["note", rectificationFieldNames.rejectNote],
        ["version", "conflicto"],
      ]),
    );
  }
  redirect(`${page}?guardado=rechazada`);
}

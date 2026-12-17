"use server";

import { redirect } from "next/navigation";
import { kindOfType, submitRectification } from "@/lib/rectifications";
import { rectificationFields } from "./fields";

/*
 * El envío del formulario público (T21, D-43). Como los formularios del panel, avisa con un código
 * en la URL para que funcione sin JavaScript. La URL solo lleva el tipo, el dato y el código: nunca
 * el motivo ni el contacto.
 */

function text(formData: FormData, name: string): string {
  const value = formData.get(name);
  return typeof value === "string" ? value : "";
}

/** De las claves de error de la API, a los códigos de la página. */
const apiFields = new Map([
  ["target", "dato"],
  ["reason", rectificationFields.reason],
  ["evidenceUrl", rectificationFields.evidence],
  ["contact", rectificationFields.contact],
]);

export async function submitRectificationAction(formData: FormData): Promise<void> {
  const type = text(formData, rectificationFields.type);
  const ref = text(formData, rectificationFields.ref);
  const kind = kindOfType(type);
  const page = `/rectificar?${new URLSearchParams({ tipo: type, ref }).toString()}`;
  if (kind === null || ref === "") {
    redirect(page);
  }

  const outcome = await submitRectification({
    kind,
    ref,
    reason: text(formData, rectificationFields.reason),
    evidenceUrl: text(formData, rectificationFields.evidence),
    contact: text(formData, rectificationFields.contact),
    website: text(formData, rectificationFields.trap),
  });

  switch (outcome.kind) {
    case "received":
      redirect(`${page}&enviada=1`);
    case "invalid": {
      const codes = new Set(outcome.fields.map((field) => apiFields.get(field) ?? "datos"));
      redirect(`${page}&error=${[...(codes.size === 0 ? ["datos"] : codes)].join(",")}`);
    }
    case "not-found":
      redirect(`${page}&error=no-visible`);
    case "too-large":
      redirect(`${page}&error=grande`);
    case "too-many":
      redirect(`${page}&error=frecuencia`);
    case "unavailable":
      redirect(`${page}&error=api`);
  }
}

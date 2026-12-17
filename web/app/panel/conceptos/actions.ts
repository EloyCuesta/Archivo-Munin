"use server";

import { updateTag } from "next/cache";
import { redirect } from "next/navigation";
import { directoryCacheTag } from "@/lib/directory-cache";
import {
  publishPanelConcept,
  retirePanelConcept,
  savePanelConcept,
  type EconomicConceptInput,
  type PanelEconomicConcept,
} from "@/lib/panel-api";
import { leaveOnFailure, readId, readSource, text } from "../_lib/actions";
import { conceptApiFields, conceptFieldNames, retireApiFields, revisionFieldNames, sourceFieldNames } from "../_lib/fields";

/*
 * Las acciones de los conceptos económicos (T17), como las de las citas: avisan con un código en
 * la URL, para que funcionen sin JavaScript, y lo que cambia algo que se ve en la web invalida la
 * caché del directorio, que incluye las fichas de retribuciones y de las personas.
 */

/** La versión que leyó el formulario (un entero), o undefined si no llega. */
function readConceptVersion(formData: FormData): number | undefined {
  const value = text(formData, revisionFieldNames.version);
  return /^[0-9]{1,9}$/.test(value) ? Number(value) : undefined;
}

function readConcept(formData: FormData): EconomicConceptInput {
  return {
    name: text(formData, conceptFieldNames.name),
    nature: text(formData, conceptFieldNames.nature),
    institutionId: readId(formData, conceptFieldNames.institution),
    role: text(formData, conceptFieldNames.role),
    positionId: readId(formData, conceptFieldNames.position),
    amount: text(formData, conceptFieldNames.amount),
    currency: text(formData, conceptFieldNames.currency),
    unit: text(formData, conceptFieldNames.unit),
    startsOn: text(formData, conceptFieldNames.startsOn),
    endsOn: text(formData, conceptFieldNames.endsOn),
    source: readSource(formData),
    reference: text(formData, sourceFieldNames.reference),
    reason: text(formData, revisionFieldNames.reason),
    version: readConceptVersion(formData),
  };
}

/** Lo declarado o pagado a una persona en borrador no se ve aunque esté publicado (D-24). */
function visibility(concept: PanelEconomicConcept): "" | "-sin-persona" {
  return concept.scope.personStatus === "draft" ? "-sin-persona" : "";
}

export async function createConceptAction(formData: FormData): Promise<void> {
  const result = await savePanelConcept(null, readConcept(formData));
  if (result.kind !== "ok") {
    leaveOnFailure(result, "/panel/conceptos/nuevo", conceptApiFields);
  }
  redirect(`/panel/conceptos/${result.data.id}?guardado=creado`);
}

/** «Guardar»: en un borrador, cambios; en uno publicado, una corrección con su motivo. */
export async function saveConceptAction(formData: FormData): Promise<void> {
  const id = readId(formData);
  if (id === null) {
    redirect("/panel/conceptos");
  }
  const page = `/panel/conceptos/${id}`;
  const input = readConcept(formData);
  const result = await savePanelConcept(id, input);
  if (result.kind !== "ok") {
    leaveOnFailure(result, page, conceptApiFields);
  }
  if (result.data.version === input.version) {
    redirect(`${page}?guardado=sin-cambios`);
  }
  if (result.data.status === "published") {
    updateTag(directoryCacheTag);
    redirect(`${page}?guardado=correccion`);
  }
  redirect(`${page}?guardado=borrador`);
}

/** «Guardar y publicar»: guarda el borrador y lo publica con la versión recién guardada. */
export async function saveConceptAndPublishAction(formData: FormData): Promise<void> {
  const id = readId(formData);
  if (id === null) {
    redirect("/panel/conceptos");
  }
  const page = `/panel/conceptos/${id}`;
  const saved = await savePanelConcept(id, readConcept(formData));
  if (saved.kind !== "ok") {
    leaveOnFailure(saved, page, conceptApiFields);
  }
  const published = await publishPanelConcept(id, saved.data.version);
  if (published.kind === "invalid") {
    redirect(`${page}?error=publicar-sin-fuente`);
  }
  if (published.kind === "unavailable") {
    redirect(`${page}?error=api-publicar`);
  }
  if (published.kind === "conflict") {
    redirect(`${page}?error=publicar-conflicto`);
  }
  if (published.kind === "unauthorized") {
    redirect("/panel/entrar?sesion=caducada-sin-publicar");
  }
  if (published.kind !== "ok") {
    leaveOnFailure(published, page, conceptApiFields);
  }
  updateTag(directoryCacheTag);
  redirect(`${page}?guardado=publicado${visibility(published.data)}`);
}

/** «Retirar»: con el motivo, deja de verse en la web, sin vuelta atrás. */
export async function retireConceptAction(formData: FormData): Promise<void> {
  const id = readId(formData);
  if (id === null) {
    redirect("/panel/conceptos");
  }
  const page = `/panel/conceptos/${id}`;
  const result = await retirePanelConcept(id, {
    reason: text(formData, revisionFieldNames.retireReason),
    version: readConceptVersion(formData) ?? -1,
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

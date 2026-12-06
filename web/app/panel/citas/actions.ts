"use server";

import { updateTag } from "next/cache";
import { redirect } from "next/navigation";
import { directoryCacheTag } from "@/lib/directory-cache";
import {
  publishPanelStatement,
  retirePanelStatement,
  savePanelStatement,
  type PanelStatement,
  type StatementInput,
} from "@/lib/panel-api";
import { leaveOnFailure, readId, readRevision, readSource, readVersion, text, unchanged } from "../_lib/actions";
import {
  retireApiFields,
  revisionFieldNames,
  sourceFieldNames,
  statementApiFields,
  statementFieldNames,
} from "../_lib/fields";

/*
 * Las acciones de los formularios de citas (D-25), como las de partidos y personas: avisan con un
 * código en la URL, para que funcionen también sin JavaScript, y si la sesión ya no vale se vuelve
 * a «Entrar». Lo que cambia algo que se ve en la web invalida la caché del directorio, que incluye
 * las fichas de las personas con sus citas; la búsqueda no tiene caché (D-20).
 */

/** «Crear borrador»: quién la dijo, el texto y la fecha; la fuente se añade en su página. */
export async function createStatementAction(formData: FormData): Promise<void> {
  const result = await savePanelStatement(null, {
    personId: readId(formData, statementFieldNames.person),
    text: text(formData, statementFieldNames.text),
    statedOn: text(formData, statementFieldNames.statedOn),
  });
  if (result.kind !== "ok") {
    leaveOnFailure(result, "/panel/citas/nueva", statementApiFields);
  }
  redirect(`/panel/citas/${result.data.id}?guardado=creado`);
}

/** Lo que envía el formulario de edición. En una cita publicada, la persona va oculta: no cambia. */
function readStatement(formData: FormData): StatementInput {
  return {
    personId: readId(formData, statementFieldNames.person),
    text: text(formData, statementFieldNames.text),
    statedOn: text(formData, statementFieldNames.statedOn),
    source: readSource(formData),
    reference: text(formData, sourceFieldNames.reference),
    ...readRevision(formData),
  };
}

/** La cita de una persona en borrador no se ve en la web aunque esté publicada (D-24): el aviso lo dice. */
function visibility(statement: PanelStatement): "" | "-sin-persona" {
  return statement.person.status === "published" ? "" : "-sin-persona";
}

/**
 * «Guardar borrador» o «Guardar corrección». En una cita publicada, la corrección se ve en la web
 * en la siguiente visita, con su fecha.
 */
export async function saveStatementAction(formData: FormData): Promise<void> {
  const id = readId(formData);
  if (id === null) {
    redirect("/panel/citas");
  }
  const page = `/panel/citas/${id}`;
  const input = readStatement(formData);
  const result = await savePanelStatement(id, input);
  if (result.kind !== "ok") {
    leaveOnFailure(result, page, statementApiFields);
  }
  if (unchanged(input.updatedAt ?? "", result.data)) {
    redirect(`${page}?guardado=sin-cambios`);
  }
  if (result.data.status === "published") {
    updateTag(directoryCacheTag);
    redirect(`${page}?guardado=correccion${visibility(result.data)}`);
  }
  redirect(`${page}?guardado=borrador`);
}

/** «Guardar y publicar»: guarda el borrador y, si tiene fuente, lo publica. */
export async function saveStatementAndPublishAction(formData: FormData): Promise<void> {
  const id = readId(formData);
  if (id === null) {
    redirect("/panel/citas");
  }
  const page = `/panel/citas/${id}`;
  const saved = await savePanelStatement(id, readStatement(formData));
  if (saved.kind !== "ok") {
    leaveOnFailure(saved, page, statementApiFields);
  }

  // Con la versión recién guardada: si otra petición la cambia entre medias, no se publica.
  const published = await publishPanelStatement(id, saved.data.updatedAt);
  if (published.kind === "invalid") {
    redirect(`${page}?error=publicar-sin-fuente`);
  }
  // Los cambios ya están guardados: estos avisos lo dicen, en lugar de «No se ha guardado nada».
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
    leaveOnFailure(published, page, statementApiFields);
  }
  updateTag(directoryCacheTag);
  redirect(`${page}?guardado=publicado${visibility(published.data)}`);
}

/** «Retirar»: con el motivo, la cita deja de verse en la web, sin vuelta atrás (D-25). */
export async function retireStatementAction(formData: FormData): Promise<void> {
  const id = readId(formData);
  if (id === null) {
    redirect("/panel/citas");
  }
  const page = `/panel/citas/${id}`;
  const result = await retirePanelStatement(id, {
    reason: text(formData, revisionFieldNames.retireReason),
    updatedAt: readVersion(formData),
  });
  // Sus avisos dicen que no se ha retirado, no que no se ha guardado.
  if (result.kind === "conflict") {
    redirect(`${page}?error=retirar-conflicto`);
  }
  if (result.kind === "unavailable") {
    redirect(`${page}?error=retirar-api`);
  }
  if (result.kind !== "ok") {
    leaveOnFailure(result, page, retireApiFields);
  }
  // Si estaba publicada, la ficha de su persona deja de mostrarla en la siguiente visita.
  updateTag(directoryCacheTag);
  redirect(`${page}?guardado=retirada`);
}

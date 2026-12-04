"use server";

import { updateTag } from "next/cache";
import { redirect } from "next/navigation";
import { directoryCacheTag } from "@/lib/directory-cache";
import { publishPanelPerson, savePanelPerson, type PersonInput } from "@/lib/panel-api";
import { leaveOnFailure, readId, readSource, text } from "../_lib/actions";
import { personApiFields, sourceFieldNames } from "../_lib/fields";

/*
 * Las acciones de los formularios de personas (D-22), como las de partidos
 * (`app/panel/partidos/actions.ts`): avisan con un código en la URL, para que funcionen también
 * sin JavaScript, y si la sesión ya no vale se vuelve a «Entrar».
 */

/** «Crear borrador»: solo el nombre; lo demás se añade en su página. */
export async function createPersonAction(formData: FormData): Promise<void> {
  const result = await savePanelPerson(null, { fullName: text(formData, "nombre") });
  if (result.kind !== "ok") {
    leaveOnFailure(result, "/panel/personas/nueva", personApiFields);
  }
  redirect(`/panel/personas/${result.data.id}?guardado=creado`);
}

/** Lo que envía el formulario de edición. Una persona publicada no envía el enlace: ya no cambia. */
function readPerson(formData: FormData): PersonInput {
  return {
    fullName: text(formData, "nombre"),
    slug: text(formData, "enlace"),
    source: readSource(formData),
    reference: text(formData, sourceFieldNames.reference),
  };
}

/**
 * «Guardar borrador» o «Guardar cambios». Si la persona está publicada, el cambio sale en la web
 * en la siguiente visita: se invalida la caché del directorio, que incluye las fichas de los
 * partidos donde aparece.
 */
export async function savePersonAction(formData: FormData): Promise<void> {
  const id = readId(formData);
  if (id === null) {
    redirect("/panel/personas");
  }
  const page = `/panel/personas/${id}`;
  const result = await savePanelPerson(id, readPerson(formData));
  if (result.kind !== "ok") {
    leaveOnFailure(result, page, personApiFields);
  }
  if (result.data.status === "published") {
    updateTag(directoryCacheTag);
    redirect(`${page}?guardado=cambios`);
  }
  redirect(`${page}?guardado=borrador`);
}

/** «Guardar y publicar»: guarda el borrador y, si tiene fuente, lo publica. */
export async function savePersonAndPublishAction(formData: FormData): Promise<void> {
  const id = readId(formData);
  if (id === null) {
    redirect("/panel/personas");
  }
  const page = `/panel/personas/${id}`;
  const saved = await savePanelPerson(id, readPerson(formData));
  if (saved.kind !== "ok") {
    leaveOnFailure(saved, page, personApiFields);
  }

  const published = await publishPanelPerson(id);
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
    leaveOnFailure(published, page, personApiFields);
  }
  updateTag(directoryCacheTag);
  redirect(`${page}?guardado=publicado`);
}

"use server";

import { updateTag } from "next/cache";
import { redirect } from "next/navigation";
import { directoryCacheTag } from "@/lib/directory-cache";
import { publishPanelPerson, savePanelPerson, type PersonInput } from "@/lib/panel-api";
import { leaveOnFailure, readId, readRevision, readSource, text, unchanged } from "../_lib/actions";
import { personApiFields, personPublishErrors, sourceFieldNames } from "../_lib/fields";

/*
 * Las acciones de los formularios de personas (D-24), como las de partidos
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
    ...readRevision(formData),
  };
}

/**
 * «Guardar borrador» o «Guardar corrección». Si la persona está publicada, el cambio sale en la web
 * en la siguiente visita: se invalida la caché del directorio, que incluye las fichas de los
 * partidos donde aparece.
 */
export async function savePersonAction(formData: FormData): Promise<void> {
  const id = readId(formData);
  if (id === null) {
    redirect("/panel/personas");
  }
  const page = `/panel/personas/${id}`;
  const input = readPerson(formData);
  const result = await savePanelPerson(id, input);
  if (result.kind !== "ok") {
    leaveOnFailure(result, page, personApiFields);
  }
  if (unchanged(input.updatedAt ?? "", result.data)) {
    redirect(`${page}?guardado=sin-cambios`);
  }
  if (result.data.status === "published") {
    updateTag(directoryCacheTag);
    redirect(`${page}?guardado=correccion`);
  }
  redirect(`${page}?guardado=borrador`);
}

/**
 * «Guardar y publicar»: guarda el borrador y lo publica si tiene fuente y, si tiene un cargo
 * importado, su ficha está comprobada (D-27).
 */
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

  // Con la versión recién guardada: si otra petición lo cambia entre medias, no se publica.
  const published = await publishPanelPerson(id, saved.data.updatedAt);
  if (published.kind === "invalid") {
    // La API comprueba de una en una y devuelve la primera que falta: un solo aviso. Si no es
    // ninguna de estas, se avisa como cualquier otro dato que no vale (abajo).
    const code = published.fields.map((field) => personPublishErrors.get(field)).find((known) => known !== undefined);
    if (code !== undefined) {
      redirect(`${page}?error=${code}`);
    }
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

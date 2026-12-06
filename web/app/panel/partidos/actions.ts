"use server";

import { updateTag } from "next/cache";
import { redirect } from "next/navigation";
import { directoryCacheTag } from "@/lib/directory-cache";
import { publishPanelParty, savePanelParty, type PartyInput } from "@/lib/panel-api";
import { leaveOnFailure, readId, readRevision, readSource, text, unchanged } from "../_lib/actions";
import { partyApiFields, sourceFieldNames } from "../_lib/fields";

/*
 * Las acciones de los formularios de partidos (D-24). Como «Entrar», avisan con un código en
 * la URL y no con useActionState, para que funcionen también sin JavaScript (web/AGENTS.md).
 * La API exige la sesión en cada llamada: si ya no vale, se vuelve a «Entrar».
 */

/** «Crear borrador»: solo el nombre y las siglas; lo demás se añade en su página. */
export async function createPartyAction(formData: FormData): Promise<void> {
  const result = await savePanelParty(null, { name: text(formData, "nombre"), shortName: text(formData, "siglas") });
  if (result.kind !== "ok") {
    leaveOnFailure(result, "/panel/partidos/nuevo", partyApiFields);
  }
  redirect(`/panel/partidos/${result.data.id}?guardado=creado`);
}

/** Lo que envía el formulario de edición. Un partido publicado no envía el enlace: ya no cambia. */
function readParty(formData: FormData): PartyInput {
  return {
    name: text(formData, "nombre"),
    shortName: text(formData, "siglas"),
    slug: text(formData, "enlace"),
    source: readSource(formData),
    reference: text(formData, sourceFieldNames.reference),
    ...readRevision(formData),
  };
}

/**
 * «Guardar borrador» o «Guardar corrección». Si el partido está publicado, el cambio sale en la web
 * en la siguiente visita: se invalida la caché del directorio.
 */
export async function savePartyAction(formData: FormData): Promise<void> {
  const id = readId(formData);
  if (id === null) {
    redirect("/panel/partidos");
  }
  const page = `/panel/partidos/${id}`;
  const input = readParty(formData);
  const result = await savePanelParty(id, input);
  if (result.kind !== "ok") {
    leaveOnFailure(result, page, partyApiFields);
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

/** «Guardar y publicar»: guarda el borrador y, si tiene fuente, lo publica. */
export async function savePartyAndPublishAction(formData: FormData): Promise<void> {
  const id = readId(formData);
  if (id === null) {
    redirect("/panel/partidos");
  }
  const page = `/panel/partidos/${id}`;
  const saved = await savePanelParty(id, readParty(formData));
  if (saved.kind !== "ok") {
    leaveOnFailure(saved, page, partyApiFields);
  }

  // Con la versión recién guardada: si otra petición lo cambia entre medias, no se publica.
  const published = await publishPanelParty(id, saved.data.updatedAt);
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
    leaveOnFailure(published, page, partyApiFields);
  }
  updateTag(directoryCacheTag);
  redirect(`${page}?guardado=publicado`);
}

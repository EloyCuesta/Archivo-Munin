import type { Metadata } from "next";
import { connection } from "next/server";
import { cache } from "react";
import shell from "@/app/_components/public-page.module.css";
import { getPanelPerson, type PanelPerson, type PanelResult } from "@/lib/panel-api";
import { EditForm, StatusLine } from "../../_components/edit-form";
import { Field, FormNotices } from "../../_components/form";
import { Breadcrumbs, LoadFailure } from "../../_components/panel-page";
import { RevisionHistory } from "../../_components/revision-history";
import { limits } from "../../_lib/fields";
import { personNotices, readNotices } from "../../_lib/notices";
import { savePersonAction, savePersonAndPublishAction } from "../actions";

/** El título de la pestaña lleva el nombre, para distinguir varias abiertas a la vez. */
export async function generateMetadata({ params }: PageProps<"/panel/personas/[id]">): Promise<Metadata> {
  await connection();
  const result = await loadPerson((await params).id);
  return {
    title: result.kind === "ok" ? `${result.data.fullName} · Persona · Panel · Archivo Munin` : "Persona · Panel · Archivo Munin",
  };
}

// Lo que se edita se lee siempre de la API, sin caché, y la página espera a tenerlo (D-24).
export const instant = false;

/** En algo publicado, el nombre solo se corrige: los cambios de nombre aún no tienen historial (D-24). */
const nameCorrectionHint =
  "Para corregirlo tal como figura en la fuente. Un cambio de nombre aún no se registra como tal: el nombre nuevo se vería también en las citas y pertenencias anteriores.";

const crumbs = [
  { href: "/panel", label: "Panel" },
  { href: "/panel/personas", label: "Personas" },
];

/**
 * El id de la URL: un número entero positivo; lo demás no se pide a la API. Con `cache`, la página
 * y su título hacen una sola petición por visita.
 */
const loadPerson = cache((id: string): Promise<PanelResult<PanelPerson>> =>
  /^[1-9][0-9]{0,9}$/.test(id) && Number(id) <= 2147483647
    ? getPanelPerson(Number(id))
    : Promise.resolve({ kind: "not-found" }),
);

export default async function PanelPersonPage({ params, searchParams }: PageProps<"/panel/personas/[id]">) {
  await connection();
  const [{ id }, query] = await Promise.all([params, searchParams]);
  const result = await loadPerson(id);

  if (result.kind !== "ok") {
    return (
      <main className={shell.page}>
        <header className={shell.header}>
          <Breadcrumbs items={crumbs} />
          <h1>Persona</h1>
        </header>
        <LoadFailure
          result={result}
          notFound={{ text: "No hay ninguna persona con ese número.", back: { href: "/panel/personas", label: "Ver las personas" } }}
        />
      </main>
    );
  }

  const person = result.data;
  const notices = readNotices(query, personNotices, `persona-${person.id}`);

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <Breadcrumbs items={crumbs} />
        <h1>{person.fullName}</h1>
        <StatusLine status={person.status} publicUrl={`/politicos/${person.slug}`} record="person" />
        {person.isDemo && (
          <p className={shell.notice} role="note">
            Persona de demostración: es ficticia, y la próxima carga de la demo deshará los cambios que se guarden aquí y borrará su historial.
          </p>
        )}
      </header>

      <FormNotices notices={notices} />

      <EditForm
        record={person}
        label={`Datos de ${person.fullName}`}
        publicPath="/politicos"
        sourceLegend="Fuente del nombre"
        sourceHint="La ficha oficial de su cargo en la institución o el BOE. Para publicar hacen falta la URL, el título y la fecha de consulta."
        publishHint="Publicar lo pone en la web. Hace falta la fuente y, si tiene un cargo importado del Congreso, que conste la comprobación de su ficha en congreso.es."
        saveAction={savePersonAction}
        publishAction={savePersonAndPublishAction}
        notices={notices}
      >
        <Field
          name="nombre"
          label="Nombre completo"
          hint={person.status === "published" ? nameCorrectionHint : undefined}
          required
          maxLength={limits.personName}
          autoComplete="off"
          defaultValue={person.fullName}
          notices={notices}
        />
      </EditForm>

      <RevisionHistory revisions={person.revisions} record="person" idPrefix={notices.idPrefix} />
    </main>
  );
}

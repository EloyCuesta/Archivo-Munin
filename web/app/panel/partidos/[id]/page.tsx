import type { Metadata } from "next";
import { connection } from "next/server";
import { cache } from "react";
import shell from "@/app/_components/public-page.module.css";
import { getPanelParty, type PanelResult, type PanelParty } from "@/lib/panel-api";
import { EditForm, StatusLine } from "../../_components/edit-form";
import { Field, FormNotices } from "../../_components/form";
import { Breadcrumbs, LoadFailure } from "../../_components/panel-page";
import { RevisionHistory } from "../../_components/revision-history";
import { limits } from "../../_lib/fields";
import { partyNotices, readNotices } from "../../_lib/notices";
import { savePartyAction, savePartyAndPublishAction } from "../actions";

/** El título de la pestaña lleva el nombre, para distinguir varias abiertas a la vez. */
export async function generateMetadata({ params }: PageProps<"/panel/partidos/[id]">): Promise<Metadata> {
  await connection();
  const result = await loadParty((await params).id);
  return {
    title: result.kind === "ok" ? `${result.data.name} · Partido · Panel · Archivo Munin` : "Partido · Panel · Archivo Munin",
  };
}

// Lo que se edita se lee siempre de la API, sin caché, y la página espera a tenerlo (D-24).
export const instant = false;

/** En algo publicado, el nombre solo se corrige: los cambios de denominación aún no tienen historial (D-24). */
const nameCorrectionHint =
  "Para corregirlo tal como figura en la fuente. Un cambio de denominación aún no se registra como tal: el nombre nuevo se vería también en las citas y pertenencias anteriores.";

const crumbs = [
  { href: "/panel", label: "Panel" },
  { href: "/panel/partidos", label: "Partidos" },
];

/**
 * El id de la URL: un número entero positivo; lo demás no se pide a la API. Con `cache`, la página
 * y su título hacen una sola petición por visita.
 */
const loadParty = cache((id: string): Promise<PanelResult<PanelParty>> =>
  /^[1-9][0-9]{0,9}$/.test(id) && Number(id) <= 2147483647
    ? getPanelParty(Number(id))
    : Promise.resolve({ kind: "not-found" }),
);

export default async function PanelPartyPage({ params, searchParams }: PageProps<"/panel/partidos/[id]">) {
  await connection();
  const [{ id }, query] = await Promise.all([params, searchParams]);
  const result = await loadParty(id);

  if (result.kind !== "ok") {
    return (
      <main className={shell.page}>
        <header className={shell.header}>
          <Breadcrumbs items={crumbs} />
          <h1>Partido</h1>
        </header>
        <LoadFailure
          result={result}
          notFound={{ text: "No hay ningún partido con ese número.", back: { href: "/panel/partidos", label: "Ver los partidos" } }}
        />
      </main>
    );
  }

  const party = result.data;
  const notices = readNotices(query, partyNotices, `partido-${party.id}`);

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <Breadcrumbs items={crumbs} />
        <h1>{party.name}</h1>
        <StatusLine status={party.status} publicUrl={`/partidos/${party.slug}`} record="party" />
        {party.isDemo && (
          <p className={shell.notice} role="note">
            Partido de demostración: es ficticio, y la próxima carga de la demo deshará los cambios que se guarden aquí y borrará su historial.
          </p>
        )}
      </header>

      <FormNotices notices={notices} />

      <EditForm
        record={party}
        label={`Datos de ${party.name}`}
        publicPath="/partidos"
        sourceLegend="Fuente del nombre y las siglas"
        sourceHint="El Registro de Partidos Políticos del Ministerio del Interior o el BOE. Para publicar hacen falta la URL, el título y la fecha de consulta."
        saveAction={savePartyAction}
        publishAction={savePartyAndPublishAction}
        notices={notices}
      >
        <Field
          name="nombre"
          label="Nombre"
          hint={party.status === "published" ? nameCorrectionHint : undefined}
          required
          maxLength={limits.partyName}
          defaultValue={party.name}
          notices={notices}
        />
        <Field
          name="siglas"
          label="Siglas (opcional)"
          maxLength={limits.shortName}
          autoCapitalize="characters"
          defaultValue={party.shortName ?? ""}
          notices={notices}
        />
      </EditForm>

      <RevisionHistory revisions={party.revisions} record="party" idPrefix={notices.idPrefix} />
    </main>
  );
}

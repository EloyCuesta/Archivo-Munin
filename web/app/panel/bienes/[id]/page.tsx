import type { Metadata } from "next";
import Link from "next/link";
import { connection } from "next/server";
import { AssetDeclarationItem } from "@/app/_components/asset-declaration";
import shell from "@/app/_components/public-page.module.css";
import { formatDate } from "@/lib/format";
import { getPanelAssetDeclaration, type PanelAssetDeclaration } from "@/lib/panel-api";
import { FormNotices, TextAreaField } from "../../_components/form";
import { Breadcrumbs, LoadFailure } from "../../_components/panel-page";
import { RevisionHistory } from "../../_components/revision-history";
import { limits, revisionFieldNames } from "../../_lib/fields";
import { assetDeclarationNotices, readNotices, type PageNotices } from "../../_lib/notices";
import styles from "../../panel.module.css";
import { publishAssetDeclarationAction, retireAssetDeclarationAction } from "../actions";

export const metadata: Metadata = {
  title: "Declaración de bienes · Panel · Archivo Munin",
};

// Como el resto del panel: sin caché, y la página espera a tener los datos (D-23).
export const instant = false;

const crumbs = [
  { href: "/panel", label: "Panel" },
  { href: "/panel/bienes", label: "Bienes declarados" },
];

/** El estado escrito y qué significa para la web (docs/diseno.md, «Estado de un registro»). */
function statusText(declaration: PanelAssetDeclaration): string {
  switch (declaration.status) {
    case "draft":
      return "Estado: borrador. No se ve en la web hasta que se publique.";
    case "published":
      return declaration.person.status === "draft"
        ? "Estado: publicada, pero no se ve en la web: la persona está en borrador."
        : "Estado: publicada. Se ve en la ficha de la persona.";
    case "retired":
      return "Estado: retirada. No se ve en la web y no se vuelve a publicar.";
  }
}

export default async function PanelAssetDeclarationPage({ params, searchParams }: PageProps<"/panel/bienes/[id]">) {
  await connection();
  const [{ id }, query] = await Promise.all([params, searchParams]);
  const number = /^[1-9][0-9]{0,9}$/.test(id) ? Number(id) : null;
  const result = number === null ? { kind: "not-found" as const } : await getPanelAssetDeclaration(number);

  if (result.kind !== "ok") {
    return (
      <main className={shell.page}>
        <header className={shell.header}>
          <Breadcrumbs items={crumbs} />
          <h1>Declaración de bienes</h1>
        </header>
        <LoadFailure
          result={result}
          notFound={{
            text: "No hay ninguna declaración de bienes con ese número.",
            back: { href: "/panel/bienes", label: "Ver las declaraciones" },
          }}
        />
      </main>
    );
  }

  const declaration = result.data;
  const notices = readNotices(query, assetDeclarationNotices, `bienes-${declaration.id}`);

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <Breadcrumbs items={crumbs} />
        <h1>
          {declaration.person.fullName}: declaración del {formatDate(declaration.declaredOn)} (n.º {declaration.id})
        </h1>
        <p className={shell.lead}>
          {statusText(declaration)} Versión {declaration.version}.
        </p>
        {declaration.isDemo && (
          <p className={shell.notice} role="note">
            Declaración de demostración: es ficticia, y la próxima carga de la demo deshará los cambios que se hagan
            aquí y borrará su historial. Su fuente es de demostración, así que no se puede publicar desde el panel.
          </p>
        )}
      </header>

      <FormNotices notices={notices} />

      <section className={styles.panelSection} aria-labelledby={`${notices.idPrefix}-contenido`}>
        <h2 id={`${notices.idPrefix}-contenido`}>Lo que se ve en la web</h2>
        <p className={shell.sectionIntro}>
          Así aparece en la ficha de{" "}
          {declaration.person.status === "published" ? (
            // Sin precarga: generaría la ficha con lo que hay antes de publicar y podría guardarse
            // después de que la publicación invalide la caché.
            <Link href={`/politicos/${declaration.person.slug}`} prefetch={false}>
              {declaration.person.fullName}
            </Link>
          ) : (
            `${declaration.person.fullName} (en borrador)`
          )}
          . Compara cada partida con el documento oficial antes de publicarla: la referencia dice dónde está.
        </p>
        <AssetDeclarationItem
          declaration={{ ...declaration, source: { ...declaration.source, lastUpdatedOn: null } }}
          rectify={false}
        />
      </section>

      {declaration.status === "draft" && <PublishSection declaration={declaration} notices={notices} />}
      {declaration.status !== "retired" && <RetireSection declaration={declaration} notices={notices} />}

      <RevisionHistory revisions={declaration.revisions} record="assetDeclaration" idPrefix={notices.idPrefix} />
    </main>
  );
}

function PublishSection({ declaration, notices }: { declaration: PanelAssetDeclaration; notices: PageNotices }) {
  const headingId = `${notices.idPrefix}-publicar`;
  const hintId = `${notices.idPrefix}-publicar-ayuda`;
  return (
    <section className={styles.panelSection} aria-labelledby={headingId}>
      <h2 id={headingId}>Publicar la declaración</h2>
      <form key={declaration.version} action={publishAssetDeclarationAction} className={`${styles.form} ${styles.wide}`} aria-labelledby={headingId}>
        <input type="hidden" name="id" value={declaration.id} />
        <input type="hidden" name={revisionFieldNames.version} value={declaration.version} />
        <div className={styles.actions}>
          <button type="submit" className={shell.button} aria-describedby={hintId}>
            Publicar
          </button>
          <span id={hintId} className={styles.hint}>
            La pone en la ficha de la persona, si está publicada. Queda en el historial con tu cuenta.
          </span>
        </div>
      </form>
    </section>
  );
}

/** «Retirar», en su propio formulario: el motivo es obligatorio y no tiene vuelta atrás. */
function RetireSection({ declaration, notices }: { declaration: PanelAssetDeclaration; notices: PageNotices }) {
  const headingId = `${notices.idPrefix}-retirar`;
  return (
    <section className={styles.panelSection} aria-labelledby={headingId}>
      <h2 id={headingId}>Retirar la declaración</h2>
      <p className={shell.sectionIntro}>
        Deja de verse en la web y no se puede deshacer: se queda aquí, retirada, con su historial. Si una partida no
        coincide con el documento, retírala y vuelve a cargar el lote corregido.
      </p>
      <form key={declaration.version} action={retireAssetDeclarationAction} className={`${styles.form} ${styles.wide}`} aria-labelledby={headingId}>
        <input type="hidden" name="id" value={declaration.id} />
        <input type="hidden" name={revisionFieldNames.version} value={declaration.version} />
        <TextAreaField
          name={revisionFieldNames.retireReason}
          label="Motivo de la retirada"
          rows={3}
          required
          maxLength={limits.reason}
          notices={notices}
        />
        <div className={styles.actions}>
          <button type="submit" className={shell.button}>
            Retirar
          </button>
        </div>
      </form>
    </section>
  );
}

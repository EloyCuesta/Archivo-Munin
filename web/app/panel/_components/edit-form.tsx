import Link from "next/link";
import type { ReactNode } from "react";
import shell from "@/app/_components/public-page.module.css";
import type { PanelSource, PanelStatus } from "@/lib/panel-api";
import { limits, revisionFieldNames, slugPattern } from "../_lib/fields";
import type { PageNotices } from "../_lib/notices";
import styles from "../panel.module.css";
import { Field, SourceFieldset, TextAreaField } from "./form";

type EditableRecord = {
  id: number;
  slug: string;
  status: PanelStatus;
  updatedAt: string;
  source: PanelSource | null;
  reference: string | null;
};

type Action = (formData: FormData) => Promise<void>;

/**
 * El formulario de edición de un partido o una persona (D-24): los campos propios (`children`),
 * el enlace, la fuente del nombre y los botones. En un borrador, «Guardar borrador» y «Guardar y
 * publicar»; en un registro publicado, «Guardar corrección», que exige el motivo y se ve en la web
 * al guardarla. Lleva oculta la versión que leyó: si otra petición cambia el registro mientras
 * tanto, la API no guarda nada (D-25).
 */
export function EditForm({
  record,
  label,
  publicPath,
  sourceLegend,
  sourceHint,
  publishHint = "Publicar lo pone en la web, y hace falta la fuente.",
  saveAction,
  publishAction,
  notices,
  children,
}: {
  record: EditableRecord;
  /** El nombre accesible del formulario. */
  label: string;
  /** Dónde está su ficha pública: «/partidos» o «/politicos». */
  publicPath: string;
  sourceLegend: string;
  sourceHint: string;
  /** Qué hace falta para publicar, junto a los botones de un borrador. */
  publishHint?: string;
  saveAction: Action;
  publishAction: Action;
  notices: PageNotices;
  children: ReactNode;
}) {
  const published = record.status === "published";
  const publicUrl = `${publicPath}/${record.slug}`;
  const actionsHintId = `${notices.idPrefix}-botones-ayuda`;

  return (
    // La clave cambia con cada guardado: el formulario se vuelve a crear con lo que hay en la
    // base, también cuando se navega con JavaScript.
    <form key={record.updatedAt} action={saveAction} className={`${styles.form} ${styles.wide}`} aria-label={label}>
      <input type="hidden" name="id" value={record.id} />
      <input type="hidden" name={revisionFieldNames.version} value={record.updatedAt} />
      {children}

      {published ? (
        <div className={styles.field}>
          <span className={styles.fieldLabel}>Enlace</span>
          <p className={styles.fixedValue}>{publicUrl}</p>
          <p className={styles.hint}>Queda fijo desde que se publicó: así siguen funcionando los enlaces que ya circulan.</p>
        </div>
      ) : (
        <Field
          name="enlace"
          label="Enlace"
          hint={`La dirección de su ficha: ${publicPath}/…, con minúsculas sin tildes, cifras y guiones. Se puede cambiar mientras sea un borrador; al publicarlo, queda fijo.`}
          required
          pattern={slugPattern}
          maxLength={limits.slug}
          autoCapitalize="none"
          autoComplete="off"
          spellCheck={false}
          defaultValue={record.slug}
          notices={notices}
        />
      )}

      <SourceFieldset
        legend={sourceLegend}
        hint={sourceHint}
        source={record.source}
        reference={record.reference}
        required={published}
        notices={notices}
      />

      {published ? (
        <>
          <TextAreaField
            name={revisionFieldNames.reason}
            label="Motivo de la corrección"
            hint={`Qué se corrige y por qué, en un párrafo de hasta ${limits.reason} caracteres y sin datos personales de terceros. Si has vuelto a abrir la fuente, actualiza también su fecha de consulta. Queda en el historial del panel; no se ve en la web.`}
            required
            rows={3}
            maxLength={limits.reason}
            notices={notices}
          />
          <div className={styles.actions}>
            <button type="submit" className={shell.button} aria-describedby={actionsHintId}>
              Guardar corrección
            </button>
            <span id={actionsHintId} className={styles.hint}>
              La corrección se ve en la web al guardarla.
            </span>
          </div>
        </>
      ) : (
        <div className={styles.actions}>
          {/* El primero es el que envía Intro: guardar sin publicar. */}
          <button type="submit" className={shell.button}>
            Guardar borrador
          </button>
          <button type="submit" formAction={publishAction} className={shell.button} aria-describedby={actionsHintId}>
            Guardar y publicar
          </button>
          <span id={actionsHintId} className={styles.hint}>
            {publishHint}
          </span>
        </div>
      )}
    </form>
  );
}

/**
 * Bajo el título: el estado y qué significa, con el enlace a la ficha si está publicado. Concuerda
 * con el registro, como el historial: «publicado» un partido, «publicada» una persona.
 */
export function StatusLine({
  status,
  publicUrl,
  record,
}: {
  status: PanelStatus;
  publicUrl: string;
  record: "party" | "person";
}) {
  return status === "published" ? (
    <p className={shell.lead}>
      Estado: {record === "person" ? "publicada" : "publicado"}. Se ve en la web:{" "}
      {/* Sin precarga, como en las citas y los bienes (D-42). */}
      <Link href={publicUrl} prefetch={false}>
        ver su ficha
      </Link>
      .
    </p>
  ) : (
    <p className={shell.lead}>Estado: borrador. No se ve en la web hasta que se publique.</p>
  );
}

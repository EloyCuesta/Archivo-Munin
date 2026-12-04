import type { InputHTMLAttributes, ReactNode } from "react";
import shell from "@/app/_components/public-page.module.css";
import type { PanelSource } from "@/lib/panel-api";
import { limits, sourceFieldNames, urlPattern } from "../_lib/fields";
import type { PageNotices } from "../_lib/notices";
import styles from "../panel.module.css";
import { RevealFocus } from "./reveal-focus";

// Las piezas de los formularios de partidos y personas del panel (D-22).

/** Id del aviso de la página, al que remiten los campos con un problema. */
function noticeId(notices: PageNotices): string {
  return `${notices.idPrefix}-aviso`;
}

/**
 * El aviso que deja una acción en la URL. Llega tras una redirección y Next.js vuelve a crear
 * la página, así que va con role="alert", que se anuncia al aparecer, también cuando todo ha
 * ido bien (web/AGENTS.md, «Trampas»).
 */
export function FormNotices({ notices }: { notices: PageNotices }) {
  if (notices.errors.length > 0) {
    return (
      <div id={noticeId(notices)} role="alert" className={`${styles.status} ${shell.error}`}>
        {notices.focusField && <RevealFocus />}
        {notices.rejected &&
          (notices.creating ? (
            <p className={styles.noticeLead}>
              No se ha creado el borrador. Vuelve a escribir los datos teniendo en cuenta esto:
            </p>
          ) : (
            <p className={styles.noticeLead}>
              No se ha guardado nada: el formulario muestra lo que ya estaba guardado. Vuelve a escribir los cambios
              teniendo en cuenta esto:
            </p>
          ))}
        {notices.errors.length === 1 ? (
          <p>{notices.errors[0]}</p>
        ) : (
          <ul>
            {notices.errors.map((text) => (
              <li key={text}>{text}</li>
            ))}
          </ul>
        )}
      </div>
    );
  }
  if (notices.saved) {
    return (
      <p id={noticeId(notices)} role="alert" className={`${styles.status} ${styles.saved}`}>
        {notices.saved.text}
      </p>
    );
  }
  return null;
}

type FieldProps = {
  /** El nombre del campo, que es también su código de error; su id lleva delante el prefijo del formulario. */
  name: string;
  label: string;
  hint?: ReactNode;
  notices: PageNotices;
} & Omit<InputHTMLAttributes<HTMLInputElement>, "name" | "id">;

/**
 * Un campo con su etiqueta y su ayuda. Si tiene un problema, lo repite debajo, en el color de
 * error y enlazado con `aria-describedby`: así se ve junto al campo, aunque el aviso de arriba
 * quede fuera de la pantalla. Si la API lo ha rechazado, además lleva `aria-invalid`.
 */
export function Field({ name, label, hint, notices, ...input }: FieldProps) {
  const id = `${notices.idPrefix}-${name}`;
  const invalid = notices.invalidFields.has(name);
  const error = notices.fieldErrors.get(name);
  const hintId = `${id}-ayuda`;
  const errorId = `${id}-error`;
  const describedBy = [hint ? hintId : null, error ? errorId : null].filter((id) => id !== null).join(" ");

  return (
    <div className={styles.field}>
      <label htmlFor={id}>{label}</label>
      {hint && (
        <p id={hintId} className={styles.hint}>
          {hint}
        </p>
      )}
      <input
        id={id}
        name={name}
        aria-invalid={invalid || undefined}
        aria-describedby={describedBy || undefined}
        // Tras un aviso, el foco va al primer campo que hay que revisar.
        autoFocus={notices.focusField === name}
        {...input}
      />
      {error && (
        <p id={errorId} className={styles.fieldError}>
          {error}
        </p>
      )}
    </div>
  );
}

/** La fecha de hoy en la España peninsular, AAAA-MM-DD: el máximo de los campos de fecha. */
export function madridToday(): string {
  return new Intl.DateTimeFormat("en-CA", { timeZone: "Europe/Madrid" }).format(new Date());
}

/**
 * Los campos de la fuente que acredita el nombre, y su referencia. En un registro publicado son
 * obligatorios: no se puede quitar la fuente. En un borrador, si se rellena alguno, la API pide
 * la URL, el título y la fecha de consulta.
 */
export function SourceFieldset({
  legend,
  hint,
  source,
  reference,
  required,
  notices,
}: {
  legend: string;
  hint: ReactNode;
  source: PanelSource | null;
  reference: string | null;
  required: boolean;
  notices: PageNotices;
}) {
  const today = madridToday();
  const hintId = `${notices.idPrefix}-fuente-ayuda`;
  return (
    <fieldset className={styles.fieldset} aria-describedby={hintId}>
      <legend>{legend}</legend>
      <p id={hintId} className={styles.hint}>
        {hint}
      </p>
      <Field
        name={sourceFieldNames.url}
        label="URL"
        type="url"
        inputMode="url"
        // El navegador frena antes de enviar lo que la API no acepta (ftp://, javascript:…).
        pattern={urlPattern}
        autoComplete="off"
        spellCheck={false}
        maxLength={limits.url}
        required={required}
        defaultValue={source?.url ?? ""}
        notices={notices}
      />
      <Field
        name={sourceFieldNames.title}
        label="Título"
        hint="Como figura en la fuente."
        maxLength={limits.title}
        required={required}
        defaultValue={source?.title ?? ""}
        notices={notices}
      />
      <Field
        name={sourceFieldNames.publisher}
        label="Quién la publica (opcional)"
        hint="El organismo: «Ministerio del Interior», «Congreso de los Diputados»."
        maxLength={limits.publisher}
        defaultValue={source?.publisher ?? ""}
        notices={notices}
      />
      <Field
        name={sourceFieldNames.publishedOn}
        label="Fecha del documento (opcional)"
        type="date"
        min="1900-01-01"
        max={today}
        defaultValue={source?.publishedOn ?? ""}
        notices={notices}
      />
      <Field
        name={sourceFieldNames.accessedOn}
        label="Fecha de consulta"
        hint="El día en que comprobaste el dato en la fuente."
        type="date"
        min="1900-01-01"
        max={today}
        required={required}
        defaultValue={source?.accessedOn ?? ""}
        notices={notices}
      />
      <Field
        name={sourceFieldNames.reference}
        label="Referencia (opcional)"
        hint="Dónde está el dato dentro de la fuente: número de inscripción, página o sección. Nunca un número de documento de identidad."
        maxLength={limits.reference}
        defaultValue={reference ?? ""}
        notices={notices}
      />
    </fieldset>
  );
}

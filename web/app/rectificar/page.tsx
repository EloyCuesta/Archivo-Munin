import type { Metadata } from "next";
import Link from "next/link";
import { connection } from "next/server";
import type { ReactNode } from "react";
import { ApiUnavailable } from "@/app/_components/api-unavailable";
import shell from "@/app/_components/public-page.module.css";
import { DateText } from "@/app/_components/source";
import { RevealFocus } from "@/app/panel/_components/reveal-focus";
import { getRectificationTarget, kindOfType, type RectificationTarget } from "@/lib/rectifications";
import { submitRectificationAction } from "./actions";
import { rectificationFields, rectificationLimits } from "./fields";
import styles from "./rectificar.module.css";

export const metadata: Metadata = {
  title: "Solicitar una rectificación · Archivo Munin",
  robots: { index: false },
};

// Depende de la URL y del estado del dato en cada visita, sin caché: un dato retirado deja de
// admitir solicitudes en ese momento. La página espera a tenerlo, así llega entera sin JavaScript.
export const instant = false;

type Params = Record<string, string | string[] | undefined>;

function first(value: string | string[] | undefined): string {
  return ((Array.isArray(value) ? value[0] : value) ?? "").trim();
}

type ErrorNotice = { text: string; field?: string };

/**
 * Los avisos que deja la acción en la URL, en el orden del formulario. Un `Map`: con un objeto,
 * `?error=constructor` encontraría una propiedad heredada (web/AGENTS.md, «Trampas»).
 */
const errorNotices = new Map<string, ErrorNotice>([
  ["dato", { text: "No se sabe a qué dato se refiere la solicitud. Vuelve a abrirla desde el enlace del dato." }],
  [
    rectificationFields.reason,
    {
      text: `Explica qué está mal en el dato y por qué, en un texto de hasta ${rectificationLimits.reason} caracteres y sin caracteres invisibles.`,
      field: rectificationFields.reason,
    },
  ],
  [
    rectificationFields.evidence,
    {
      text: "Revisa la URL de la evidencia: una dirección completa que empiece por https:// o http://, sin espacios. Puedes dejarla vacía.",
      field: rectificationFields.evidence,
    },
  ],
  [
    rectificationFields.contact,
    {
      text: `Revisa el contacto: una línea de hasta ${rectificationLimits.contact} caracteres, sin caracteres invisibles. Puedes dejarlo vacío.`,
      field: rectificationFields.contact,
    },
  ],
  ["no-visible", { text: "Ese dato ya no está publicado: puede que se haya corregido o retirado mientras tanto." }],
  ["grande", { text: "La solicitud es demasiado larga. Resume el motivo." }],
  [
    "frecuencia",
    { text: "Se han recibido demasiadas solicitudes en poco tiempo. Inténtalo de nuevo dentro de una hora." },
  ],
  ["api", { text: "El archivo no responde, así que la solicitud no se ha enviado. Inténtalo de nuevo en unos minutos." }],
  ["datos", { text: "Hay algún dato que no vale. Revisa el formulario." }],
]);

const fieldOrder = [rectificationFields.reason, rectificationFields.evidence, rectificationFields.contact];

export default async function RectificationPage({ searchParams }: PageProps<"/rectificar">) {
  await connection();
  const params: Params = await searchParams;
  const type = first(params.tipo);
  const ref = first(params.ref);
  const kind = kindOfType(type);

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <h1>Solicitar una rectificación</h1>
        <p className={shell.lead}>
          Si un dato publicado no coincide con su fuente, o la fuente ha cambiado, cuéntanos qué está mal. El equipo
          editorial lo revisa y, si tiene razón, corrige o retira el dato.
        </p>
      </header>
      {kind === null || ref === "" ? (
        <p>
          Abre el formulario desde el enlace «Solicitar rectificación» que acompaña a cada dato, en su ficha o en la{" "}
          <Link href="/buscar">búsqueda</Link>.
        </p>
      ) : (
        <Body outcome={await getRectificationTarget(kind, ref)} type={type} params={params} />
      )}
    </main>
  );
}

function Body({
  outcome,
  type,
  params,
}: {
  outcome: Awaited<ReturnType<typeof getRectificationTarget>>;
  type: string;
  params: Params;
}) {
  if (outcome.kind === "unavailable") {
    return <ApiUnavailable />;
  }
  if (outcome.kind === "not-found") {
    return (
      <p className={shell.empty}>
        Ese dato no está publicado o no existe: puede que ya se haya corregido o retirado. Si crees que hay un error,
        vuelve a la ficha y abre el enlace del dato que quieres rectificar.
      </p>
    );
  }

  const { target } = outcome;
  if (first(params.enviada) === "1") {
    return (
      <>
        <TargetSummary target={target} />
        <div role="alert" className={styles.received}>
          <p>
            <strong>Solicitud recibida.</strong> El equipo editorial la revisará. Ni tu solicitud ni tu contacto se
            publican. Si se acepta, el dato se corregirá o se retirará de la web.
          </p>
          <p>No hay seguimiento público de la solicitud ni avisos por correo.</p>
        </div>
        <p>
          <SubjectLink target={target}>Volver a la ficha</SubjectLink>
        </p>
      </>
    );
  }

  const codes = first(params.error).split(",");
  const errors = [...errorNotices].filter(([code]) => codes.includes(code)).map(([, notice]) => notice);
  const fieldErrors = new Map(errors.filter((e) => e.field).map((e) => [e.field!, e.text]));
  const focus = fieldOrder.find((field) => fieldErrors.has(field));

  return (
    <>
      <TargetSummary target={target} />
      {errors.length > 0 && (
        <div id="rectificar-aviso" role="alert" className={`${styles.status} ${shell.error}`}>
          {focus && <RevealFocus />}
          <p>No se ha enviado la solicitud. Vuelve a escribirla teniendo en cuenta esto:</p>
          <ul>
            {errors.map((e) => (
              <li key={e.text}>{e.text}</li>
            ))}
          </ul>
        </div>
      )}
      <form action={submitRectificationAction} className={styles.form} aria-labelledby="rectificar-formulario">
        <h2 id="rectificar-formulario">Tu solicitud</h2>
        <input type="hidden" name={rectificationFields.type} value={type} />
        <input type="hidden" name={rectificationFields.ref} value={target.ref} />
        <FormField
          name={rectificationFields.reason}
          label="Qué está mal y por qué"
          hint="Di qué parte del dato no coincide con la fuente y qué debería decir."
          error={fieldErrors.get(rectificationFields.reason)}
          focus={focus}
        >
          {(control) => <textarea {...control} rows={6} required maxLength={rectificationLimits.reason} />}
        </FormField>
        <FormField
          name={rectificationFields.evidence}
          label="URL de la evidencia (opcional)"
          hint="Un documento público que lo acredite: un diario de sesiones, un boletín oficial, una nota de la institución."
          error={fieldErrors.get(rectificationFields.evidence)}
          focus={focus}
        >
          {(control) => (
            <input {...control} type="url" inputMode="url" maxLength={rectificationLimits.url} placeholder="https://" />
          )}
        </FormField>
        <FormField
          name={rectificationFields.contact}
          label="Contacto (opcional)"
          hint="Un correo o un teléfono por si el equipo editorial necesita preguntarte algo. Solo lo ve el equipo editorial, nunca se publica y se borra al resolver la solicitud."
          error={fieldErrors.get(rectificationFields.contact)}
          focus={focus}
        >
          {(control) => <input {...control} type="text" autoComplete="email" maxLength={rectificationLimits.contact} />}
        </FormField>
        {/* El campo trampa (D-43): fuera de la vista y del orden del teclado. Una persona lo deja
            vacío; un programa que rellena todo lo envía, y la API descarta el envío. */}
        <div hidden>
          <label htmlFor="rectificar-web">No rellenes este campo</label>
          <input id="rectificar-web" name={rectificationFields.trap} type="text" tabIndex={-1} autoComplete="off" />
        </div>
        <p className={styles.hint}>
          Lo que escribes no se publica: se guarda en privado para revisar la solicitud.
        </p>
        <div>
          <button type="submit" className={shell.button}>
            Enviar la solicitud
          </button>
        </div>
      </form>
    </>
  );
}

type Control = {
  id: string;
  name: string;
  "aria-describedby": string;
  "aria-invalid"?: true;
  autoFocus: boolean;
};

/** La etiqueta, la ayuda, el control y, si tiene un problema, su motivo debajo. */
function FormField({
  name,
  label,
  hint,
  error,
  focus,
  children,
}: {
  name: string;
  label: string;
  hint: string;
  error: string | undefined;
  focus: string | undefined;
  children: (control: Control) => ReactNode;
}) {
  const id = `rectificar-${name}`;
  return (
    <div className={styles.field}>
      <label htmlFor={id}>{label}</label>
      <p id={`${id}-ayuda`} className={styles.hint}>
        {hint}
      </p>
      {children({
        id,
        name,
        "aria-describedby": error ? `${id}-ayuda ${id}-error` : `${id}-ayuda`,
        "aria-invalid": error ? true : undefined,
        autoFocus: focus === name,
      })}
      {error && (
        <p id={`${id}-error`} className={styles.fieldError}>
          {error}
        </p>
      )}
    </div>
  );
}

/** El enlace a la ficha de quien es el dato: una persona, un partido o la ficha de baremos de una institución. */
function SubjectLink({ target, children }: { target: RectificationTarget; children: ReactNode }) {
  const { subject } = target;
  const href =
    subject.kind === "person"
      ? `/politicos/${subject.slug}`
      : subject.kind === "party"
        ? `/partidos/${subject.slug}`
        : `/instituciones/${subject.slug}/retribuciones`;
  return <Link href={href}>{children}</Link>;
}

/** Qué dato es, en palabras: lo que la persona reconoce en la ficha. */
function TargetSummary({ target }: { target: RectificationTarget }) {
  const subject = <SubjectLink target={target}>{target.subject.name}</SubjectLink>;
  const date = target.date ? <DateText date={target.date} /> : null;
  let description: ReactNode;
  switch (target.kind) {
    case "statement":
      description = <>Cita de {subject} del {date}</>;
      break;
    case "policy":
      description = <>Posición de {subject} sobre «{target.name}»</>;
      break;
    case "economic-concept":
      description = <>Importe «{target.name}» de {subject}</>;
      break;
    case "asset-declaration":
      description = <>Declaración de bienes de {subject} del {date}</>;
      break;
    case "person":
    case "party":
      description = <>Ficha de {subject}</>;
      break;
  }

  return (
    <section aria-labelledby="rectificar-dato" className={styles.target}>
      <h2 id="rectificar-dato">El dato</h2>
      <p>{description}</p>
      {target.excerpt && (
        <blockquote className={styles.excerpt}>
          <p>{target.excerpt}</p>
        </blockquote>
      )}
      {target.isDemo && (
        <p className={shell.notice} role="note">
          Es un dato de demostración, ficticio. La solicitud se guarda igual, pero la próxima carga de la demo la
          borrará.
        </p>
      )}
    </section>
  );
}

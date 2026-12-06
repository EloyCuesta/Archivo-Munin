import Link from "next/link";
import type { PanelPersonSummary } from "@/lib/panel-api";
import { limits, statementFieldNames } from "../_lib/fields";
import type { PageNotices } from "../_lib/notices";
import { Field, madridToday, SelectField, TextAreaField } from "./form";

// Los campos propios de una cita (D-25), iguales en el alta y en su página: quién la dijo, el
// texto y la fecha. La fuente es la de `SourceFieldset`.

/**
 * Las personas a las que se puede atribuir una cita: todas, publicadas o en borrador, salvo las de
 * la demo, que solo tienen las citas que carga `cargar-demo` (D-25). La API lo comprueba también.
 */
export function quotablePeople(people: PanelPersonSummary[]): PanelPersonSummary[] {
  return people.filter((person) => !person.isDemo);
}

/** Un nombre sin tildes ni mayúsculas, para saber si dos personas se llaman igual. */
function nameKey(fullName: string): string {
  return fullName.normalize("NFD").replace(/\p{M}/gu, "").toLocaleLowerCase("es");
}

/**
 * Cómo sale una persona en la lista: su nombre, si está en borrador y, solo si otra se llama
 * igual, el enlace que las distingue. Corta, para que quepa en la lista cerrada de un móvil.
 */
function personOption(person: PanelPersonSummary, sharedNames: ReadonlySet<string>): string {
  const draft = person.status === "draft" ? " · en borrador" : "";
  const slug = sharedNames.has(nameKey(person.fullName)) ? ` · ${person.slug}` : "";
  return `${person.fullName}${draft}${slug}`;
}

/** Los nombres que llevan dos personas o más de la lista. */
function sharedNamesOf(people: PanelPersonSummary[]): ReadonlySet<string> {
  const seen = new Set<string>();
  const shared = new Set<string>();
  for (const person of people) {
    const key = nameKey(person.fullName);
    (seen.has(key) ? shared : seen).add(key);
  }
  return shared;
}

/** Quién dijo la cita: una lista nativa con las personas a las que se puede atribuir (D-22 y D-25). */
export function PersonSelect({
  people,
  selectedId,
  notices,
}: {
  people: PanelPersonSummary[];
  selectedId: number | null;
  notices: PageNotices;
}) {
  const options = quotablePeople(people);
  const sharedNames = sharedNamesOf(options);
  return (
    <SelectField
      name={statementFieldNames.person}
      label="Quién la dijo"
      hint={
        <>
          Si dos personas se llaman igual, detrás del nombre va su enlace, que las distingue. La cita de una persona en
          borrador no se ve en la web hasta que se publique la persona. Las personas de la demo no salen: solo tienen
          las citas de la demo. Si no está en la lista, <Link href="/panel/personas/nueva">créala antes</Link>.
        </>
      }
      required
      defaultValue={selectedId === null ? "" : String(selectedId)}
      notices={notices}
    >
      <option value="">Elige una persona</option>
      {options.map((person) => (
        <option key={person.id} value={person.id}>
          {personOption(person, sharedNames)}
        </option>
      ))}
    </SelectField>
  );
}

/**
 * El texto literal de la cita (docs/fuentes-y-evidencias.md, «Citas»). Sin `maxLength`: el
 * navegador cortaría en silencio un texto pegado más largo, y una cita recortada sin marcar no es
 * literal. Lo que pase del límite lo rechaza la API, con su aviso.
 */
export function StatementTextField({ defaultValue, notices }: { defaultValue: string; notices: PageNotices }) {
  return (
    <TextAreaField
      name={statementFieldNames.text}
      label="Texto de la cita"
      hint={`Literal, tal como figura en la fuente, y contrastada con el texto original. Breve y con contexto: lo justo para entender qué se dijo y en qué debate, hasta ${limits.statementText} caracteres. Si se recorta, marca el corte con […] sin cambiar el sentido. Es un solo párrafo: los saltos de línea se guardan como espacios.`}
      required
      rows={6}
      defaultValue={defaultValue}
      notices={notices}
    />
  );
}

/** El día en que se dijo: no puede ser posterior a hoy, ni a las fechas de su fuente (lo comprueba la API). */
export function StatedOnField({ defaultValue, notices }: { defaultValue: string; notices: PageNotices }) {
  return (
    <Field
      name={statementFieldNames.statedOn}
      label="Fecha en que se dijo"
      hint="El día de la intervención o de la declaración, no el de la consulta."
      type="date"
      min="1900-01-01"
      max={madridToday()}
      required
      defaultValue={defaultValue}
      notices={notices}
    />
  );
}

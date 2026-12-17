import { natureLabels, unitLabels, type AmountNature, type AmountUnit } from "@/lib/economic-concepts";
import type { PanelConceptOptions, PanelEconomicConcept } from "@/lib/panel-api";
import { Field, SelectField, SourceFieldset } from "../_components/form";
import { conceptFieldNames, limits } from "../_lib/fields";
import type { PageNotices } from "../_lib/notices";
import styles from "../panel.module.css";

// Los campos de un concepto económico (T17), comunes al alta y a la edición. Funcionan sin
// JavaScript: se ven todos, y la API solo lee los que corresponden a la naturaleza elegida.

const natures: AmountNature[] = ["scale", "declared", "paid"];
const units: AmountUnit[] = ["monthly", "yearly", "daily", "perSession", "perKilometre", "oneOff"];

/** El periodo de un cargo, para reconocerlo en la lista: «desde 2026-01-10», «2025-01-13 a 2026-01-09». */
function span(startsOn: string | null, endsOn: string | null): string {
  if (startsOn && endsOn) return `${startsOn} a ${endsOn}`;
  if (startsOn) return `desde ${startsOn}`;
  if (endsOn) return `hasta ${endsOn}`;
  return "sin fechas publicadas";
}

export function ConceptFields({
  concept,
  options,
  notices,
}: {
  concept: PanelEconomicConcept | null;
  options: PanelConceptOptions;
  notices: PageNotices;
}) {
  const published = concept?.status === "published";
  // Un concepto nuevo no usa instituciones ni cargos de la demo; el suyo se queda en la lista.
  const institutions = options.institutions.filter((i) => !i.isDemo || i.id === concept?.scope.institutionId);
  const positions = options.positions.filter((p) => !p.isDemo || p.id === concept?.scope.positionId);
  return (
    <>
      <Field
        name={conceptFieldNames.name}
        label="Concepto"
        hint="Como lo nombra la fuente: «Asignación constitucional», «Indemnización por gastos de viaje»."
        maxLength={limits.conceptName}
        required
        defaultValue={concept?.name ?? ""}
        notices={notices}
      />
      <SelectField
        name={conceptFieldNames.nature}
        label="Naturaleza de la cifra"
        hint={
          published
            ? "En un concepto publicado no cambia: si es otra, crea otro concepto y retira este."
            : "Qué acredita el documento. Un baremo no dice lo que cobra nadie."
        }
        required
        defaultValue={concept?.nature ?? ""}
        notices={notices}
      >
        <option value="" disabled>
          Elige la naturaleza
        </option>
        {natures.map((nature) => (
          <option key={nature} value={nature}>
            {natureLabels[nature].name}: {natureLabels[nature].meaning.toLowerCase()}
          </option>
        ))}
      </SelectField>

      <fieldset className={styles.fieldset}>
        <legend>Si es un baremo</legend>
        <SelectField
          name={conceptFieldNames.institution}
          label="Institución donde rige"
          defaultValue={concept?.scope.institutionId?.toString() ?? ""}
          notices={notices}
        >
          <option value="">Elige la institución</option>
          {institutions.map((institution) => (
            <option key={institution.id} value={institution.id}>
              {institution.name}
            </option>
          ))}
        </SelectField>
        <Field
          name={conceptFieldNames.role}
          label="Cargo, como lo nombra la norma"
          hint="«Diputado o diputada», «Portavoz de grupo». No es el cargo de una persona concreta."
          maxLength={limits.conceptRole}
          defaultValue={concept?.scope.role ?? ""}
          notices={notices}
        />
      </fieldset>

      <fieldset className={styles.fieldset}>
        <legend>Si es una cifra declarada o un pago documentado</legend>
        <SelectField
          name={conceptFieldNames.position}
          label="Cargo de la persona"
          hint="La persona que la declara o la recibe, por el cargo al que se refiere la cifra."
          defaultValue={concept?.scope.positionId?.toString() ?? ""}
          notices={notices}
        >
          <option value="">Elige el cargo</option>
          {positions.map((position) => (
            <option key={position.id} value={position.id}>
              {position.person} · {position.title} · {position.institution} · {position.legislature} (
              {span(position.startsOn, position.endsOn)})
            </option>
          ))}
        </SelectField>
      </fieldset>

      <fieldset className={styles.fieldset}>
        <legend>Importe</legend>
        <Field
          name={conceptFieldNames.amount}
          label="Importe (opcional)"
          hint="Sin separador de miles, con hasta dos decimales: 1234,56. Si la fuente no da la cuantía, déjalo vacío: la web dirá «Sin dato publicado», nunca 0."
          inputMode="decimal"
          autoComplete="off"
          defaultValue={concept?.amount?.toFixed(2).replace(".", ",") ?? ""}
          notices={notices}
        />
        <Field
          name={conceptFieldNames.currency}
          label="Moneda (si hay importe)"
          hint="Código ISO 4217 de tres letras: EUR."
          maxLength={3}
          autoComplete="off"
          defaultValue={concept?.currency ?? (concept ? "" : "EUR")}
          notices={notices}
        />
        <SelectField
          name={conceptFieldNames.unit}
          label="Unidad"
          hint="A qué se refiere el importe. Obligatoria si hay importe; sin él, solo si la fuente la da."
          defaultValue={concept?.unit ?? ""}
          notices={notices}
        >
          <option value="">Sin unidad publicada</option>
          {units.map((unit) => (
            <option key={unit} value={unit}>
              {unitLabels[unit]}
            </option>
          ))}
        </SelectField>
      </fieldset>

      <fieldset className={styles.fieldset}>
        <legend>Vigencia o periodo</legend>
        <p className={styles.hint}>
          En un baremo, cuándo rige; en lo declarado o pagado, a qué periodo se refiere, dentro del cargo. Vacío si la
          fuente no lo da.
        </p>
        <Field
          name={conceptFieldNames.startsOn}
          label="Desde (opcional)"
          type="date"
          min="1900-01-01"
          defaultValue={concept?.startsOn ?? ""}
          notices={notices}
        />
        <Field
          name={conceptFieldNames.endsOn}
          label="Hasta (opcional)"
          type="date"
          min="1900-01-01"
          defaultValue={concept?.endsOn ?? ""}
          notices={notices}
        />
      </fieldset>

      <SourceFieldset
        legend="Fuente del importe"
        hint="El documento oficial que da la cifra o dice que no la da. Para publicar no puede ser de demostración."
        referenceHint="Dónde está el dato: artículo, tabla, página o fila."
        source={concept?.source ?? null}
        reference={concept?.reference ?? null}
        required
        notices={notices}
      />
    </>
  );
}

import shell from "@/app/_components/public-page.module.css";
import { RectifyLink } from "@/app/_components/rectify-link";
import { FixedText, Origin, Period } from "@/app/_components/source";
import {
  formatAmount,
  natureLabels,
  unitLabels,
  type AmountNature,
  type PublicEconomicConcept,
} from "@/lib/economic-concepts";
import styles from "./economic-concept.module.css";

// Los importes publicados (T17, D-38): cada uno con su concepto, la naturaleza de la cifra, su
// periodo y su fuente. Nunca se suman ni se presentan como algo cobrado si no consta pagado.

/**
 * Las tres categorías con el texto del glosario (docs/glosario.md). `natures` dice cuáles se
 * explican, en este orden.
 */
export function NatureGlossary({ natures }: { natures: AmountNature[] }) {
  return (
    <dl className={styles.glossary}>
      {natures.map((nature) => (
        <div key={nature}>
          <dt>{natureLabels[nature].name}</dt>
          <dd>{natureLabels[nature].meaning}.</dd>
        </div>
      ))}
    </dl>
  );
}

/**
 * El importe con su unidad, o «Sin dato publicado» si la fuente no da la cuantía (nunca 0). Sin
 * importe, la unidad se dice si la fuente la da: «Sin dato publicado (por sesión)».
 */
function Amount({ concept }: { concept: PublicEconomicConcept }) {
  const unit = concept.unit ? unitLabels[concept.unit] : null;
  if (concept.amount === null || concept.currency === null) {
    return (
      <>
        <FixedText text="Sin dato publicado" />
        {unit && <span className={styles.unit}> ({unit})</span>}
      </>
    );
  }
  return (
    <>
      <data value={concept.amount} className={styles.figure}>
        {formatAmount(concept.amount, concept.currency)}
      </data>
      {unit && <span className={styles.unit}> {unit}</span>}
    </>
  );
}

/**
 * Qué dice la cifra según su naturaleza. Un baremo es lo que corresponde al cargo según la norma:
 * no dice que nadie lo haya cobrado.
 */
function NatureLine({ concept }: { concept: PublicEconomicConcept }) {
  switch (concept.nature) {
    case "scale":
      return (
        <>
          <strong>Baremo:</strong> lo que corresponde al cargo «{concept.role}» según la norma. No acredita lo que
          cobra una persona concreta.
        </>
      );
    case "declared":
      return (
        <>
          <strong>Cifra declarada:</strong> la declara la propia persona.
        </>
      );
    case "paid":
      return (
        <>
          <strong>Pago documentado:</strong> consta pagado en el documento enlazado.
        </>
      );
  }
}

/** Un concepto: su nombre, el importe, qué es la cifra, su periodo y de qué fuente sale. */
export function ConceptItem({ concept }: { concept: PublicEconomicConcept }) {
  return (
    <li>
      <span className={shell.recordTitle}>{concept.name}</span>
      <span className={`${shell.recordLine} ${styles.amount}`}>
        <Amount concept={concept} />
      </span>
      <span className={shell.recordLine}>
        <NatureLine concept={concept} />
      </span>
      <span className={shell.recordLine}>
        {concept.nature === "scale" ? "Vigencia: " : "Periodo: "}
        <Period startsOn={concept.startsOn} endsOn={concept.endsOn} />
      </span>
      <div className={shell.small}>
        <Origin source={concept.source} reference={concept.reference} />
      </div>
      <RectifyLink kind="economic-concept" refValue={concept.id} about={`del importe «${concept.name}»`} />
    </li>
  );
}

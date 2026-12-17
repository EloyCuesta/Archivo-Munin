import shell from "@/app/_components/public-page.module.css";
import { RectifyLink } from "@/app/_components/rectify-link";
import { DateText, FixedText, Origin } from "@/app/_components/source";
import { formatDate } from "@/lib/format";
import {
  categoryLabels,
  reasonLabels,
  rightLabels,
  type PublicAssetDeclaration,
  type PublicAssetItem,
} from "@/lib/asset-declarations";
import { formatAmount } from "@/lib/economic-concepts";
import styles from "./asset-declaration.module.css";

// Las declaraciones de bienes publicadas (T20, D-41 y D-42): cada documento con su fecha, su motivo
// y su fuente, y debajo sus partidas en el orden del documento. Nunca se suman ni se estima con
// ellas un patrimonio: cada cifra es la que da el documento en su fecha.

/** El porcentaje como se escribe en España: «50 %», «12,5 %». */
function formatShare(share: number): string {
  return `${new Intl.NumberFormat("es-ES", { maximumFractionDigits: 2 }).format(share)}\u00a0%`;
}

/** El derecho y el porcentaje declarados, o «Sin dato publicado» si no consta ninguno. */
function Scope({ item }: { item: PublicAssetItem }) {
  const parts = [
    item.ownershipRight ? rightLabels[item.ownershipRight] : null,
    item.sharePercent !== null ? formatShare(item.sharePercent) : null,
  ].filter((part) => part !== null);
  return parts.length === 0 ? <FixedText text="Sin dato publicado" /> : <>{parts.join(" · ")}</>;
}

/** La cifra del documento, o «Sin dato publicado» si no la da: nunca 0. */
function Value({ item }: { item: PublicAssetItem }) {
  if (item.valueStatus !== "reported" || item.value === null || item.currency === null) {
    return <FixedText text="Sin dato publicado" />;
  }
  return (
    <data value={item.value} className={styles.figure}>
      {formatAmount(item.value, item.currency)}
    </data>
  );
}

function ItemRow({ item }: { item: PublicAssetItem }) {
  return (
    <li>
      <span className={shell.recordTitle}>{categoryLabels[item.category]}</span>
      <dl className={styles.facts}>
        <div>
          <dt>Alcance</dt>
          <dd>
            <Scope item={item} />
          </dd>
        </div>
        <div>
          <dt>{item.category === "debts" ? "Saldo pendiente" : "Valor"}</dt>
          <dd>
            <Value item={item} />
          </dd>
        </div>
      </dl>
      {item.reference && <span className={`${shell.recordLine} ${shell.small} ${styles.muted}`}>{item.reference}</span>}
    </li>
  );
}

/**
 * Un documento: su fecha como título, el motivo, la fuente y sus partidas. Con `rectify`, el enlace
 * para solicitar su rectificación (T21); el panel, que la muestra antes de publicarla, no lo lleva.
 */
export function AssetDeclarationItem({
  declaration,
  rectify = true,
}: {
  declaration: PublicAssetDeclaration;
  rectify?: boolean;
}) {
  const headingId = `bienes-${declaration.id}`;
  return (
    <article className={styles.declaration} aria-labelledby={headingId}>
      <h3 id={headingId}>
        Declaración del <DateText date={declaration.declaredOn} />
      </h3>
      <p className={shell.recordLine}>
        {/* Sin motivo: el documento marca «Otra causa» o no lo indica (D-42). No es un dato que falte. */}
        Motivo: {declaration.reason ? reasonLabels[declaration.reason] : "otra causa o sin indicar en el documento"}
      </p>
      <p className={shell.small}>
        <Origin source={declaration.source} reference={declaration.reference} />
      </p>
      {rectify && (
        <RectifyLink
          kind="asset-declaration"
          refValue={declaration.id}
          about={`de la declaración de bienes del ${formatDate(declaration.declaredOn)}`}
        />
      )}
      <ul className={shell.records}>
        {declaration.items.map((item) => (
          <ItemRow key={item.position} item={item} />
        ))}
      </ul>
    </article>
  );
}

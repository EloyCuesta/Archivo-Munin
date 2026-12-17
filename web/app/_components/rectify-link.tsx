import Link from "next/link";
import { rectificationHref, type RectificationKind } from "@/lib/rectifications";
import styles from "./rectify-link.module.css";

// El enlace «Solicitar rectificación» de un dato publicado o de una ficha (T21, D-43). Lleva al
// formulario con el tipo y el número o enlace del dato, nada más. `about` completa el nombre
// accesible, porque en una lista hay un enlace igual por cada dato: «… de esta cita del 10 mar 2026».

export function RectifyLink({ kind, refValue, about }: { kind: RectificationKind; refValue: string | number; about: string }) {
  return (
    <Link href={rectificationHref(kind, refValue)} prefetch={false} className={styles.link}>
      Solicitar rectificación<span className="visually-hidden"> {about}</span>
    </Link>
  );
}

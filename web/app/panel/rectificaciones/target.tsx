import { formatDate } from "@/lib/format";
import type { PanelRectificationTarget, RectificationStatus } from "@/lib/panel-api";

// Cómo se nombra en el panel el dato de una solicitud y dónde se corrige (T21, D-43).

/** El dato en palabras: «Cita de Persona Demo del 10 mar 2026». */
export function targetLabel(target: PanelRectificationTarget): string {
  const date = target.date ? formatDate(target.date) : "";
  const subject = target.subject.name;
  switch (target.kind) {
    case "statement":
      return `Cita de ${subject} del ${date}`;
    case "policy":
      return `Posición de ${subject} sobre «${target.name}»`;
    case "economic-concept":
      return `Importe «${target.name}» de ${subject}`;
    case "asset-declaration":
      return `Declaración de bienes de ${subject} del ${date}`;
    case "person":
    case "party":
      return `Ficha de ${subject}`;
  }
}

/** La página del panel donde se corrige o se retira el dato con su flujo de siempre. */
export function targetPanelHref(target: PanelRectificationTarget): string {
  switch (target.kind) {
    case "statement":
      return `/panel/citas/${target.recordId}`;
    case "policy":
      return "/panel/posiciones";
    case "economic-concept":
      return `/panel/conceptos/${target.recordId}`;
    case "asset-declaration":
      return `/panel/bienes/${target.recordId}`;
    case "person":
      return `/panel/personas/${target.recordId}`;
    case "party":
      return `/panel/partidos/${target.recordId}`;
  }
}

export const statusLabels: Record<RectificationStatus, string> = {
  received: "Recibida",
  "in-review": "En revisión",
  accepted: "Aceptada",
  rejected: "Rechazada",
};

/** El estado del dato afectado: «el dato está retirado». */
export const recordStatusLabels: Record<string, string> = {
  draft: "en borrador",
  published: "publicado",
  retired: "retirado",
};

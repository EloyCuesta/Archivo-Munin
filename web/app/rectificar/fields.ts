/** Los nombres de los campos del formulario de rectificación y sus límites, los de la API (D-43). */
export const rectificationFields = {
  type: "tipo",
  ref: "ref",
  reason: "motivo",
  evidence: "evidencia",
  contact: "contacto",
  /** El campo trampa: oculto para las personas, que lo dejan vacío. */
  trap: "web",
} as const;

export const rectificationLimits = {
  reason: 2000,
  url: 2048,
  contact: 200,
} as const;

const dateFormat = new Intl.DateTimeFormat("es-ES", { dateStyle: "medium", timeZone: "UTC" });

/** Una fecha de calendario de la API («2026-01-15») como la ve la persona: «15 ene 2026». */
export function formatDate(isoDate: string): string {
  return dateFormat.format(new Date(`${isoDate}T00:00:00Z`));
}

const madridDate = new Intl.DateTimeFormat("es-ES", { dateStyle: "medium", timeZone: "Europe/Madrid" });
const madridTime = new Intl.DateTimeFormat("es-ES", { timeStyle: "short", timeZone: "Europe/Madrid" });

/**
 * Un instante de la API (ISO 8601 en UTC) en hora peninsular española: «4 dic 2026 a las
 * 20:25», o «a la 1:42» con la una.
 */
export function formatDateTime(isoInstant: string): string {
  const instant = new Date(isoInstant);
  const time = madridTime.format(instant);
  return `${madridDate.format(instant)} a ${time.startsWith("1:") ? "la" : "las"} ${time}`;
}

/**
 * URL completa de un endpoint de la API.
 * La base se cambia con API_URL (por ejemplo, en web/.env.local).
 */
export function apiUrl(path: string): string {
  const base = process.env.API_URL ?? "http://localhost:5080";
  return new URL(path, base).toString();
}

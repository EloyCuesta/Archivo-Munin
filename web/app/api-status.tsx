import { connection } from "next/server";
import { apiUrl } from "@/lib/api";
import styles from "./page.module.css";

type Health = { status: string; database: string };

type HealthCheck =
  | { reachable: false }
  | { reachable: true; httpStatus: number; health: Health | null };

async function checkHealth(url: string): Promise<HealthCheck> {
  try {
    const response = await fetch(url, { signal: AbortSignal.timeout(5000) });
    const health = (await response.json().catch(() => null)) as Health | null;
    return { reachable: true, httpStatus: response.status, health };
  } catch {
    return { reachable: false };
  }
}

/** Consulta GET /health en cada petición (nunca durante la compilación). */
export async function ApiStatus() {
  await connection();
  const url = apiUrl("/health");
  const result = await checkHealth(url);

  if (!result.reachable) {
    return (
      <p className={styles.error}>
        La API no responde. Vuelve a intentarlo en unos instantes.
      </p>
    );
  }

  const databaseOk = result.health?.database === "ok";

  return (
    <dl className={styles.status}>
      <div>
        <dt>API</dt>
        <dd className={styles.ok}>Responde ({result.httpStatus})</dd>
      </div>
      <div>
        <dt>MySQL</dt>
        <dd className={databaseOk ? styles.ok : styles.error}>
          {databaseOk ? "Conectada" : "Sin conexión"}
        </dd>
      </div>
    </dl>
  );
}

import "server-only";
import { cookies } from "next/headers";
import { apiUrl } from "./api";
import { SESSION_COOKIE } from "./session-cookie";

/**
 * La sesión del panel (D-21). El navegador guarda el token en una cookie `httpOnly` que solo
 * viaja a /panel; la web lo envía a la API en `Authorization: Bearer` y la API decide si vale.
 * Nada de esto tiene caché: una sesión cerrada deja de valer en la petición siguiente.
 */

export type Session = {
  username: string;
  /** Cuándo caduca, en ISO 8601 y UTC. */
  expiresAt: string;
};

export type SessionCheck =
  | { kind: "valid"; session: Session }
  /** No hay cookie: nadie ha entrado en este navegador. */
  | { kind: "none" }
  /** Hay cookie, pero la API dice que la sesión ha caducado, se ha cerrado o no existe. */
  | { kind: "invalid" }
  /** La API no responde o da un error: no se sabe si la sesión vale. */
  | { kind: "unavailable" };

export type LoginOutcome = "ok" | "rejected" | "unavailable";

/** La forma de un token: 43 caracteres base64url. Lo demás ni se envía a la API. */
const tokenPattern = /^[A-Za-z0-9_-]{43}$/;

/** Hasta estas longitudes llega la API; lo que pase de ellas no puede ser una cuenta. */
const maxUsernameLength = 64;
const maxPasswordLength = 256;

const cookieOptions = {
  httpOnly: true,
  sameSite: "lax",
  path: "/panel",
  // En producción, solo por HTTPS (los navegadores aceptan también http://localhost).
  secure: process.env.NODE_ENV === "production",
} as const;

async function readToken(): Promise<string | undefined> {
  return (await cookies()).get(SESSION_COOKIE)?.value;
}

/**
 * El token de este navegador, si tiene la forma de uno, para las llamadas del panel a la API
 * (`lib/panel-api.ts`). Solo en el servidor: nunca va a un componente de cliente.
 */
export async function readSessionToken(): Promise<string | undefined> {
  const token = await readToken();
  return token !== undefined && tokenPattern.test(token) ? token : undefined;
}

/** Pregunta a la API por la sesión de este navegador. */
export async function readSession(): Promise<SessionCheck> {
  const token = await readToken();
  if (token === undefined) {
    return { kind: "none" };
  }
  if (!tokenPattern.test(token)) {
    return { kind: "invalid" };
  }

  let response: Response;
  try {
    response = await fetch(apiUrl("/auth/session"), {
      headers: { Authorization: `Bearer ${token}` },
      cache: "no-store",
    });
  } catch (error) {
    console.error("No se ha podido comprobar la sesión del panel:", error);
    return { kind: "unavailable" };
  }

  if (response.status === 401) {
    return { kind: "invalid" };
  }
  if (!response.ok) {
    console.error(`No se ha podido comprobar la sesión del panel: la API ha respondido ${response.status}.`);
    return { kind: "unavailable" };
  }
  return { kind: "valid", session: (await response.json()) as Session };
}

/**
 * Entra con un nombre y una contraseña y, si la API los acepta, guarda el token en la cookie.
 * Solo desde una Server Action: es lo único que puede escribir cookies.
 */
export async function logIn(username: string, password: string): Promise<LoginOutcome> {
  if (username.length > maxUsernameLength || password.length > maxPasswordLength) {
    return "rejected";
  }

  let response: Response;
  try {
    response = await fetch(apiUrl("/auth/login"), {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ username, password }),
      cache: "no-store",
    });
  } catch (error) {
    console.error("No se ha podido entrar en el panel:", error);
    return "unavailable";
  }

  if (response.status === 401) {
    return "rejected";
  }
  if (!response.ok) {
    console.error(`No se ha podido entrar en el panel: la API ha respondido ${response.status}.`);
    return "unavailable";
  }

  const opened = (await response.json()) as Session & { token: string };
  const store = await cookies();

  // Si este navegador ya tenía otra sesión, se cierra: no se queda abierta sin que nadie la use.
  const previous = store.get(SESSION_COOKIE)?.value;
  if (previous !== undefined && tokenPattern.test(previous) && previous !== opened.token) {
    await revoke(previous);
  }

  store.set(SESSION_COOKIE, opened.token, { ...cookieOptions, expires: new Date(opened.expiresAt) });
  return "ok";
}

/**
 * Cierra la sesión: la anula en la API y borra la cookie. Devuelve false si la API no ha
 * confirmado el cierre; entonces la sesión vale hasta que caduque, aunque este navegador ya no
 * tenga el token. Solo desde una Server Action.
 */
export async function logOut(): Promise<boolean> {
  const token = await readToken();
  const closed = token === undefined || !tokenPattern.test(token) || (await revoke(token));
  (await cookies()).delete({ name: SESSION_COOKIE, path: cookieOptions.path });
  return closed;
}

/** Anula una sesión en la API. Una sesión que ya no valía cuenta como cerrada. */
async function revoke(token: string): Promise<boolean> {
  try {
    const response = await fetch(apiUrl("/auth/logout"), {
      method: "POST",
      headers: { Authorization: `Bearer ${token}` },
      cache: "no-store",
    });
    if (response.ok || response.status === 401) {
      return true;
    }
    console.error(`No se ha podido cerrar la sesión del panel: la API ha respondido ${response.status}.`);
  } catch (error) {
    console.error("No se ha podido cerrar la sesión del panel:", error);
  }
  return false;
}

/**
 * La cookie que guarda el token de la sesión del panel. La leen `lib/session.ts` y `proxy.ts`.
 * Va aparte para que `proxy.ts` no cargue el código que habla con la API.
 */
export const SESSION_COOKIE = "munin_sesion";

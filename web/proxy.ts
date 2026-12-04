import { NextResponse, type NextRequest } from "next/server";
import { SESSION_COOKIE } from "@/lib/session-cookie";

/**
 * Quien abre el panel sin la cookie de sesión va a «Entrar», con un 307 que funciona también
 * sin JavaScript. Solo mira si la cookie está: si la sesión vale lo decide la API en cada
 * petición (D-21).
 */
export function proxy(request: NextRequest) {
  if (request.nextUrl.pathname === "/panel/entrar" || request.cookies.has(SESSION_COOKIE)) {
    return NextResponse.next();
  }
  return NextResponse.redirect(new URL("/panel/entrar", request.url));
}

export const config = {
  matcher: "/panel/:path*",
};

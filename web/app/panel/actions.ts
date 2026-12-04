"use server";

import { redirect } from "next/navigation";
import { logOut } from "@/lib/session";

/** «Cerrar sesión»: la anula en la API, borra la cookie y lleva a «Entrar» con el resultado. */
export async function logOutAction(): Promise<void> {
  const confirmed = await logOut();
  redirect(confirmed ? "/panel/entrar?sesion=cerrada" : "/panel/entrar?sesion=sin-confirmar");
}

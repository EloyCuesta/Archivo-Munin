"use server";

import { redirect } from "next/navigation";
import { logIn } from "@/lib/session";

/**
 * «Entrar»: si la API acepta el usuario y la contraseña, guarda la sesión y lleva al panel. Si
 * no, vuelve a «Entrar» con el motivo en la URL (`error`) y la página lo muestra. No usa
 * useActionState: con Cache Components, la página que recibe quien navega sin JavaScript no
 * trae el estado de la acción, y el aviso no se vería (web/AGENTS.md, «Trampas»).
 */
export async function logInAction(formData: FormData): Promise<void> {
  const username = String(formData.get("usuario") ?? "").trim();
  const password = String(formData.get("contrasena") ?? "");
  if (username === "" || password === "") {
    redirect("/panel/entrar?error=vacio");
  }

  const outcome = await logIn(username, password);
  if (outcome === "rejected") {
    redirect("/panel/entrar?error=credenciales");
  }
  if (outcome === "unavailable") {
    redirect("/panel/entrar?error=api");
  }
  redirect("/panel");
}

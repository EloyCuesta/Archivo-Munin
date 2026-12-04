import type { Metadata } from "next";
import { connection } from "next/server";
import shell from "@/app/_components/public-page.module.css";
import styles from "../panel.module.css";
import { logInAction } from "./actions";

export const metadata: Metadata = {
  title: "Entrar en el panel · Archivo Munin",
};

// El aviso depende de la URL: la página espera a leerla, también sin JavaScript (D-19).
export const instant = false;

type Notice = {
  text: string;
  isError: boolean;
  /** Si el problema está en lo escrito: entonces los campos se marcan como no válidos. */
  fieldsAtFault?: boolean;
};

/**
 * Los avisos que dejan en la URL «Entrar» (`error`), y «Cerrar sesión» y los formularios del
 * panel cuando la sesión ya no vale (`sesion`). Solo se muestran estos textos: lo que traiga
 * la URL nunca se copia en la página. Son `Map` y no objetos para que una clave como
 * «constructor» no encuentre nada heredado.
 */
const errors = new Map<string, Notice>([
  ["vacio", { text: "Escribe el usuario y la contraseña.", isError: true, fieldsAtFault: true }],
  [
    "credenciales",
    {
      text: "Usuario o contraseña incorrectos, o demasiados intentos seguidos: tras 5 fallos, la cuenta se bloquea 15 minutos.",
      isError: true,
      fieldsAtFault: true,
    },
  ],
  [
    "api",
    {
      text: "La API no responde o ha devuelto un error, así que no se ha podido entrar. Inténtalo de nuevo en unos segundos.",
      isError: true,
    },
  ],
]);

const sessionNotices = new Map<string, Notice>([
  ["cerrada", { text: "Has cerrado la sesión.", isError: false }],
  [
    "caducada",
    {
      text: "La sesión ha caducado o se ha cerrado, así que no se ha guardado lo último que enviaste. Vuelve a entrar.",
      isError: true,
    },
  ],
  [
    "caducada-sin-publicar",
    {
      text: "La sesión ha caducado o se ha cerrado: los cambios se guardaron como borrador, pero no se ha publicado. Vuelve a entrar y publícalo.",
      isError: true,
    },
  ],
  [
    "sin-confirmar",
    {
      text: "Has salido en este navegador, pero la API no ha confirmado el cierre: la sesión seguirá valiendo hasta que caduque, como mucho 8 horas.",
      isError: true,
    },
  ],
]);

/** Id del aviso, al que remiten los campos cuando la entrada ha fallado. */
const statusId = "entrar-estado";

function first(value: string | string[] | undefined): string | undefined {
  return Array.isArray(value) ? value[0] : value;
}

export default async function LogInPage({ searchParams }: PageProps<"/panel/entrar">) {
  await connection();
  const params = await searchParams;
  const error = errors.get(first(params.error) ?? "");
  const notice = error ?? sessionNotices.get(first(params.sesion) ?? "");
  const described = {
    "aria-invalid": error?.fieldsAtFault || undefined,
    "aria-describedby": error ? statusId : undefined,
  };

  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <h1>Entrar en el panel</h1>
        <p className={shell.lead}>
          El panel es para el equipo de Archivo Munin: desde aquí se prepararán y revisarán los datos antes de publicarlos.
          Las cuentas las crea quien administra el servidor.
        </p>
      </header>

      {/* Todos los avisos llegan tras una redirección, y Next.js vuelve a crear la página: un
          aviso que ya existía no se reutiliza. Por eso van con role="alert", que se anuncia al
          aparecer, también «Has cerrado la sesión». */}
      {notice && (
        <p id={statusId} role="alert" className={`${styles.status} ${notice.isError ? shell.error : shell.muted}`}>
          {notice.text}
        </p>
      )}

      {/* Una Server Action: funciona también sin JavaScript, con el envío normal del navegador. */}
      <form action={logInAction} className={styles.form} aria-label="Entrar en el panel">
        <div className={styles.field}>
          <label htmlFor="usuario">Usuario</label>
          <input
            id="usuario"
            name="usuario"
            type="text"
            autoComplete="username"
            autoCapitalize="none"
            spellCheck={false}
            required
            maxLength={64}
            // Tras un error, el foco vuelve a «Usuario»: no hay que recorrer la navegación otra vez.
            autoFocus={error !== undefined}
            {...described}
          />
        </div>
        <div className={styles.field}>
          <label htmlFor="contrasena">Contraseña</label>
          <input
            id="contrasena"
            name="contrasena"
            type="password"
            autoComplete="current-password"
            required
            maxLength={256}
            {...described}
          />
        </div>
        <div>
          <button type="submit" className={shell.button}>
            Entrar
          </button>
        </div>
      </form>
    </main>
  );
}

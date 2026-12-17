import Link from "next/link";
import { redirect } from "next/navigation";
import { connection } from "next/server";
import shell from "@/app/_components/public-page.module.css";
import { Evidence } from "@/app/temas/policies";
import { listTopics } from "@/lib/topics";
import { listVotings, voteLabels } from "@/lib/votings";
import { listPanelPolicies, listPanelParties, listPanelStatements } from "@/lib/panel-api";
import { formatDateTime } from "@/lib/format";
import styles from "../panel.module.css";
import { save } from "./actions";

export const instant = false;
export const metadata = { title: "Posiciones · Panel · Archivo Munin" };
const states = { draft: "Borrador", published: "Publicada", retired: "Retirada" };

export default async function Panel({ searchParams }: PageProps<"/panel/posiciones">) {
  await connection();
  const { estado } = await searchParams;
  const rows = await listPanelPolicies();
  if (rows.kind === "unauthorized") redirect("/panel/entrar");
  const [topics, parties, statements, votings] = await Promise.all([
    listTopics().catch(() => null), listPanelParties(), listPanelStatements(), listVotings().catch(() => null),
  ]);
  if (rows.kind !== "ok" || !topics || parties.kind !== "ok" || statements.kind !== "ok" || !votings) {
    return <main className={shell.page}><h1>Posiciones</h1><p>No se pudo cargar el panel. Vuelve a intentarlo.</p></main>;
  }
  return (
    <main className={shell.page}>
      <Link href="/panel">Panel</Link>
      <header className={shell.header}>
        <h1>Posiciones por tema</h1>
        {estado && <p role="status" className={shell.notice}>{estado === "ok" ? "Cambio guardado." :
          estado === "conflict" ? "El registro ha cambiado. Revisa la versión actual." :
          "No se pudo confirmar el cambio. Comprueba el periodo, la fuente y el estado de la evidencia."}</p>}
      </header>
      <details>
        <summary>Crear una posición</summary>
        <form action={save} className={styles.form}>
          <div className={styles.field}>
            <label htmlFor="topic">Tema</label>
            <select id="topic" name="topic" required>{topics.map((t) => <option key={t.slug} value={t.slug}>{t.name}</option>)}</select>
            <label htmlFor="start">Desde</label><input id="start" type="date" name="start" required />
            <label htmlFor="end">Hasta</label><input id="end" type="date" name="end" required />
            <label htmlFor="evidence">Evidencia y titular</label>
            <select id="evidence" name="evidence" required defaultValue="">
              <option value="">Elige una evidencia</option>
              <optgroup label="Programa electoral">
                {parties.data.filter((p) => p.status === "published" && !p.isDemo).map((p) =>
                  <option value={"party-" + p.id} key={p.id}>{p.name}</option>)}
              </optgroup>
              <optgroup label="Declaración">
                {statements.data.filter((s) => s.status === "published" && s.person.status === "published" && !s.isDemo).map((s) =>
                  <option key={s.id} value={"statement-" + s.id}>{s.person.fullName} · {s.statedOn} · {s.text.slice(0, 85)}</option>)}
              </optgroup>
              {votings.map((v) => <optgroup key={v.slug} label={v.reference}>{v.votes.map((b) =>
                <option key={b.id} value={"vote-" + b.id}>{b.fullName} · {voteLabels[b.result]} · {v.proposal}</option>)}</optgroup>)}
            </select>
            <label htmlFor="summary">Síntesis editorial</label><textarea id="summary" name="summary" maxLength={1200} required />
          </div>
          <fieldset className={styles.fieldset}>
            <legend>Solo para programas electorales</legend>
            <div className={styles.field}>
              <label htmlFor="title">Título del programa</label><input name="title" id="title" />
              <label htmlFor="publisher">Entidad editora</label><input name="publisher" id="publisher" />
              <label htmlFor="url">Enlace al documento</label><input type="url" id="url" name="url" />
              <label htmlFor="reference">Página o sección</label><input name="reference" id="reference" maxLength={200} />
              <label htmlFor="election">Fecha de las elecciones</label><input type="date" name="election" id="election" />
              <label htmlFor="access">Fecha de consulta</label><input type="date" name="access" id="access" />
            </div>
          </fieldset>
          <button name="action" value="create" className={shell.button}>Crear borrador</button>
        </form>
      </details>
      <p>Comprueba el original y la autoría antes de publicar. Una corrección devuelve el resumen a borrador.</p>
      <ul className={shell.records}>
        {rows.data.map(({ policy, version, status, history, valid }) => (
          <li key={policy.id}>
            <h2>{states[status]} · {policy.author}</h2>
            <Evidence item={policy} />
            {!valid && <p>La evidencia ya no es válida. Retira el registro y crea uno nuevo.</p>}
            {status !== "retired" && (
              <form action={save} className={styles.form}>
                <input type="hidden" name="id" value={policy.id} />
                <input type="hidden" name="version" value={version} />
                {status === "draft" && valid && <button className={shell.button} name="action" value="publish">Publicar versión {version}</button>}
                <details>
                  <summary>Corregir o retirar</summary>
                  <div className={styles.field}>
                    <label htmlFor={"s" + policy.id}>Resumen corregido</label>
                    <textarea id={"s" + policy.id} name="summary" defaultValue={policy.summary} maxLength={1200} />
                    <label htmlFor={"r" + policy.id}>Motivo obligatorio</label>
                    <input name="reason" id={"r" + policy.id} maxLength={500} />
                    {valid && <button className={shell.button} name="action" value="edit">Guardar como borrador</button>}
                    <button className={shell.button} name="action" value="retire">Retirar definitivamente</button>
                  </div>
                </details>
              </form>
            )}
            <details><summary>Historial de cambios</summary><ol>{history.map((h) =>
              <li key={h.version}>{formatDateTime(h.changedAt)} · Cuenta {h.accountId} · {h.reason}<p>{h.summary}</p>
                {h.rectificationRequestId !== null && (
                  <p>Responde a la <Link href={`/panel/rectificaciones/${h.rectificationRequestId}`}>solicitud de rectificación n.º {h.rectificationRequestId}</Link>.</p>
                )}</li>)}</ol></details>
          </li>
        ))}
      </ul>
    </main>
  );
}

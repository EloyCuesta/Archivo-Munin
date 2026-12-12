import { connection } from "next/server";
import Link from "next/link";
import { listTopics } from "@/lib/topics";
import { ApiUnavailable } from "@/app/_components/api-unavailable";
import shell from "@/app/_components/public-page.module.css";

export const instant = false;
export const metadata = { title: "Temas · Archivo Munin" };

export default async function Topics() {
  await connection();
  const topics = await listTopics().catch(() => null);
  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <h1>Posiciones por tema</h1>
        <p className={shell.lead}>Consulta las propuestas de los partidos y las declaraciones y votos de cada persona.</p>
      </header>
      {topics ? <ul className={shell.records}>{topics.map((t) =>
        <li key={t.slug}><Link href={"/temas/" + t.slug}>{t.name}</Link></li>)}</ul> : <ApiUnavailable />}
    </main>
  );
}

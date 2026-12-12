import Link from "next/link";
import { connection } from "next/server";
import { notFound } from "next/navigation";
import { listTopics } from "@/lib/topics";
import { listPolicies } from "@/lib/policies";
import { ApiUnavailable } from "@/app/_components/api-unavailable";
import shell from "@/app/_components/public-page.module.css";
import { Policies } from "../policies";

export const instant = false;
export const metadata = { title: "Posiciones documentadas · Archivo Munin" };

export default async function Topic({ params }: PageProps<"/temas/[slug]">) {
  await connection();
  const { slug } = await params;
  const [topics, items] = await Promise.all([listTopics().catch(() => null), listPolicies().catch(() => null)]);
  if (!topics || !items) return <main className={shell.page}><h1>Temas</h1><ApiUnavailable /></main>;
  const topic = topics.find((t) => t.slug === slug);
  if (!topic) notFound();
  const rows = items.filter((p) => p.topic === slug);
  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <Link href="/temas">Todos los temas</Link>
        <h1>{topic.name}</h1>
        <Link href={"/comparador?tema=" + topic.slug}>Comparar partidos en este tema</Link>
        <p className={shell.lead}>Cada síntesis se limita al periodo indicado. Abre la fuente para leer el original.</p>
      </header>
      <section><h2>Programas de partidos</h2><Policies rows={rows.filter((p) => p.kind === "programme")} /></section>
      <section><h2>Declaraciones y votos personales</h2><Policies rows={rows.filter((p) => p.kind !== "programme")} /></section>
    </main>
  );
}

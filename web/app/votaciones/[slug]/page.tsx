import Link from "next/link";
import { notFound } from "next/navigation";
import { connection } from "next/server";
import shell from "@/app/_components/public-page.module.css";
import { ApiUnavailable } from "@/app/_components/api-unavailable";
import { listVotings, voteLabels } from "@/lib/votings";
import { Act } from "../voting-list";

export const instant = false;
export const metadata = { title: "Votación nominal · Archivo Munin" };

export default async function Detail({ params }: PageProps<"/votaciones/[slug]">) {
  await connection();
  const { slug } = await params;
  const items = await listVotings().catch(() => null);
  if (!items) return <main className={shell.page}><h1>Votación</h1><ApiUnavailable /></main>;
  const item = items.find((v) => v.slug === slug);
  if (!item) notFound();
  return (
    <main className={shell.page}>
      <Link href="/votaciones">Todas las votaciones</Link>
      <header className={shell.header}>
        <h1>{item.proposal}</h1>
        <Act item={item} />
      </header>
      <h2>Votos individuales</h2>
      <p className={shell.sectionIntro}>Muestra de fichas públicas. Que alguien no figure aquí no acredita su ausencia.</p>
      {!item.votes.length && <p>Sin dato publicado</p>}
      <ul className={shell.records}>
        {item.votes.map((b) => (
          <li key={b.id} id={"voto-" + b.id}>
            <Link href={"/politicos/" + b.slug}>{b.fullName}</Link>
            <strong className={shell.recordLine}>{voteLabels[b.result]}</strong>
            <a href={item.url}>Acta · Escaño {b.seat}</a>
          </li>
        ))}
      </ul>
    </main>
  );
}

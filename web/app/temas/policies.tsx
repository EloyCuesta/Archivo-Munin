import Link from "next/link";
import { DateText } from "@/app/_components/source";
import { ApiUnavailable } from "@/app/_components/api-unavailable";
import { RectifyLink } from "@/app/_components/rectify-link";
import shell from "@/app/_components/public-page.module.css";
import { listPolicies, type Policy } from "@/lib/policies";
import { voteLabels } from "@/lib/votings";

const labels = { programme: "Programa electoral", vote: "Voto nominal", statement: "Cita personal" };

export function Evidence({ item }: { item: Policy }) {
  const personal = item.kind !== "programme";
  return (
    <article>
      <Link href={"/temas/" + item.topic}>{item.topicName}</Link> · <DateText date={item.startsOn} /> – <DateText date={item.endsOn} />
      <p><strong>Síntesis editorial</strong> · {item.summary}</p>
      <p>{labels[item.kind]} de <Link href={(personal ? "/politicos/" : "/partidos/") + item.slug}>{item.author}</Link>
        {" "}· {personal ? "Fecha" : "Elecciones"} del <DateText date={item.date} /></p>
      {item.quote && <blockquote>{item.quote}</blockquote>}
      {item.result && <p><Link href={"/votaciones/" + item.votingSlug}>{voteLabels[item.result]} · Ver votación</Link></p>}
      <a href={item.url}>{item.title}</a>
      <p className={shell.small}>{item.reference && item.reference + " · "}Consulta del <DateText date={item.accessedOn} /></p>
    </article>
  );
}

export function Policies({ rows }: { rows: Policy[] }) {
  if (!rows.length) return <p className={shell.empty}>Sin posición documentada</p>;
  return (
    <ul className={shell.records}>
      {rows.map((p) => (
        <li key={p.id}>
          <Evidence item={p} />
          <RectifyLink kind="policy" refValue={p.id} about={`de la posición de ${p.author} sobre «${p.topicName}»`} />
        </li>
      ))}
    </ul>
  );
}

export async function SubjectPolicies({ slug, party }: { slug: string; party: boolean }) {
  const items = await listPolicies();
  if (!items) return <ApiUnavailable />;
  return <Policies rows={items.filter((p) => p.slug === slug && (p.kind === "programme") === party)} />;
}

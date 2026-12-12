import Link from "next/link";
import { DateText } from "@/app/_components/source";
import { ApiUnavailable } from "@/app/_components/api-unavailable";
import shell from "@/app/_components/public-page.module.css";
import { listVotings, voteLabels, type Voting } from "@/lib/votings";

export function Act({ item }: { item: Voting }) {
  return (
    <p className={shell.small}>
      Congreso · XV legislatura · <DateText date={item.votedOn} /> · {item.reference}<br />
      <a href={item.motionUrl}>Expediente {item.file}</a> · <a href={item.url}>Acta nominal</a>
      {" "}· Consulta del <DateText date={item.accessedOn} />
    </p>
  );
}

export async function VotingList({ person }: { person?: string }) {
  const items = person ? await listVotings() : await listVotings().catch(() => null);
  if (!items) return <ApiUnavailable />;
  const rows = person ? items.filter((v) => v.votes.some((b) => b.slug === person)) : items;
  if (!rows.length) return <p className={shell.empty}>Sin dato publicado</p>;
  return (
    <ul className={shell.records}>
      {rows.map((item) => {
        const ballot = item.votes.find((b) => b.slug === person);
        return (
          <li key={item.slug}>
            {ballot && <strong className={shell.recordTitle}>{voteLabels[ballot.result]} · Escaño {ballot.seat}</strong>}
            <Link href={"/votaciones/" + item.slug}>{item.proposal}</Link>
            <Act item={item} />
          </li>
        );
      })}
    </ul>
  );
}

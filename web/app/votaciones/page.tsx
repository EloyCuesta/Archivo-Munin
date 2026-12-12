import { connection } from "next/server";
import shell from "@/app/_components/public-page.module.css";
import { VotingList } from "./voting-list";

export const metadata = { title: "Votaciones · Archivo Munin" };
export const instant = false;

export default async function Votings() {
  await connection();
  return (
    <main className={shell.page}>
      <header className={shell.header}>
        <h1>Votaciones del Congreso</h1>
        <p className={shell.lead}>Selección de votaciones sobre transporte ferroviario. Cada punto se votó por separado.</p>
      </header>
      <VotingList />
    </main>
  );
}

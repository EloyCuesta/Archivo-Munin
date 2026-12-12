"use server";

import { redirect } from "next/navigation";
import { updateTag } from "next/cache";
import { directoryCacheTag } from "@/lib/directory-cache";
import { savePolicy } from "@/lib/panel-api";
import { text, readId } from "../_lib/actions";

export async function save(form: FormData) {
  const field = (name: string) => text(form, name).trim();
  const action = field("action");
  const id = readId(form);
  if (action !== "create" && !id) redirect("/panel/posiciones?estado=invalid");
  const [kind, value] = field("evidence").split("-");
  const evidenceId = Number(value);
  const input = action === "create" ? {
    topic: field("topic"), startsOn: field("start"), endsOn: field("end"), summary: field("summary"),
    ...(kind === "party" ? {
      partyId: evidenceId, reference: field("reference"), electionOn: field("election"),
      programme: { url: field("url"), title: field("title"), publisher: field("publisher"), accessedOn: field("access") },
    } : kind === "vote" ? { voteId: evidenceId } : { statementId: evidenceId }),
  } : { action, version: Number(field("version")), summary: field("summary"), reason: field("reason") };
  const result = await savePolicy(action === "create" ? null : id, input);
  if (result.kind === "unauthorized") redirect("/panel/entrar");
  if (result.kind === "ok") updateTag(directoryCacheTag);
  redirect("/panel/posiciones?estado=" + result.kind);
}

// Formato local deliberadamente mínimo. No intenta interpretar YAML o TOML arbitrarios.
import { existsSync, mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";

export function checkTeam(root, files, errors, write = false) {
  const sources = files.filter((p) => /^\.claude\/agents\/.*\.md$/.test(p));
  const targets = new Map();
  if (sources.length !== 5) errors.push("Se esperan cinco agentes de proyecto.");

  for (const file of sources) {
    const source = readFileSync(join(root, file), "utf8");
    const match = source.match(/^---\nname: ([a-z][a-z0-9-]*)\ndescription: ([^\n]+)\n(?:disallowedTools: Edit, Write, NotebookEdit\n)?---\n\n([\s\S]+)$/);
    if (!match || file !== ".claude/agents/" + match[1] + ".md" || !match[3].trim() ||
        /: | #|^[^A-Za-zÁÉÍÓÚÑ]/.test(match[2]) || match[3].includes("'''")) {
      errors.push(file + ": revisa nombre, descripción simple e instrucciones según docs/equipo.md");
      continue;
    }
    const [, name, description, body] = match;
    targets.set(".codex/agents/" + name + ".toml", [
      "# Generado desde " + file + " por scripts/sync-agents.mjs",
      "name = " + JSON.stringify(name),
      "description = " + JSON.stringify(description),
      "developer_instructions = '''\n" + body + "'''\n",
    ].join("\n"));
  }

  for (const file of files.filter((p) => /^\.agents\/skills\/.*\/SKILL\.md$/.test(p))) {
    const source = readFileSync(join(root, file), "utf8");
    const match = source.match(/^---\nname: ([a-z][a-z0-9-]*)\ndescription: ([^\n]+)\n---\n\n([\s\S]+)$/);
    if (!match || file !== ".agents/skills/" + match[1] + "/SKILL.md" ||
        /: | #|^[^A-Za-zÁÉÍÓÚÑ]/.test(match[2]) || !match[3].trim()) {
      errors.push(file + ": se espera nombre de carpeta, descripción simple e instrucciones");
      continue;
    }
    const procedure = "docs/procedimientos/" + match[1] + ".md";
    if (!files.includes(procedure) || !match[3].includes(procedure)) {
      errors.push(file + ": falta el procedimiento o su referencia a " + procedure);
    }
    targets.set(file.replace(".agents/", ".claude/"), source);
  }

  for (const file of files) {
    if (/^(?:\.codex\/agents\/.*\.toml|\.claude\/skills\/.*\/SKILL\.md)$/.test(file) && !targets.has(file)) {
      errors.push(file + ": copia sin origen, revísala manualmente");
    }
  }
  if (errors.length) return;
  for (const [file, content] of targets) {
    const path = join(root, file);
    if (existsSync(path) && !files.includes(file)) {
      errors.push(file + ": copia fuera del inventario de Git");
      continue;
    }
    if (existsSync(path) && readFileSync(path, "utf8") === content) continue;
    if (!write) {
      errors.push(file + ": falta o difiere del original. Revisa el diff y usa node scripts/check-docs.mjs --sync");
      continue;
    }
    mkdirSync(dirname(path), { recursive: true });
    writeFileSync(path, content);
    console.log("Sincronizado " + file);
  }
}

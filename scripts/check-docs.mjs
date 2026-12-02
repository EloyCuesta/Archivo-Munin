// Comprueba la documentación para agentes y el contrato de diseño:
//   1. Las rutas citadas entre comillas invertidas y los enlaces relativos existen.
//   2. Cada AGENTS.md tiene al lado un CLAUDE.md que solo contiene «@AGENTS.md».
//   3. Los CSS de la web no escriben colores a mano: solo web/app/tokens.css los define.
//   4. Cada skill está igual en .claude/skills/ (Claude Code) y .agents/skills/ (Codex)
//      y enlaza su procedimiento común en docs/procedimientos/.
//
// Uso, desde la raíz: node scripts/check-docs.mjs

import { execFileSync } from "node:child_process";
import { readFileSync } from "node:fs";
import { dirname, join, posix } from "node:path";
import { fileURLToPath } from "node:url";

const root = join(dirname(fileURLToPath(import.meta.url)), "..");

// Documentos cuyas rutas no se comprueban: el calendario de la beta conserva el texto
// original de sus tareas, que cita rutas previstas.
const EXTERNAL_DOCS = new Set(["Calendario_Claude_Code_Transparencia.md"]);

// Archivos locales que no se suben a Git, pero que la documentación nombra a propósito.
const LOCAL_ONLY = new Set(["web/.env.local"]);

const PATH_LIKE = /^[A-Za-z0-9_.][A-Za-z0-9_.\-/[\]]*$/;
const CSS_COLOR = /#[0-9a-fA-F]{3,8}\b|\b(?:rgba?|hsla?)\(/;

// Solo cuenta lo que Git sigue o seguiría (sin lo ignorado: dependencias, compilados,
// .env, copias de otras sesiones). Así el resultado es el mismo en local y en GitHub,
// y las mayúsculas se comparan como en Linux.
const files = execFileSync("git", ["ls-files", "--cached", "--others", "--exclude-standard"], {
  cwd: root,
  encoding: "utf8",
})
  .split("\n")
  .filter(Boolean);
const known = new Set(files);
for (const file of files) {
  for (let dir = posix.dirname(file); dir !== "."; dir = posix.dirname(dir)) known.add(dir);
}

const errors = [];
let checkedReferences = 0;

function exists(fromFile, target) {
  const clean = decodeURIComponent(target.split(/[?#]/)[0]).replace(/\/$/, "");
  if (!clean) return true;
  return known.has(posix.normalize(clean)) || known.has(posix.normalize(posix.join(posix.dirname(fromFile), clean)));
}

// 1. Rutas y enlaces en Markdown.
for (const file of files.filter((f) => f.endsWith(".md"))) {
  const rel = file;
  if (EXTERNAL_DOCS.has(rel)) continue;

  let inFence = false;
  readFileSync(join(root, file), "utf8").split(/\r?\n/).forEach((line, index) => {
    if (/^\s*```/.test(line)) {
      inFence = !inFence;
      return;
    }
    if (inFence) return;

    for (const [, code] of line.matchAll(/`([^`]+)`/g)) {
      if (!code.includes("/") || !PATH_LIKE.test(code)) continue;
      if (code.includes("node_modules") || LOCAL_ONLY.has(code)) continue;
      checkedReferences++;
      if (!exists(file, code)) {
        errors.push(`${rel}:${index + 1}: no existe \`${code}\` (si es una ruta futura, escríbela sin comillas invertidas)`);
      }
    }

    for (const [, target] of line.matchAll(/\]\(([^)\s]+)\)/g)) {
      if (/^(?:[a-z][a-z\d+.-]*:|#)/i.test(target)) continue;
      checkedReferences++;
      if (!exists(file, target)) errors.push(`${rel}:${index + 1}: el enlace apunta a ${target}, que no existe`);
    }
  });
}

// 2. Cada AGENTS.md con su CLAUDE.md.
for (const file of files.filter((f) => f === "AGENTS.md" || f.endsWith("/AGENTS.md"))) {
  const claude = posix.join(posix.dirname(file), "CLAUDE.md");
  if (!known.has(claude)) errors.push(`${claude}: falta (debe contener solo @AGENTS.md)`);
  else if (readFileSync(join(root, claude), "utf8").trim() !== "@AGENTS.md") errors.push(`${claude}: debe contener solo @AGENTS.md`);
}

// 3. Colores solo en los tokens.
for (const file of files.filter((f) => f.endsWith(".css"))) {
  const rel = file;
  if (!rel.startsWith("web/") || rel === "web/app/tokens.css") continue;
  readFileSync(join(root, file), "utf8").split(/\r?\n/).forEach((line, index) => {
    if (CSS_COLOR.test(line)) errors.push(`${rel}:${index + 1}: color escrito a mano; usa un token de web/app/tokens.css`);
  });
}

// 4. Skills compartidas: un SKILL.md breve e igual para cada agente y un procedimiento común.
const SKILL_FOLDERS = [".claude/skills", ".agents/skills"];
const skills = new Set(
  files.map((f) => f.match(/^\.(?:claude|agents)\/skills\/([^/]+)\/SKILL\.md$/)?.[1]).filter(Boolean),
);
for (const name of skills) {
  const [claude, codex] = SKILL_FOLDERS.map((folder) => `${folder}/${name}/SKILL.md`);
  const procedure = `docs/procedimientos/${name}.md`;
  const missing = [claude, codex].filter((f) => !known.has(f));
  for (const f of missing) errors.push(`${f}: falta (cada skill va en .claude/skills/ y en .agents/skills/, igual en las dos)`);
  if (missing.length > 0) continue;

  const text = readFileSync(join(root, claude), "utf8");
  if (text !== readFileSync(join(root, codex), "utf8")) errors.push(`${codex}: debe ser igual que ${claude}`);
  if (text.match(/^name:\s*(.+)$/m)?.[1].trim() !== name) errors.push(`${claude}: su name debe ser «${name}», como su carpeta`);
  if (!known.has(procedure)) errors.push(`${procedure}: falta el procedimiento común de la skill ${name}`);
  else if (!text.includes(procedure)) errors.push(`${claude}: debe enlazar su procedimiento, ${procedure}`);
}

if (errors.length > 0) {
  console.error(`La documentación tiene ${errors.length} problema(s):`);
  for (const error of errors) console.error(`  ${error}`);
  process.exitCode = 1;
} else {
  console.log(
    `Documentación correcta: ${checkedReferences} rutas y enlaces comprobados, AGENTS.md con su CLAUDE.md, colores solo en los tokens y ${skills.size} skills iguales para Claude Code y Codex.`,
  );
}

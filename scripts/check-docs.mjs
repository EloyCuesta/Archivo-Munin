// Comprueba la documentación para agentes y el contrato de diseño:
//   1. Las rutas citadas entre comillas invertidas y los enlaces relativos existen.
//   2. Cada AGENTS.md tiene al lado un CLAUDE.md que solo contiene «@AGENTS.md».
//   3. Los CSS de la web no escriben colores a mano: solo web/app/tokens.css los define.
//   4. Cada skill está igual en .claude/skills/ (Claude Code) y .agents/skills/ (Codex)
//      y enlaza su procedimiento común en docs/procedimientos/.
//   5. Los cinco agentes tienen el mismo nombre, descripción y cuerpo en ambos formatos.
// Uso: node scripts/check-docs.mjs [--sync] (solo --sync escribe las copias).

import { execFileSync } from "node:child_process";
import { checkTeam } from "./sync-agents.mjs";
import { existsSync, readFileSync } from "node:fs";
import { dirname, join, posix } from "node:path";
import { fileURLToPath } from "node:url";

const root = join(dirname(fileURLToPath(import.meta.url)), "..");

// Archivos locales que no se suben a Git, pero que la documentación nombra a propósito.
const LOCAL_ONLY = new Set(["web/.env.local"]);

const PATH_LIKE = /^[A-Za-z0-9_.][A-Za-z0-9_.\-/[\]]*$/;
const CSS_COLOR = /#[0-9a-fA-F]{3,8}\b|\b(?:rgba?|hsla?)\(/;

// Solo cuenta lo que Git sigue o seguiría (sin lo ignorado: dependencias, compilados,
// .env, copias de otras sesiones). Así el resultado es el mismo en local y en GitHub,
// y las mayúsculas se comparan como en Linux.
function listFiles() {
  return execFileSync("git", ["ls-files", "--cached", "--others", "--exclude-standard"], {
    cwd: root,
    encoding: "utf8",
  })
    .split("\n")
    .filter((file) => file && existsSync(join(root, file)));
}

const errors = [];
const write = process.argv[2] === "--sync";
let files = listFiles();
checkTeam(root, files, errors, write);
if (write && !errors.length) files = listFiles();
const known = new Set(files);
for (const file of files) {
  for (let dir = posix.dirname(file); dir !== "."; dir = posix.dirname(dir)) known.add(dir);
}

let checkedReferences = 0;

function exists(fromFile, target) {
  const clean = decodeURIComponent(target.split(/[?#]/)[0]).replace(/\/$/, "");
  if (!clean) return true;
  return known.has(posix.normalize(clean)) || known.has(posix.normalize(posix.join(posix.dirname(fromFile), clean)));
}

// 1. Rutas y enlaces en Markdown.
for (const file of files.filter((f) => f.endsWith(".md"))) {
  const rel = file;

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

const skills = files.filter((file) => /^\.agents\/skills\/[^/]+\/SKILL\.md$/.test(file));

if (errors.length > 0) {
  console.error(`La documentación tiene ${errors.length} problema(s):`);
  for (const error of errors) console.error(`  ${error}`);
  process.exitCode = 1;
} else {
  console.log(
    `Documentación correcta: ${checkedReferences} rutas y enlaces comprobados, AGENTS.md con su CLAUDE.md, colores solo en los tokens, cinco agentes y ${skills.length} skills iguales para Claude Code y Codex.`,
  );
}

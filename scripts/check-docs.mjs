// Comprueba la documentación para agentes y el contrato de diseño:
//   1. Las rutas citadas entre comillas invertidas y los enlaces relativos existen.
//   2. Cada AGENTS.md tiene al lado un CLAUDE.md que solo contiene «@AGENTS.md».
//   3. Los CSS de la web no escriben colores a mano: solo web/app/tokens.css los define.
//
// Uso, desde la raíz: node scripts/check-docs.mjs

import { existsSync, readdirSync, readFileSync, statSync } from "node:fs";
import { dirname, join, relative, sep } from "node:path";
import { fileURLToPath } from "node:url";

const root = join(dirname(fileURLToPath(import.meta.url)), "..");

// Carpetas que no se recorren: dependencias, compilados y copias de otras sesiones.
const SKIPPED_DIRS = new Set([".git", "node_modules", ".next", "bin", "obj", "worktrees"]);

// Documentos externos que se conservan tal cual (el calendario cita rutas previstas).
const EXTERNAL_DOCS = new Set(["Calendario_Claude_Code_Transparencia.md"]);

// Archivos locales que no se suben a Git, pero que la documentación nombra a propósito.
const LOCAL_ONLY = new Set(["web/.env.local"]);

const PATH_LIKE = /^[A-Za-z0-9_.][A-Za-z0-9_.\-/[\]]*$/;
const CSS_COLOR = /#[0-9a-fA-F]{3,8}\b|\b(?:rgba?|hsla?)\(/;

function toPosix(path) {
  return path.split(sep).join("/");
}

function walk(dir, files = []) {
  for (const name of readdirSync(dir)) {
    if (SKIPPED_DIRS.has(name)) continue;
    const path = join(dir, name);
    if (statSync(path).isDirectory()) walk(path, files);
    else files.push(path);
  }
  return files;
}

const files = walk(root);
const errors = [];
let checkedReferences = 0;

function exists(fromFile, target) {
  const clean = decodeURIComponent(target.split(/[?#]/)[0]).replace(/\/$/, "");
  if (!clean) return true;
  return existsSync(join(root, clean)) || existsSync(join(dirname(fromFile), clean));
}

// 1. Rutas y enlaces en Markdown.
for (const file of files.filter((f) => f.endsWith(".md"))) {
  const rel = toPosix(relative(root, file));
  if (EXTERNAL_DOCS.has(rel)) continue;

  let inFence = false;
  readFileSync(file, "utf8").split(/\r?\n/).forEach((line, index) => {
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
for (const file of files.filter((f) => f.endsWith(`${sep}AGENTS.md`) || toPosix(relative(root, f)) === "AGENTS.md")) {
  const claude = join(dirname(file), "CLAUDE.md");
  const rel = toPosix(relative(root, claude));
  if (!existsSync(claude)) errors.push(`${rel}: falta (debe contener solo @AGENTS.md)`);
  else if (readFileSync(claude, "utf8").trim() !== "@AGENTS.md") errors.push(`${rel}: debe contener solo @AGENTS.md`);
}

// 3. Colores solo en los tokens.
for (const file of files.filter((f) => f.endsWith(".css"))) {
  const rel = toPosix(relative(root, file));
  if (!rel.startsWith("web/") || rel === "web/app/tokens.css") continue;
  readFileSync(file, "utf8").split(/\r?\n/).forEach((line, index) => {
    if (CSS_COLOR.test(line)) errors.push(`${rel}:${index + 1}: color escrito a mano; usa un token de web/app/tokens.css`);
  });
}

if (errors.length > 0) {
  console.error(`La documentación tiene ${errors.length} problema(s):`);
  for (const error of errors) console.error(`  ${error}`);
  process.exitCode = 1;
} else {
  console.log(`Documentación correcta: ${checkedReferences} rutas y enlaces comprobados, AGENTS.md con su CLAUDE.md y colores solo en los tokens.`);
}

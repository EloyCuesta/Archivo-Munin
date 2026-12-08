// Prepara la muestra de un lote de diputados del Congreso (D-26) a partir del lote completo.
// De cada fichero de diputados toma la primera fila de cada grupo parlamentario y quita la
// columna BIOGRAFIA. Los ficheros vienen por orden alfabético de apellidos. Del buscador toma
// las filas de esos diputados. Escribe un lote.json con los nombres nuevos y las mismas URL y
// fechas. Con el mismo lote completo, la muestra sale igual.
//
// Uso, desde la raíz:
//   node scripts/muestra-diputados.mjs carpeta-del-lote-completo carpeta-de-la-muestra

import { mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { join } from "node:path";

const [source, target] = process.argv.slice(2);
if (!source || !target) {
  console.error("Uso: node scripts/muestra-diputados.mjs carpeta-del-lote-completo carpeta-de-la-muestra");
  process.exit(1);
}

const SAMPLE_NAMES = {
  active: "DiputadosActivos.json",
  left: "DiputadosDeBaja.json",
  search: "BusquedaDiputados.json",
};

const readJson = (folder, name) => JSON.parse(readFileSync(join(folder, name), "utf8").replace(/^﻿/, ""));

const batch = readJson(source, "lote.json");
const fileOf = (kind) => {
  const file = batch.files?.find((f) => f.kind === kind);
  if (!file) {
    console.error(`lote.json no tiene el fichero «${kind}».`);
    process.exit(1);
  }
  return file;
};

// La primera fila de cada grupo, en el orden del fichero.
function firstPerGroup(rows) {
  const seen = new Set();
  const picked = [];
  for (const row of rows) {
    if (!seen.has(row.GRUPOPARLAMENTARIO)) {
      seen.add(row.GRUPOPARLAMENTARIO);
      picked.push(row);
    }
  }
  return picked;
}

// Las demás columnas, tal cual y en su orden.
const withoutBiography = ({ BIOGRAFIA: _biography, ...row }) => row;

const activeRows = readJson(source, fileOf("active").path);
const leftRows = readJson(source, fileOf("left").path);
const searchRows = readJson(source, fileOf("search").path).data;
const active = firstPerGroup(activeRows).map(withoutBiography);
const left = firstPerGroup(leftRows).map(withoutBiography);

// Lo que comparten una fila de los ficheros y una del buscador, como en el importador.
const key = (name, constituency, registeredOn) => `${name}|${constituency}|${registeredOn}`;
const wanted = new Set([...active, ...left].map((r) => key(r.NOMBRE, r.CIRCUNSCRIPCION, r.FECHAALTA)));
const search = searchRows.filter((r) => wanted.has(key(r.apellidosNombre, r.nombreCircunscripcion, r.fchAlta)));

const notes = {
  active: `La primera fila de cada grupo parlamentario del fichero original (${active.length} de ${activeRows.length}), sin la columna BIOGRAFIA. Lo demás, tal cual.`,
  left: `La primera fila de cada grupo parlamentario del fichero original (${left.length} de ${leftRows.length}), sin la columna BIOGRAFIA. Lo demás, tal cual.`,
  search: `Las filas del buscador de esos ${active.length + left.length} diputados (${search.length} de ${searchRows.length}), tal cual.`,
};

const sample = {
  institution: batch.institution,
  legislature: batch.legislature,
  accessedOn: batch.accessedOn,
  note: "Muestra del lote completo, preparada con scripts/muestra-diputados.mjs. Ver LEEME.md.",
  files: batch.files.map((file) => ({ ...file, path: SAMPLE_NAMES[file.kind], note: notes[file.kind] })),
};

mkdirSync(target, { recursive: true });
const write = (name, value) => writeFileSync(join(target, name), `${JSON.stringify(value, null, 2)}\n`);
write(SAMPLE_NAMES.active, active);
write(SAMPLE_NAMES.left, left);
write(SAMPLE_NAMES.search, { data: search });
write("lote.json", sample);

console.log(
  `Muestra en ${target}: ${active.length} diputados en activo, ${left.length} de baja y ${search.length} filas del buscador.`,
);

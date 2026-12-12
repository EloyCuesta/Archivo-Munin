import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";

const root = new URL("../datos/cantabria/parlamento/xi/", import.meta.url);
const read = (path) => readFileSync(new URL(path, root), "utf8");
const sample = JSON.parse(read("citas-piloto/citas.json"));
const { groups, institution } = JSON.parse(read("grupos/lote.json"));
const directory = JSON.parse(read("diputados/lote.json"));
const rows = read("diputados/" + directory.file).trimEnd().split(/\r?\n/).slice(1)
  .map((row) => row.split("\t"));

test("CAN06 cubre una vez cada grupo de la XI con perfiles del directorio", () => {
  assert.equal(sample.institution, institution);
  assert.equal(sample.institution, directory.institution);
  assert.equal(sample.legislature, directory.legislature.number);
  assert.deepEqual(sample.statements.map((s) => s.group).sort(), groups.map((g) => g.name).sort());
  assert.equal(new Set(sample.statements.map((s) => s.profile)).size, groups.length);
  for (const { profile, fullName } of sample.statements) {
    const matches = rows.filter(([id]) => id === profile);
    assert.equal(matches.length, 1, profile);
    const [, , name, , start] = matches[0];
    assert.equal(name.split(", ").reverse().join(" "), fullName);
    assert.ok(start && start <= sample.statedOn, profile);
  }
});

test("CAN06 conserva los datos de la sesión, el contexto y los cortes", () => {
  assert.equal(sample.statedOn, "2025-06-23");
  assert.equal(sample.source.publishedOn, sample.statedOn);
  assert.ok(sample.source.accessedOn >= sample.statedOn);
  assert.equal(new URL(sample.source.url).origin, "https://parlamento-cantabria.es");
  assert.equal(sample.proceeding, "11L/4300-0279");
  for (const { text, reference } of sample.statements) {
    assert.match(text, /^\[…\] \S.*\S \[…\]$/u);
    assert.match(reference, /^Pág\. \d+, punto 7 \(11L\/4300-0279\)\. .+$/);
    assert.ok(reference.length <= 200);
  }
});

// Texto local de las siete páginas del punto 7, con sus saltos de página.
const speakers = {
  "11l-iglesias-iglesias-mario": "IGLESIAS IGLESIAS",
  "11l-blanco-torcal-armando-antonio": "BLANCO TORCAL",
  "11l-hernando-garcia-pedro-jose": "HERNANDO GARCÍA",
  "11l-gandara-porres-rafael-de-la": "DE LA GÁNDARA PORRES",
};
const file = process.env.CAN06_DIARIO_TXT;
test("cada fragmento aparece en la página y el turno indicados", {
  skip: file ? false : "Falta el texto local del Diario (CAN06_DIARIO_TXT)",
}, () => {
  const pages = readFileSync(file, "utf8").split("\f").map((p) => p.replace(/\s+/gu, " "));
  assert.ok(pages[0].includes("[" + sample.proceeding + "]"));
  for (const { profile, group, text, reference } of sample.statements) {
    const number = reference.match(/^Pág\. (\d+),/)[1];
    const page = pages.find((p) => p.includes("Página " + number));
    assert.ok(page, reference);
    const label = "EL SR. " + speakers[profile] + ":";
    const start = page.indexOf(label);
    assert.ok(start >= 0, label);
    const calls = [...page.slice(0, start).matchAll(/por el Grupo (?:Parlamentario )?(\w+),? tiene la palabra/gi)];
    assert.equal(calls.at(-1)?.[1].toLowerCase(), group.split(" ").at(-1).toLowerCase());
    const turn = page.slice(start + label.length).split(/ (?:EL SR\.|LA SRA\.) /)[0];
    assert.ok(turn.includes(text.slice(4, -4)), profile + " · " + reference);
  }
});

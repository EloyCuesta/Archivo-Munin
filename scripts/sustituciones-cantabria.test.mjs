import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";

const root = new URL("../datos/cantabria/parlamento/xi/", import.meta.url);
const read = (path) => readFileSync(new URL(path, root), "utf8");
const record = JSON.parse(read("sustituciones/11l-8400-0014.json"));
const { outgoing, incoming } = record;
const { resignation } = outgoing;
const { proclamation, appointments } = incoming;
const directory = JSON.parse(read("diputados/lote.json"));
const groups = JSON.parse(read("grupos/lote.json"));
const [header, ...rows] = read("diputados/" + directory.file).trimEnd().split(/\r?\n/);
const columns = header.split("\t");

function deputy(profile) {
  const matches = rows.map((row) => row.split("\t")).filter(([id]) => id === profile);
  assert.equal(matches.length, 1, "Se esperaba una ficha para " + profile);
  return Object.fromEntries(columns.map((key, index) => [key, matches[0][index]]));
}

test("11L/8400-0014 vincula las dos fichas de la XI y la lista documentada", () => {
  assert.equal(record.institution, directory.institution);
  assert.equal(record.legislature, directory.legislature.number);
  assert.equal(deputy(outgoing.profile).nombre_directorio, "Igual Ortiz, Gema");
  assert.equal(deputy(incoming.profile).nombre_directorio, "Blanco Fomperosa, José Luis");
  assert.equal(groups.institution, record.institution);
  const group = groups.groups.find((item) => item.name === appointments.group.name);
  assert.ok(group && group.startsOn <= appointments.group.startsOn);
  assert.ok(!group.endsOn || appointments.group.startsOn <= group.endsOn);
  assert.ok(group.parties.some((party) => party.name === proclamation.electoralList));
});

test("el registro, la Mesa y el BOPCA no acreditan el fin del cargo de Gema Igual", () => {
  assert.equal(resignation.file, "11L/8400-0013");
  assert.equal(resignation.registeredOn, "2026-11-03");
  assert.equal(resignation.boardAcknowledgedOn, "2026-11-04");
  assert.equal(resignation.bulletin.publishedOn, "2026-11-05");
  assert.equal(outgoing.endsOn, null);
});

test("el alta de Blanco en el Pleno precede al grupo y a la publicación", () => {
  assert.equal(proclamation.file, "11L/8400-0014");
  assert.equal(proclamation.decidedOn, "2026-11-09");
  assert.equal(proclamation.plenaryAcknowledgedOn, "2026-11-09");
  assert.equal(appointments.plenary.startsOn, "2026-11-09");
  assert.equal(appointments.plenary.startsOn, deputy(incoming.profile).alta_pleno);
  assert.equal(appointments.group.startsOn, "2026-11-10");
  assert.equal(proclamation.bulletin.publishedOn, "2026-11-16");
});

test("cada hecho remite a su fuente parlamentaria y a una referencia", () => {
  const base = "https://parlamento-cantabria.es/";
  assert.equal(appointments.url, base + "informacion-general/composicion/" + incoming.profile);
  assert.equal(resignation.url, base + "actividad/tramitacion/expediente-no-11l8400-0013");
  assert.match(resignation.reference, /1115654/);
  assert.match(appointments.plenary.reference, /Cargos, Pleno/);
  assert.ok(appointments.group.reference.includes(appointments.group.name));
  for (const [act, path, page] of [
    [resignation, "11L-8400-0013", "19613"],
    [proclamation, "11L8400-0014", "19713"],
  ]) {
    assert.equal(act.bulletin.url, base + "sites/default/files/bop-capitulos/" + path + "-1_firmado.pdf");
    assert.ok(act.bulletin.reference.includes(page));
    assert.ok(act.bulletin.publishedOn <= record.accessedOn);
  }
  assert.equal(new Date(record.accessedOn).toISOString().slice(0, 10), record.accessedOn);
});

import test from "node:test";
import { readFileSync } from "node:fs";
import assert from "node:assert/strict";

const samples = JSON.parse(readFileSync(new URL("../datos/congreso/xv/posiciones.json", import.meta.url), "utf8"));

test("los dos programas del 23J documentan vivienda durante el mismo periodo", () => {
  assert.deepEqual(samples.map((s) => s.shortName), ["PP", "PSOE"]);
  for (const { name, shortName, input } of samples) {
    assert.equal(input.topic, "vivienda");
    assert.equal(input.startsOn, "2023-07-01");
    assert.equal(input.endsOn, "2023-07-31");
    assert.equal(input.electionOn, "2023-07-23");
    assert.equal(input.programme.publisher, name);
    assert.equal(new URL(input.programme.url).hostname, "www." + shortName.toLowerCase() + ".es");
    assert.ok(input.reference && input.programme.accessedOn >= input.electionOn);
  }
});

// Solo lecturas sin sesión. Se ejecuta cuando hay una API local con la muestra revisada.
const url = process.env.MUNIN_TEST_API;
test("cada propuesta conserva autor, referencia y original sin exponer el historial", { skip: !url }, async () => {
  const panel = await fetch(new URL("/panel/policies", url));
  assert.equal(panel.status, 401);
  const response = await fetch(new URL("/policies", url));
  assert.equal(response.status, 200);
  const rows = await response.json();
  for (const { name, input } of samples) {
    const row = rows.find((p) => p.author === name && p.summary === input.summary);
    assert.ok(row, name);
    assert.equal(row.kind, "programme");
    assert.equal(row.url, input.programme.url);
    assert.equal(row.reference, input.reference);
    assert.equal(row.date, input.electionOn);
    assert.equal(row.topic, input.topic);
    assert.equal(row.startsOn, input.startsOn);
    assert.equal(row.endsOn, input.endsOn);
    assert.equal("history" in row, false);
  }
});

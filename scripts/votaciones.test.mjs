import { readFileSync } from "node:fs";
import test from "node:test";
import assert from "node:assert/strict";

const read = (file) => JSON.parse(readFileSync(new URL("../datos/congreso/xv/" + file, import.meta.url), "utf8"));
const sample = read("votaciones.json");
const directory = read("muestra/BusquedaDiputados.json").data;

test("cada voto corresponde a un único código de la XV y coincide con el escrutinio revisado", () => {
  const results = {
    "rodalies-puntualidad": { 160: "Yes", 317: "Abstain", 64: "Yes" },
    "andalucia-cercanias": { 160: "Yes", 317: "Yes", 64: "Abstain" },
    "andalucia-corredores": { 160: "Yes", 317: "Abstain", 64: "No" },
  };
  assert.equal(new Set(sample.map((v) => v.url)).size, 3);
  assert.deepEqual(sample.map((v) => v.slug).sort(), Object.keys(results).sort());
  for (const item of sample) {
    assert.equal(item.votes.length, 3);
    assert.deepEqual(Object.fromEntries(item.votes.map((b) => [b.code, b.result])), results[item.slug]);
    assert.ok(item.url.includes("/Leg15/") && item.url.includes("/" + item.votedOn.replaceAll("-", "") + "/"));
    for (const vote of item.votes) {
      const rows = directory.filter((p) => p.idLegislatura === 15 && String(p.codParlamentario) === vote.code);
      assert.equal(rows.length, 1);
      assert.equal(rows[0].nombre + " " + rows[0].apellidos, vote.name);
    }
  }
});

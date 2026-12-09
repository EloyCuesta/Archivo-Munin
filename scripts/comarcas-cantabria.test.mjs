// Pruebas de la agrupación comarcal y la unión con la cartografía (MUN02).
// Uso, desde la raíz: node --test scripts/comarcas-cantabria.test.mjs

import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { join } from "node:path";
import { test } from "node:test";
import { fileURLToPath } from "node:url";

import { ESTADOS, asignar, ejecutar, leerCartografia, normalizar, revisarGeometria } from "./comarcas-cantabria.mjs";

const root = join(fileURLToPath(import.meta.url), "..", "..");

const catalogo = [
  { codigo: "39001", nombre: "Alfa" },
  { codigo: "39002", nombre: "Astillero, El" },
  { codigo: "39003", nombre: "Castro-Urdiales" },
];

const cuadrado = (x, y, lado = 1) => ({
  type: "Polygon",
  coordinates: [[[x, y], [x + lado, y], [x + lado, y + lado], [x, y + lado], [x, y]]],
});

const unidad = (codigoNacional, nombre, geometry, nivel = "Municipio") => ({
  type: "Feature",
  geometry,
  properties: {
    nationalCode: codigoNacional,
    nationalLevelName: { LocalisedCharacterString: nivel },
    name: { GeographicalName: { spelling: { SpellingOfName: { text: nombre } } } },
  },
});

const lote = { province: "39", nonMunicipal: [] };
const provincia = unidad("34063900000", "Cantabria", cuadrado(0, 0, 3), "Provincia");
const coleccion = (...features) => ({ type: "FeatureCollection", features: [provincia, ...features] });
// Tres franjas que cubren la provincia de 3×3.
const franja = (i) => ({
  type: "Polygon",
  coordinates: [[[i, 0], [i + 1, 0], [i + 1, 3], [i, 3], [i, 0]]],
});
const completa = [
  unidad("34063939001", "Alfa", franja(0)),
  unidad("34063939002", "El Astillero", franja(1)),
  unidad("34063939003", "Castro-Urdiales", franja(2)),
];

const agrupacion = (listaB, extra = {}) => ({
  groups: [
    { id: "norte", name: "Norte" },
    { id: "sur", name: "Sur" },
  ],
  sources: [
    { id: "a", equivalences: { N: "norte", S: "sur" }, lists: { N: ["Alfa", "El Astillero"], S: ["Castro Urdiales"] } },
    { id: "b", ...listaB },
  ],
  reviews: {},
  ...extra,
});

test("normalizar quita tildes, guiones y pone delante el artículo pospuesto", () => {
  assert.equal(normalizar("Astillero, El"), normalizar("El Astillero"));
  assert.equal(normalizar("Castro-Urdiales"), normalizar("Castro Urdiales"));
  assert.equal(normalizar("Valdeprado del Río"), normalizar("Valdeprado del Rio"));
});

test("la cartografía completa se une por código como texto, sin errores", () => {
  const r = leerCartografia(lote, coleccion(...completa), catalogo);
  assert.deepEqual(r.errores, []);
  assert.deepEqual([...r.porCodigo.keys()].sort(), ["39001", "39002", "39003"]);
});

test("un código duplicado, uno sin polígono y uno ajeno al catálogo son errores", () => {
  const r = leerCartografia(
    lote,
    coleccion(completa[0], unidad("34063939001", "Alfa", franja(1)), unidad("34063939099", "Otro", franja(2))),
    catalogo,
  );
  assert.ok(r.errores.some((e) => e.includes("39001 ya tiene otro polígono")));
  assert.ok(r.errores.some((e) => e.startsWith("39002") && e.includes("sin polígono")));
  assert.ok(r.errores.some((e) => e.startsWith("39003") && e.includes("sin polígono")));
  assert.ok(r.errores.some((e) => e.startsWith("39099") && e.includes("sin municipio en el catálogo")));
});

test("una unidad sin código INE se rechaza si lote.json no la declara", () => {
  const r = leerCartografia(lote, coleccion(...completa, unidad("34063953072", "Comunidad", franja(0))), catalogo);
  assert.ok(r.errores.some((e) => e.includes("sin declarar en lote.json")));
  const declarada = { ...lote, nonMunicipal: [{ nationalCode: "34063953072", name: "Comunidad" }] };
  const r2 = leerCartografia(declarada, coleccion(...completa, unidad("34063953072", "Comunidad", cuadrado(0, 0, 0.001))), catalogo);
  assert.equal(r2.otros.length, 1);
});

test("un hueco o un solape entre municipios descuadra el área de la provincia", () => {
  const hueco = coleccion(completa[0], completa[1], unidad("34063939003", "Castro-Urdiales", cuadrado(2, 0, 1)));
  assert.ok(leerCartografia(lote, hueco, catalogo).errores.some((e) => e.includes("posibles huecos o solapes")));
});

test("las geometrías abiertas, cortas o con coordenadas no válidas se rechazan", () => {
  assert.match(revisarGeometria({ type: "Polygon", coordinates: [[[0, 0], [1, 0], [1, 1], [0, 1]]] }).problemas[0], /no está cerrado/);
  assert.match(revisarGeometria({ type: "Polygon", coordinates: [[[0, 0], [1, 1], [0, 0]]] }).problemas[0], /menos de 4/);
  assert.match(revisarGeometria({ type: "Polygon", coordinates: [[[0, 0], [1, "x"], [1, 1], [0, 0]]] }).problemas[0], /no válida/);
  assert.match(revisarGeometria({ type: "Point", coordinates: [0, 0] }).problemas[0], /Polygon o MultiPolygon/);
  assert.match(revisarGeometria({ type: "Polygon", coordinates: [[[0, 0], [1, 0], [2, 0], [0, 0]]] }).problemas[0], /área nula/);
});

test("si las fuentes coinciden, se asigna; si no, queda pendiente y sin comarca", () => {
  const r = asignar(
    agrupacion({ equivalences: { N: "norte", Otra: null }, lists: { N: ["Alfa", "Castro-Urdiales"], Otra: ["Astillero, El"] } }),
    catalogo,
  );
  assert.deepEqual(r.errores, []);
  const por = Object.fromEntries(r.filas.map((f) => [f.codigo, f]));
  assert.equal(por["39001"].comarca, "norte");
  assert.equal(por["39001"].estado, ESTADOS.contrastada);
  assert.equal(por["39002"].comarca, null); // la otra fuente no tiene equivalente
  assert.equal(por["39002"].estado, ESTADOS.pendiente);
  assert.equal(por["39003"].comarca, null); // las fuentes discrepan
  assert.equal(por["39003"].estado, ESTADOS.pendiente);
});

test("una revisión con evidencia resuelve un pendiente; sin evidencia, es un error", () => {
  const b = { equivalences: { N: "norte", Otra: null }, lists: { N: ["Alfa", "Castro-Urdiales"], Otra: ["Astillero, El"] } };
  const revisada = asignar(
    agrupacion(b, { reviews: { 39002: { group: "norte", reason: "motivo", decidedOn: "2026-12-09", evidence: ["https://ejemplo.test"] } } }),
    catalogo,
  );
  assert.deepEqual(revisada.errores, []);
  assert.equal(revisada.filas[1].estado, ESTADOS.revisada);
  const sinEvidencia = asignar(agrupacion(b, { reviews: { 39002: { group: "norte" } } }), catalogo);
  assert.ok(sinEvidencia.errores.some((e) => e.includes("evidence")));
});

test("un nombre que no existe, un municipio que falta o uno repetido en una fuente son errores", () => {
  const r = asignar(
    agrupacion({ equivalences: { N: "norte", S: "sur" }, lists: { N: ["Alfa", "Inventado"], S: ["Alfa"] } }),
    catalogo,
  );
  assert.ok(r.errores.some((e) => e.includes("«Inventado» no corresponde")));
  assert.ok(r.errores.some((e) => e.includes("39001 aparece en «N» y en «S»")));
  assert.ok(r.errores.some((e) => e.includes("falta 39002")));
  assert.ok(r.errores.some((e) => e.includes("falta 39003")));
});

test("una etiqueta sin equivalencia declarada es un error", () => {
  const r = asignar(agrupacion({ equivalences: {}, lists: { N: ["Alfa", "Astillero, El", "Castro-Urdiales"] } }), catalogo);
  assert.ok(r.errores.some((e) => e.includes("no tiene equivalencia declarada")));
});

test("la agrupación versionada cubre los 102 municipios y sus derivados están al día", () => {
  const r = ejecutar(join(root, "datos/cantabria/comarcas/v1"));
  assert.deepEqual(r.errores, []);
  assert.equal(r.asignacion.filas.length, 102);
  assert.equal(new Set(r.asignacion.filas.map((f) => f.codigo)).size, 102);
  assert.ok(r.asignacion.filas.every((f) => /^39\d{3}$/.test(f.codigo)));
  assert.ok(r.asignacion.filas.every((f) => (f.comarca === null) === (f.estado === ESTADOS.pendiente)));
  const geojson = JSON.parse(r.geojson);
  const codigos = geojson.features.map((f) => f.properties.codigo_ine).filter((c) => c !== null);
  assert.equal(codigos.length, 102);
  assert.ok(codigos.every((c) => typeof c === "string"));
  const carpeta = join(root, "datos/cantabria/comarcas/v1");
  assert.equal(readFileSync(join(carpeta, "municipios.csv"), "utf8"), r.csv);
  assert.equal(readFileSync(join(carpeta, "municipios.geojson"), "utf8"), r.geojson);
});

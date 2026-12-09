// Agrupación comarcal editorial y cartografía municipal de Cantabria (MUN02).
//
// Une tres cosas por el código INE, siempre como texto de cinco cifras:
//   - el catálogo de municipios del INE de MUN01 (datos/ine/municipios/AAAA),
//   - los polígonos municipales del IGN (datos/ign/unidades-administrativas/FECHA),
//   - la agrupación editorial (datos/cantabria/comarcas/vN/agrupacion.json), que copia
//     tal cual las listas de sus fuentes; el script asigna, nadie lo hace a mano.
//
// Uso, desde la raíz:
//   node scripts/comarcas-cantabria.mjs comprobar [carpeta]   Comprueba todo y que los
//       derivados guardados son los que salen de las fuentes. No escribe nada.
//   node scripts/comarcas-cantabria.mjs preparar [carpeta]    Lo mismo y, si no hay
//       errores, escribe municipios.csv y municipios.geojson en la carpeta.
// Carpeta por defecto: datos/cantabria/comarcas/v1. Salida 0 si todo cuadra, 1 si no.
// Procedimiento y límites: docs/municipios.md, «Agrupación comarcal y cartografía».

import { createHash } from "node:crypto";
import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";
import { inflateRawSync } from "node:zlib";

const root = join(dirname(fileURLToPath(import.meta.url)), "..");

export const ESTADOS = Object.freeze({
  contrastada: "contrastada",
  revisada: "revisada",
  pendiente: "pendiente_revision",
});

const DECIMALES = 6; // ~0,1 m: más que la precisión de la escala 1:25.000 de origen.
const TOLERANCIA_AREA = 0.005; // Diferencia relativa admitida entre la provincia y la suma de sus partes.

// ---------------------------------------------------------------- utilidades

const sha256 = (buffer) => createHash("sha256").update(buffer).digest("hex");

const leerJson = (ruta) => JSON.parse(readFileSync(ruta, "utf8"));

/** Forma comparable de un nombre: sin tildes ni mayúsculas, guiones como espacios y el artículo pospuesto del INE delante. */
export function normalizar(nombre) {
  let n = nombre.normalize("NFD").replace(/\p{M}/gu, "").toLowerCase();
  n = n.replace(/[-‐–]/g, " ").replace(/\s+/g, " ").trim();
  const pospuesto = n.match(/^(.*), (el|la|los|las)$/);
  if (pospuesto) n = `${pospuesto[2]} ${pospuesto[1]}`;
  return n;
}

function desescaparXml(texto) {
  return texto
    .replace(/&lt;/g, "<")
    .replace(/&gt;/g, ">")
    .replace(/&quot;/g, '"')
    .replace(/&apos;/g, "'")
    .replace(/&#(\d+);/g, (_, d) => String.fromCodePoint(Number(d)))
    .replace(/&#x([0-9a-f]+);/gi, (_, h) => String.fromCodePoint(parseInt(h, 16)))
    .replace(/&amp;/g, "&");
}

// ---------------------------------------------------------------- catálogo del INE (MUN01)

/** Lee los ficheros de un .zip (un .xlsx lo es) con la biblioteca estándar. */
function leerZip(buffer) {
  let fin = -1;
  for (let i = buffer.length - 22; i >= Math.max(0, buffer.length - 65557); i--) {
    if (buffer.readUInt32LE(i) === 0x06054b50) {
      fin = i;
      break;
    }
  }
  if (fin < 0) throw new Error("no es un fichero zip");
  const entradas = buffer.readUInt16LE(fin + 10);
  let p = buffer.readUInt32LE(fin + 16);
  const ficheros = new Map();
  for (let e = 0; e < entradas; e++) {
    if (buffer.readUInt32LE(p) !== 0x02014b50) throw new Error("directorio del zip dañado");
    const metodo = buffer.readUInt16LE(p + 10);
    const comprimido = buffer.readUInt32LE(p + 20);
    const largoNombre = buffer.readUInt16LE(p + 28);
    const largoExtra = buffer.readUInt16LE(p + 30);
    const largoComentario = buffer.readUInt16LE(p + 32);
    const local = buffer.readUInt32LE(p + 42);
    const nombre = buffer.toString("utf8", p + 46, p + 46 + largoNombre);
    const inicio = local + 30 + buffer.readUInt16LE(local + 26) + buffer.readUInt16LE(local + 28);
    const datos = buffer.subarray(inicio, inicio + comprimido);
    ficheros.set(nombre, () => (metodo === 8 ? inflateRawSync(datos) : metodo === 0 ? datos : null));
    p += 46 + largoNombre + largoExtra + largoComentario;
  }
  return ficheros;
}

/** Devuelve los municipios de la provincia del lote de MUN01: [{ codigo, nombre }], por código. */
export function leerCatalogo(carpeta) {
  const lote = leerJson(join(carpeta, "lote.json"));
  const xlsx = readFileSync(join(carpeta, lote.file.path));
  if (sha256(xlsx) !== lote.file.sha256) throw new Error(`${lote.file.path}: el SHA-256 no es el de lote.json`);

  const zip = leerZip(xlsx);
  const xml = (ruta) => {
    const leer = zip.get(ruta);
    if (!leer) throw new Error(`${lote.file.path}: falta ${ruta}`);
    return leer().toString("utf8");
  };
  const compartidas = [...xml("xl/sharedStrings.xml").matchAll(/<si>([\s\S]*?)<\/si>/g)].map(([, si]) =>
    desescaparXml([...si.matchAll(/<t[^>]*>([\s\S]*?)<\/t>/g)].map((t) => t[1]).join("")),
  );
  const filas = new Map();
  for (const [, n, cuerpo] of xml("xl/worksheets/sheet1.xml").matchAll(/<row[^>]*\br="(\d+)"[^>]*>([\s\S]*?)<\/row>/g)) {
    const celdas = {};
    for (const [, atributos, contenido] of cuerpo.matchAll(/<c\b([^>]*?)(?:\/>|>([\s\S]*?)<\/c>)/g)) {
      const columna = atributos.match(/\br="([A-Z]+)\d+"/)?.[1];
      const tipo = atributos.match(/\bt="(\w+)"/)?.[1];
      if (!columna || contenido === undefined) continue;
      if (tipo === "s") celdas[columna] = compartidas[Number(contenido.match(/<v>(\d+)<\/v>/)?.[1])];
      else if (tipo === "inlineStr") celdas[columna] = desescaparXml(contenido.replace(/<[^>]+>/g, ""));
      else celdas[columna] = { numero: contenido.match(/<v>([^<]*)<\/v>/)?.[1] };
    }
    filas.set(Number(n), celdas);
  }

  const cabecera = filas.get(2) ?? {};
  const columna = (nombre) => Object.keys(cabecera).find((c) => cabecera[c] === nombre);
  const [cpro, cmun, nombre] = ["CPRO", "CMUN", "NOMBRE"].map(columna);
  if (!cpro || !cmun || !nombre) throw new Error(`${lote.file.path}: falta la cabecera CPRO, CMUN y NOMBRE en la fila 2`);

  const municipios = [];
  for (const [n, celdas] of filas) {
    if (n < 3 || celdas[cpro] !== lote.province) continue;
    if (typeof celdas[cmun] !== "string" || !/^\d{3}$/.test(celdas[cmun]) || typeof celdas[nombre] !== "string") {
      throw new Error(`${lote.file.path}, fila ${n}: CMUN o NOMBRE no son texto válido`);
    }
    municipios.push({ codigo: `${lote.province}${celdas[cmun]}`, nombre: celdas[nombre] });
  }
  municipios.sort((a, b) => a.codigo.localeCompare(b.codigo));
  if (municipios.length !== lote.expectedCount) {
    throw new Error(`${lote.file.path}: ${municipios.length} municipios de la provincia ${lote.province}; lote.json espera ${lote.expectedCount}`);
  }
  if (new Set(municipios.map((m) => m.codigo)).size !== municipios.length) throw new Error(`${lote.file.path}: códigos repetidos`);
  return { lote, municipios };
}

// ---------------------------------------------------------------- geometría

const rad = (g) => (g * Math.PI) / 180;
const RADIO = 6378137;

/** Área aproximada de un anillo en m² sobre la esfera (método de Chamberlain y Duquette, como turf). */
function areaAnillo(anillo) {
  const n = anillo.length;
  if (n < 3) return 0;
  let area = 0;
  for (let i = 0; i < n; i++) {
    const p1 = anillo[i];
    const p2 = anillo[(i + 1) % n];
    const p3 = anillo[(i + 2) % n];
    area += (rad(p3[0]) - rad(p1[0])) * Math.sin(rad(p2[1]));
  }
  return Math.abs((area * RADIO * RADIO) / 2);
}

const poligonos = (geometria) =>
  geometria.type === "Polygon" ? [geometria.coordinates] : geometria.type === "MultiPolygon" ? geometria.coordinates : null;

export function areaGeometria(geometria) {
  return poligonos(geometria).reduce(
    (total, [exterior, ...huecos]) => total + areaAnillo(exterior) - huecos.reduce((s, h) => s + areaAnillo(h), 0),
    0,
  );
}

/** Problemas de forma de una geometría (vacío si está bien) y su caja [oeste, sur, este, norte]. */
export function revisarGeometria(geometria) {
  const problemas = [];
  const caja = [Infinity, Infinity, -Infinity, -Infinity];
  const lista = geometria && poligonos(geometria);
  if (!lista) return { problemas: [`tipo ${geometria?.type ?? "ausente"}; se espera Polygon o MultiPolygon`], caja };
  if (lista.length === 0) problemas.push("sin polígonos");
  lista.forEach((poligono, ip) => {
    if (!Array.isArray(poligono) || poligono.length === 0) {
      problemas.push(`polígono ${ip}: sin anillos`);
      return;
    }
    poligono.forEach((anillo, ia) => {
      const donde = `polígono ${ip}, anillo ${ia}`;
      if (!Array.isArray(anillo) || anillo.length < 4) {
        problemas.push(`${donde}: menos de 4 posiciones`);
        return;
      }
      for (const punto of anillo) {
        const [x, y] = punto;
        if (punto.length < 2 || !Number.isFinite(x) || !Number.isFinite(y) || Math.abs(x) > 180 || Math.abs(y) > 90) {
          problemas.push(`${donde}: coordenada no válida ${JSON.stringify(punto)}`);
          return;
        }
        caja[0] = Math.min(caja[0], x);
        caja[1] = Math.min(caja[1], y);
        caja[2] = Math.max(caja[2], x);
        caja[3] = Math.max(caja[3], y);
      }
      const [a, z] = [anillo[0], anillo[anillo.length - 1]];
      if (a[0] !== z[0] || a[1] !== z[1]) problemas.push(`${donde}: no está cerrado`);
      if (areaAnillo(anillo) === 0) problemas.push(`${donde}: área nula`);
    });
  });
  return { problemas, caja };
}

/** Redondea las coordenadas y quita los puntos repetidos seguidos que deja el redondeo. */
function redondear(geometria) {
  const f = 10 ** DECIMALES;
  const anillo = (puntos) => {
    const salida = [];
    for (const [x, y] of puntos) {
      const p = [Math.round(x * f) / f, Math.round(y * f) / f];
      const ultimo = salida[salida.length - 1];
      if (!ultimo || ultimo[0] !== p[0] || ultimo[1] !== p[1]) salida.push(p);
    }
    return salida;
  };
  return { type: "MultiPolygon", coordinates: poligonos(geometria).map((p) => p.map(anillo)) };
}

// ---------------------------------------------------------------- cartografía del IGN

/** Clasifica las unidades del IGN: municipios por código INE, territorios sin municipio y la provincia. */
export function leerCartografia(lote, geojson, catalogo) {
  const errores = [];
  const avisos = [];
  const prefijo = `3406${lote.province}`; // España (34), comunidad (06), provincia
  const porCodigo = new Map();
  const otros = [];
  let provincia = null;
  const esperadosOtros = new Map((lote.nonMunicipal ?? []).map((t) => [t.nationalCode, t]));

  if (geojson?.type !== "FeatureCollection" || !Array.isArray(geojson.features)) {
    return { errores: ["la cartografía no es una FeatureCollection"], avisos, porCodigo, otros, provincia };
  }

  for (const [i, f] of geojson.features.entries()) {
    const p = f?.properties ?? {};
    const codigoNacional = p.nationalCode;
    const nivel = p.nationalLevelName?.LocalisedCharacterString;
    const nombre = p.name?.GeographicalName?.spelling?.SpellingOfName?.text;
    const etiqueta = `elemento ${i} (${codigoNacional ?? "sin código"})`;
    if (typeof codigoNacional !== "string" || !codigoNacional.startsWith(prefijo) || codigoNacional.length !== 11) {
      errores.push(`${etiqueta}: código nacional fuera de la provincia ${lote.province}`);
      continue;
    }
    const { problemas, caja } = revisarGeometria(f.geometry);
    for (const problema of problemas) errores.push(`${etiqueta}: ${problema}`);

    if (nivel === "Provincia" && codigoNacional === `${prefijo}00000`) {
      if (provincia) errores.push(`${etiqueta}: provincia repetida`);
      provincia = { feature: f, caja };
      continue;
    }
    if (nivel !== "Municipio") {
      errores.push(`${etiqueta}: nivel «${nivel}» inesperado`);
      continue;
    }
    const codigo = codigoNacional.slice(6);
    if (codigo.startsWith(lote.province)) {
      if (porCodigo.has(codigo)) errores.push(`${etiqueta}: el código INE ${codigo} ya tiene otro polígono`);
      else porCodigo.set(codigo, { feature: f, nombre, caja });
    } else if (esperadosOtros.has(codigoNacional)) {
      const esperado = esperadosOtros.get(codigoNacional);
      if (esperado.name !== nombre) errores.push(`${etiqueta}: se esperaba «${esperado.name}» y es «${nombre}»`);
      otros.push({ feature: f, nombre, codigoNacional, nota: esperado.note, caja });
      esperadosOtros.delete(codigoNacional);
    } else {
      errores.push(`${etiqueta}: unidad «${nombre}» sin código INE de la provincia y sin declarar en lote.json`);
    }
  }
  for (const t of esperadosOtros.values()) errores.push(`lote.json declara ${t.nationalCode} («${t.name}»), que no está en la cartografía`);
  if (!provincia) errores.push(`falta el polígono de la provincia ${lote.province}`);

  const enCatalogo = new Set(catalogo.map((m) => m.codigo));
  for (const m of catalogo) {
    const unidad = porCodigo.get(m.codigo);
    if (!unidad) errores.push(`${m.codigo} ${m.nombre}: sin polígono en la cartografía`);
    else if (normalizar(unidad.nombre ?? "") !== normalizar(m.nombre)) {
      avisos.push(`${m.codigo}: el IGN lo llama «${unidad.nombre}» y el INE «${m.nombre}»`);
    }
  }
  for (const codigo of porCodigo.keys()) {
    if (!enCatalogo.has(codigo)) errores.push(`${codigo}: polígono sin municipio en el catálogo del INE`);
  }

  if (provincia && errores.length === 0) {
    const [o, s, e, n] = provincia.caja;
    const margen = 1e-6;
    for (const [codigo, u] of [...porCodigo, ...otros.map((t) => [t.codigoNacional, t])]) {
      const [uo, us, ue, un] = u.caja;
      if (uo < o - margen || us < s - margen || ue > e + margen || un > n + margen) {
        errores.push(`${codigo}: el polígono se sale de la caja de la provincia`);
      }
    }
    const partes = [...porCodigo.values(), ...otros].reduce((total, u) => total + areaGeometria(u.feature.geometry), 0);
    const total = areaGeometria(provincia.feature.geometry);
    const diferencia = Math.abs(partes - total) / total;
    const resumen = `área de la provincia ${(total / 1e6).toFixed(1)} km²; suma de municipios y territorios sin municipio ${(partes / 1e6).toFixed(1)} km² (diferencia ${(diferencia * 100).toFixed(3)} %)`;
    if (diferencia > TOLERANCIA_AREA) errores.push(`${resumen}: supera el ${TOLERANCIA_AREA * 100} %, posibles huecos o solapes`);
    else avisos.push(resumen);
  }
  return { errores, avisos, porCodigo, otros, provincia };
}

// ---------------------------------------------------------------- agrupación

/** Asigna cada municipio a partir de las listas de las fuentes. Nunca inventa: si no coinciden, queda pendiente. */
export function asignar(agrupacion, catalogo) {
  const errores = [];
  const grupos = new Map((agrupacion.groups ?? []).map((g) => [g.id, g]));
  if (grupos.size !== (agrupacion.groups ?? []).length) errores.push("agrupacion.json: identificadores de comarca repetidos");

  const porNombre = new Map();
  for (const m of catalogo) {
    const clave = normalizar(m.nombre);
    if (porNombre.has(clave)) errores.push(`catálogo: dos municipios se normalizan como «${clave}»`);
    porNombre.set(clave, m.codigo);
  }
  const alias = agrupacion.aliases ?? {};
  for (const [texto, codigo] of Object.entries(alias)) {
    if (!catalogo.some((m) => m.codigo === codigo)) errores.push(`alias «${texto}»: ${codigo} no está en el catálogo`);
  }
  const resolver = (texto) => alias[texto] ?? porNombre.get(normalizar(texto));

  const fuentes = agrupacion.sources ?? [];
  if (fuentes.length < 2) errores.push("agrupacion.json: hacen falta al menos dos fuentes para contrastar");
  // fuente → código → etiqueta de la fuente
  const etiquetas = new Map();
  for (const fuente of fuentes) {
    const porCodigo = new Map();
    for (const [etiqueta, nombres] of Object.entries(fuente.lists ?? {})) {
      if (!(etiqueta in (fuente.equivalences ?? {}))) {
        errores.push(`${fuente.id}: «${etiqueta}» no tiene equivalencia declarada (un id de comarca o null)`);
      } else {
        const destino = fuente.equivalences[etiqueta];
        if (destino !== null && !grupos.has(destino)) errores.push(`${fuente.id}: «${etiqueta}» apunta a «${destino}», que no es una comarca`);
      }
      for (const nombre of nombres) {
        const codigo = resolver(nombre);
        if (!codigo) errores.push(`${fuente.id}, ${etiqueta}: «${nombre}» no corresponde a ningún municipio del catálogo`);
        else if (porCodigo.has(codigo)) {
          errores.push(`${fuente.id}: ${codigo} aparece en «${porCodigo.get(codigo)}» y en «${etiqueta}»`);
        } else porCodigo.set(codigo, etiqueta);
      }
    }
    for (const m of catalogo) if (!porCodigo.has(m.codigo)) errores.push(`${fuente.id}: falta ${m.codigo} ${m.nombre}`);
    etiquetas.set(fuente.id, porCodigo);
  }

  const revisiones = agrupacion.reviews ?? {};
  for (const [codigo, r] of Object.entries(revisiones)) {
    if (!catalogo.some((m) => m.codigo === codigo)) errores.push(`revisión de ${codigo}: no está en el catálogo`);
    if (!grupos.has(r.group)) errores.push(`revisión de ${codigo}: «${r.group}» no es una comarca`);
    if (!r.reason || !r.decidedOn || !Array.isArray(r.evidence) || r.evidence.length === 0) {
      errores.push(`revisión de ${codigo}: necesita reason, decidedOn y al menos una evidence`);
    }
  }

  const filas = catalogo.map((m) => {
    const segun = Object.fromEntries(fuentes.map((f) => [f.id, etiquetas.get(f.id)?.get(m.codigo) ?? ""]));
    const destinos = fuentes.map((f) => f.equivalences?.[segun[f.id]] ?? null);
    let comarca = null;
    let estado = ESTADOS.pendiente;
    if (destinos.every((d) => d !== null && d === destinos[0])) {
      comarca = destinos[0];
      estado = ESTADOS.contrastada;
    } else if (revisiones[m.codigo]) {
      comarca = revisiones[m.codigo].group;
      estado = ESTADOS.revisada;
    }
    return { codigo: m.codigo, nombre: m.nombre, comarca, estado, segun };
  });
  return { errores, filas, grupos, fuentes };
}

// ---------------------------------------------------------------- derivados

const celdaCsv = (v) => (/[",\n]/.test(v) ? `"${v.replace(/"/g, '""')}"` : v);

export function generarCsv(filas, grupos, fuentes) {
  const cabecera = ["codigo_ine", "municipio", "comarca_id", "comarca", "estado", ...fuentes.map((f) => `segun_${f.id}`)];
  const lineas = filas.map((f) =>
    [f.codigo, f.nombre, f.comarca ?? "", f.comarca ? grupos.get(f.comarca).name : "", f.estado, ...fuentes.map((s) => f.segun[s.id])]
      .map(celdaCsv)
      .join(","),
  );
  return `${[cabecera.join(","), ...lineas].join("\n")}\n`;
}

export function generarGeojson(agrupacion, loteCartografia, filas, grupos, cartografia) {
  const features = filas.map((f) => ({
    type: "Feature",
    properties: {
      codigo_ine: f.codigo,
      municipio: f.nombre,
      tipo: "municipio",
      comarca_id: f.comarca,
      comarca: f.comarca ? grupos.get(f.comarca).name : null,
      estado: f.estado,
    },
    geometry: redondear(cartografia.porCodigo.get(f.codigo).feature.geometry),
  }));
  for (const t of [...cartografia.otros].sort((a, b) => a.codigoNacional.localeCompare(b.codigoNacional))) {
    features.push({
      type: "Feature",
      properties: {
        codigo_ine: null,
        municipio: null,
        tipo: "territorio_sin_municipio",
        nombre: t.nombre,
        codigo_ign: t.codigoNacional,
        comarca_id: null,
        comarca: null,
        estado: null,
      },
      geometry: redondear(t.feature.geometry),
    });
  }
  const coleccion = {
    type: "FeatureCollection",
    metadata: {
      agrupacion: `${agrupacion.title}, versión ${agrupacion.version}`,
      aviso: agrupacion.notice,
      geometria: `${loteCartografia.title} (${loteCartografia.publisher}), consulta del ${loteCartografia.accessedOn}, coordenadas en ${loteCartografia.crs} redondeadas a ${DECIMALES} decimales`,
      licencia: loteCartografia.license,
      atribucion: loteCartografia.attribution,
    },
    features,
  };
  return `${JSON.stringify(coleccion)}\n`;
}

// ---------------------------------------------------------------- orden

export function ejecutar(carpetaAgrupacion) {
  const errores = [];
  const avisos = [];
  const agrupacion = leerJson(join(carpetaAgrupacion, "agrupacion.json"));
  const desdeRaiz = (r) => resolve(root, r);

  const { lote: loteCatalogo, municipios } = leerCatalogo(desdeRaiz(agrupacion.catalog));
  const carpetaCartografia = desdeRaiz(agrupacion.cartography);
  const loteCartografia = leerJson(join(carpetaCartografia, "lote.json"));
  const bruto = readFileSync(join(carpetaCartografia, loteCartografia.file.path));
  if (sha256(bruto) !== loteCartografia.file.sha256) {
    throw new Error(`${loteCartografia.file.path}: el SHA-256 no es el de lote.json`);
  }
  if (loteCartografia.province !== loteCatalogo.province) errores.push("el catálogo y la cartografía son de provincias distintas");

  const cartografia = leerCartografia(loteCartografia, JSON.parse(bruto.toString("utf8")), municipios);
  errores.push(...cartografia.errores);
  avisos.push(...cartografia.avisos);

  const asignacion = asignar(agrupacion, municipios);
  errores.push(...asignacion.errores);

  const resultado = {
    agrupacion,
    loteCatalogo,
    loteCartografia,
    municipios,
    cartografia,
    asignacion,
    errores,
    avisos,
    csv: null,
    geojson: null,
  };
  if (errores.length === 0) {
    resultado.csv = generarCsv(asignacion.filas, asignacion.grupos, asignacion.fuentes);
    resultado.geojson = generarGeojson(agrupacion, loteCartografia, asignacion.filas, asignacion.grupos, cartografia);
    // El redondeo no puede dejar un anillo abierto, degenerado o sin área.
    for (const f of JSON.parse(resultado.geojson).features) {
      for (const problema of revisarGeometria(f.geometry).problemas) {
        errores.push(`${f.properties.codigo_ine ?? f.properties.codigo_ign}, tras redondear: ${problema}`);
      }
    }
    if (errores.length) resultado.csv = resultado.geojson = null;
  }
  return resultado;
}

function informar(r) {
  console.log(`Catálogo: ${r.loteCatalogo.title}, ${r.municipios.length} municipios de la provincia ${r.loteCatalogo.province} (SHA-256 correcto).`);
  console.log(
    `Cartografía: ${r.loteCartografia.title}, consulta del ${r.loteCartografia.accessedOn}, SHA-256 correcto; ` +
      `${r.cartografia.porCodigo.size} polígonos municipales, ${r.cartografia.otros.length} territorio(s) sin municipio` +
      `${r.cartografia.otros.length ? ` (${r.cartografia.otros.map((t) => t.nombre).join(", ")})` : ""}.`,
  );
  if (r.asignacion.filas.length) {
    const cuenta = (e) => r.asignacion.filas.filter((f) => f.estado === e).length;
    console.log(
      `Agrupación «${r.agrupacion.title}», versión ${r.agrupacion.version}: ${r.asignacion.grupos.size} comarcas; ` +
        `${cuenta(ESTADOS.contrastada)} contrastadas, ${cuenta(ESTADOS.revisada)} revisadas y ${cuenta(ESTADOS.pendiente)} pendientes de revisión.`,
    );
    for (const g of r.asignacion.grupos.values()) {
      const n = r.asignacion.filas.filter((f) => f.comarca === g.id).length;
      console.log(`  ${g.name}: ${n}`);
    }
    const pendientes = r.asignacion.filas.filter((f) => f.estado === ESTADOS.pendiente);
    if (pendientes.length) {
      console.log("Pendientes de revisión (lo que dice cada fuente):");
      for (const f of pendientes) {
        console.log(`  ${f.codigo} ${f.nombre}: ${r.asignacion.fuentes.map((s) => `${s.id} «${f.segun[s.id]}»`).join(", ")}`);
      }
    }
  }
  for (const a of r.avisos) console.log(`Aviso: ${a}`);
  for (const e of r.errores) console.error(`Error: ${e}`);
}

function main(argumentos) {
  const [orden, carpeta = "datos/cantabria/comarcas/v1"] = argumentos;
  if (orden !== "comprobar" && orden !== "preparar") {
    console.error("Uso: node scripts/comarcas-cantabria.mjs comprobar|preparar [carpeta de la agrupación]");
    return 1;
  }
  const carpetaAgrupacion = resolve(root, carpeta);
  let r;
  try {
    r = ejecutar(carpetaAgrupacion);
  } catch (error) {
    console.error(`Error: ${error.message}`);
    return 1;
  }
  informar(r);
  if (r.errores.length) {
    console.error(`No se ha escrito nada: ${r.errores.length} error(es).`);
    return 1;
  }
  const derivados = { "municipios.csv": r.csv, "municipios.geojson": r.geojson };
  if (orden === "preparar") {
    for (const [nombre, contenido] of Object.entries(derivados)) writeFileSync(join(carpetaAgrupacion, nombre), contenido);
    console.log(`Escritos municipios.csv y municipios.geojson en ${carpeta}.`);
    return 0;
  }
  let distintos = 0;
  for (const [nombre, contenido] of Object.entries(derivados)) {
    const ruta = join(carpetaAgrupacion, nombre);
    if (!existsSync(ruta) || readFileSync(ruta, "utf8") !== contenido) {
      console.error(`Error: ${nombre} no es el que sale de las fuentes; ejecuta «preparar» y revisa el cambio.`);
      distintos++;
    }
  }
  if (distintos === 0) console.log("Los derivados guardados coinciden con las fuentes.");
  return distintos ? 1 : 0;
}

if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href) {
  process.exitCode = main(process.argv.slice(2));
}

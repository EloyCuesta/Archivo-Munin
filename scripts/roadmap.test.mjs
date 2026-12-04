// Pruebas de scripts/roadmap.mjs. Cada prueba trabaja en una copia temporal del script,
// los dos calendarios y los dos JSON, con un estado que fija la propia prueba: no
// dependen del avance real ni tocan el repositorio.
//
// Uso, desde la raíz: node --test scripts/roadmap.test.mjs

import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { cpSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { after, describe, it } from "node:test";
import { fileURLToPath } from "node:url";

const root = fileURLToPath(new URL("..", import.meta.url));
const BETA = "Calendario_Claude_Code_Transparencia.md";
const CANTABRIA = "Calendario_Cantabria.md";
const BETA_JSON = "web/app/roadmap/roadmap.json";
const CANTABRIA_JSON = "web/app/roadmap/cantabria/roadmap.json";
const JSONS = [BETA_JSON, CANTABRIA_JSON];

const work = mkdtempSync(join(tmpdir(), "munin-roadmap-"));
after(() => rmSync(work, { recursive: true, force: true }));
let copies = 0;

// Una copia con T01, T01A, T02 y T03 terminadas, el resto pendiente y los cambios de `states`.
function copy(states = {}) {
  const dir = join(work, String(++copies));
  for (const file of ["scripts/roadmap.mjs", BETA, CANTABRIA, ...JSONS]) {
    mkdirSync(dirname(join(dir, file)), { recursive: true });
    cpSync(join(root, file), join(dir, file));
  }
  const wanted = { T01: "completed", T01A: "completed", T02: "completed", T03: "completed", ...states };
  for (const file of JSONS) {
    const roadmap = JSON.parse(readFileSync(join(dir, file), "utf8"));
    for (const week of roadmap.milestones) {
      for (const task of week.tasks) {
        task.status = wanted[task.id] ?? "pending";
        task.completedOn = task.status === "completed" ? "2026-12-02" : null;
      }
    }
    writeFileSync(join(dir, file), JSON.stringify(roadmap, null, 2) + "\n");
  }
  return dir;
}

function task(dir, id) {
  for (const file of JSONS) {
    for (const week of JSON.parse(readFileSync(join(dir, file), "utf8")).milestones) {
      const found = week.tasks.find((candidate) => candidate.id === id);
      if (found) return found;
    }
  }
  return null;
}

const snapshot = (dir) => JSONS.map((file) => readFileSync(join(dir, file), "utf8")).join("");

// Ejecuta una orden y comprueba su código de salida, su texto y si cambió algún JSON.
function expectRun(dir, args, { code, includes = [], changes }) {
  const before = snapshot(dir);
  const result = spawnSync(process.execPath, [join(dir, "scripts/roadmap.mjs"), ...args], { encoding: "utf8" });
  const out = `${result.stdout}${result.stderr}`;
  assert.equal(result.status, code, out);
  for (const text of includes) assert.ok(out.includes(text), `falta «${text}» en:\n${out}`);
  if (changes !== undefined) assert.equal(snapshot(dir) !== before, changes, `cambio del JSON inesperado:\n${out}`);
  return out;
}

function editCalendar(dir, calendar, edit) {
  const file = join(dir, calendar);
  writeFileSync(file, edit(readFileSync(file, "utf8")));
}

const isRow = (line, id) => line.startsWith(`| ${id} |`);

// Cambia la columna «Depende de» (la tercera) de la fila de una tarea.
function setDependencies(dir, calendar, id, value) {
  editCalendar(dir, calendar, (text) =>
    text.split("\n").map((line) => {
      if (!isRow(line, id)) return line;
      const cells = line.split("|");
      cells[3] = ` ${value} `;
      return cells.join("|");
    }).join("\n"));
}

describe("show", () => {
  it("muestra el estado, las dependencias y el criterio de T04", () => {
    expectRun(copy(), ["show", "T04"], {
      code: 0,
      changes: false,
      includes: [
        "Estado: pendiente",
        "T02    terminada",
        "conserva el grupo que le correspondía en un acto anterior",
        "La necesitan: T05, T06, T10, T16, CAN01",
        "Entregable: Añade institución",
        "Fuera de alcance:",
        "Se puede empezar: node scripts/roadmap.mjs start T04",
      ],
    });
  });

  it("muestra la dependencia de CAN01 en la beta y su bloqueo", () => {
    expectRun(copy(), ["show", "CAN01"], {
      code: 0,
      includes: ["T04    pendiente", "(Beta del Congreso)", "Bloqueada hasta que termine T04."],
    });
  });

  it("acepta identificadores en minúsculas, también T01A", () => {
    expectRun(copy(), ["show", "t01a"], { code: 0, includes: ["T01A · ", "Estado: terminada"] });
  });

  it("falla con un identificador que no existe", () => {
    expectRun(copy(), ["show", "T99"], { code: 1, includes: ["No existe la tarea T99."] });
  });
});

describe("next", () => {
  it("recomienda la primera tarea lista y separa los planes sin modificar estados", () => {
    const out = expectRun(copy({ T04: "completed", T05: "completed", T06: "completed" }), ["next", "beta"], {
      code: 0, changes: false, includes: ["Recomendación: Planifica T07", "T08 espera T07"],
    });
    assert.ok(!out.includes("Piloto de Cantabria"), out);
  });

  it("prioriza retomar una tarea en curso frente a empezar otra", () => {
    expectRun(copy({ T04: "completed", T10: "in_progress" }), ["next"], {
      code: 0, changes: false, includes: ["En curso: T10", "Lista: T05", "Recomendación: Continúa T10", "Recomendación: Planifica CAN01"],
    });
  });

  it("no recomienda abrir otra tarea si la única activa está bloqueada", () => {
    const out = expectRun(copy({ T04: "completed", CAN03: "in_progress" }), ["next", "cantabria"], {
      code: 0, changes: false, includes: ["En curso: CAN03", "faltan CAN02, T05", "resuelve el bloqueo"],
    });
    assert.ok(!out.includes("Recomendación: Planifica"), out);
  });

  it("no sugiere una tarea regional con bloqueos en la beta", () => {
    expectRun(copy(), ["next", "cantabria"], {
      code: 0, changes: false, includes: ["CAN01 espera T04", "No hay tareas listas"],
    });
  });

  it("rechaza un plan desconocido y calendarios inválidos", () => {
    const dir = copy();
    expectRun(dir, ["next", "otro"], { code: 1, changes: false, includes: ["Uso, desde la raíz"] });
    setDependencies(dir, BETA, "T06", "T99");
    expectRun(dir, ["next"], { code: 1, changes: false, includes: ["T06 depende de T99"] });
  });
});

describe("start y complete", () => {
  it("start CAN01 informa del bloqueo mientras T04 está pendiente", () => {
    const dir = copy();
    expectRun(dir, ["start", "CAN01"], {
      code: 1,
      changes: false,
      includes: ["No se puede empezar CAN01", "T04    pendiente", "Termina antes T04."],
    });
    assert.equal(task(dir, "CAN01").status, "pending");
  });

  it("complete T04 falla desde pendiente", () => {
    const dir = copy();
    expectRun(dir, ["complete", "T04"], { code: 1, changes: false, includes: ["No se puede cerrar T04: está pendiente"] });
    assert.equal(task(dir, "T04").status, "pending");
  });

  it("start y complete válidos; repetir complete no cambia nada", () => {
    const dir = copy();
    expectRun(dir, ["start", "T04"], { code: 0, changes: true, includes: ["T04: de pendiente a en curso."] });
    expectRun(dir, ["start", "T04"], { code: 0, changes: false, includes: ["T04 ya estaba en curso"] });
    expectRun(dir, ["complete", "T04"], { code: 0, changes: true, includes: ["T04: de en curso a terminada.", "5 de 25"] });
    assert.match(task(dir, "T04").completedOn, /^\d{4}-\d{2}-\d{2}$/);
    expectRun(dir, ["complete", "T04"], { code: 0, changes: false, includes: ["T04 ya estaba terminada"] });
    expectRun(dir, ["start", "T04"], { code: 1, changes: false, includes: ["T04 ya está terminada"] });
    expectRun(dir, ["start", "CAN01"], { code: 0, changes: true, includes: ["CAN01: de pendiente a en curso."] });
  });

  it("reopen avisa de quien depende de la tarea y complete exige la dependencia otra vez", () => {
    const dir = copy({ T04: "completed", CAN01: "in_progress" });
    expectRun(dir, ["reopen", "T04"], {
      code: 0,
      changes: true,
      includes: ["T04: de terminada a pendiente.", "Aviso: CAN01 está en curso y depende de T04."],
    });
    assert.equal(task(dir, "T04").completedOn, null);
    expectRun(dir, ["check"], { code: 0, includes: ["Aviso: CAN01 está en curso, pero depende de T04, que está pendiente."] });
    expectRun(dir, ["complete", "CAN01"], { code: 1, changes: false, includes: ["No se puede cerrar CAN01", "Termina antes T04"] });
  });

  it("start avisa de otra tarea en curso", () => {
    expectRun(copy({ T07: "in_progress" }), ["start", "T04"], {
      code: 0,
      changes: true,
      includes: ["Aviso: también está en curso T07."],
    });
  });
});

describe("check", () => {
  it("pasa con los calendarios del repositorio", () => {
    const out = expectRun(copy(), ["check"], { code: 0, includes: ["sin referencias rotas ni ciclos"] });
    assert.ok(!out.includes("Aviso"), out);
  });

  it("exige un entregable y un límite explícitos", () => {
    const dir = copy();
    editCalendar(dir, BETA, (text) => text.split("\n").map((line) => {
      if (!isRow(line, "T07")) return line;
      const cells = line.split("|");
      cells[2] = " ";
      cells[5] = " ";
      return cells.join("|");
    }).join("\n"));
    expectRun(dir, ["check"], { code: 1, includes: ["T07 tiene «Entregable» vacío", "T07 tiene «Fuera de alcance» vacío"] });
  });

  it("detecta un ID borrado del calendario", () => {
    const dir = copy();
    editCalendar(dir, BETA, (text) => text.split("\n").filter((line) => !isRow(line, "T05")).join("\n"));
    expectRun(dir, ["check"], {
      code: 1,
      includes: [`T05 está en el JSON y falta en ${BETA}`, "T08 depende de T05, que no existe"],
    });
    expectRun(dir, ["start", "T04"], { code: 1, changes: false, includes: ["No cambia nada"] });
  });

  it("detecta un ID borrado del JSON", () => {
    const dir = copy();
    const roadmap = JSON.parse(readFileSync(join(dir, CANTABRIA_JSON), "utf8"));
    for (const week of roadmap.milestones) week.tasks = week.tasks.filter((candidate) => candidate.id !== "CAN03");
    writeFileSync(join(dir, CANTABRIA_JSON), JSON.stringify(roadmap, null, 2) + "\n");
    expectRun(dir, ["check"], { code: 1, includes: [`CAN03 está en el calendario y falta en ${CANTABRIA_JSON}`] });
  });

  it("detecta una dependencia inexistente", () => {
    const dir = copy();
    setDependencies(dir, BETA, "T06", "T04 (los cargos), T99 (no existe)");
    expectRun(dir, ["check"], { code: 1, includes: ["T06 depende de T99, que no existe en ningún calendario"] });
  });

  it("detecta un ciclo dentro de la beta", () => {
    const dir = copy();
    setDependencies(dir, BETA, "T02", "T03 (ciclo de prueba)");
    expectRun(dir, ["check"], { code: 1, includes: ["T02 → T03 → T02"] });
    expectRun(dir, ["start", "T04"], { code: 1, changes: false, includes: ["Ciclo de dependencias"] });
  });

  it("detecta un ciclo entre los dos planes", () => {
    const dir = copy();
    setDependencies(dir, BETA, "T04", "T02 (personas), CAN01 (ciclo de prueba)");
    expectRun(dir, ["check"], { code: 1, includes: ["T04 → CAN01 → T04"] });
  });

  it("detecta una columna «Depende de» mal escrita", () => {
    const dir = copy();
    setDependencies(dir, CANTABRIA, "CAN02", "T04 T08");
    expectRun(dir, ["check"], { code: 1, includes: ["CAN02 no se entiende «T04 T08»"] });
  });

  it("detecta una tarea en otra semana del calendario", () => {
    const dir = copy();
    editCalendar(dir, BETA, (text) => {
      const lines = text.split("\n");
      const t06 = lines.find((line) => isRow(line, "T06"));
      const rest = lines.filter((line) => line !== t06);
      rest.splice(rest.findIndex((line) => isRow(line, "T09")) + 1, 0, t06);
      return rest.join("\n");
    });
    expectRun(dir, ["check"], { code: 1, includes: [`T06 está en la semana 3 del calendario y en la 2 de ${BETA_JSON}`] });
  });
});

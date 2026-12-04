// Los roadmaps de Archivo Munin. Uso, desde la raíz del repositorio:
//
//   node scripts/roadmap.mjs check         valida los dos planes y muestra su avance
//   node scripts/roadmap.mjs next [beta|cantabria] qué retomar y qué puede empezar
//   node scripts/roadmap.mjs show ID       estado, dependencias y criterio de aceptación de una tarea
//   node scripts/roadmap.mjs start ID      en curso, si sus dependencias están terminadas
//   node scripts/roadmap.mjs complete ID   terminada, si estaba en curso y sus dependencias lo están
//   node scripts/roadmap.mjs reopen ID     de nuevo pendiente
//
// Cada dato tiene una sola fuente. El estado y la fecha de cierre viven en el JSON de la
// web, que solo cambia este script. Las dependencias («Depende de») y el criterio de
// aceptación («Se puede cerrar cuando») viven en la fila de la tarea en su calendario,
// que se edita a mano.

import { access, open, readFile, rename, rm } from "node:fs/promises";
import { relative } from "node:path";
import { fileURLToPath } from "node:url";

const root = fileURLToPath(new URL("..", import.meta.url));

const states = ["pending", "in_progress", "completed"];
const stateLabels = { pending: "pendiente", in_progress: "en curso", completed: "terminada" };
const transitions = { start: "in_progress", complete: "completed", reopen: "pending" };

const usage = [
  "Uso, desde la raíz:",
  "  node scripts/roadmap.mjs check         valida los dos planes y muestra su avance",
  "  node scripts/roadmap.mjs next [beta|cantabria] qué retomar y qué puede empezar",
  "  node scripts/roadmap.mjs show ID       estado, dependencias y criterio de aceptación",
  "  node scripts/roadmap.mjs start ID      en curso, si sus dependencias están terminadas",
  "  node scripts/roadmap.mjs complete ID   terminada, si estaba en curso y sus dependencias lo están",
  "  node scripts/roadmap.mjs reopen ID     de nuevo pendiente",
  "ID: TXX para la beta del Congreso, CANXX para el piloto de Cantabria.",
].join("\n");

// Cada roadmap tiene su calendario, su carpeta en la web y su prefijo de tarea. El prefijo
// del identificador decide qué JSON se cambia: TXX es la beta y CANXX, Cantabria.
const roadmaps = [
  {
    key: "beta",
    name: "Beta del Congreso",
    calendar: "Calendario_Claude_Code_Transparencia.md",
    folder: "roadmap",
    idPattern: /^T\d{2}[A-Z]?$/,
  },
  {
    key: "cantabria",
    name: "Piloto de Cantabria",
    calendar: "Calendario_Cantabria.md",
    folder: "roadmap/cantabria",
    idPattern: /^CAN\d{2}[A-Z]?$/,
  },
];

// Las columnas de las tablas de tareas de los calendarios.
const columns = {
  id: "Tarea",
  request: "Entregable",
  outOfScope: "Fuera de alcance",
  dependsOn: "Depende de",
  criterion: "Se puede cerrar cuando",
};
const requiredColumns = Object.keys(columns);

// «Depende de» es «—» o una lista de identificadores separados por comas, cada uno con
// su motivo entre paréntesis: «T03 (la ficha), T04 (cargos y periodos)».
const dependencyItem = /^\s*((?:CAN|T)\d{2}[A-Z]?)\s*(?:\(([^()]*)\))?\s*(?:,|$)/;
const noDependencies = new Set(["", "—", "-"]);

function todayInSpain() {
  const parts = new Intl.DateTimeFormat("es-ES", {
    timeZone: "Europe/Madrid",
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
  }).formatToParts(new Date());

  return ["year", "month", "day"]
    .map((name) => parts.find((part) => part.type === name).value)
    .join("-");
}

function isDate(value) {
  if (typeof value !== "string" || !/^\d{4}-\d{2}-\d{2}$/.test(value)) {
    return false;
  }
  const date = new Date(`${value}T00:00:00Z`);
  return Number.isFinite(date.getTime()) && date.toISOString().slice(0, 10) === value;
}

function fromRoot(file) {
  return relative(root, file).replaceAll("\\", "/");
}

// --- El estado: el JSON de cada roadmap -------------------------------------------------

async function locateRoadmap(config) {
  const candidates = [
    `../web/app/${config.folder}/roadmap.json`,
    `../web/src/app/${config.folder}/roadmap.json`,
  ];
  const existing = [];

  for (const relativePath of candidates) {
    const file = fileURLToPath(new URL(relativePath, import.meta.url));
    try {
      await access(file);
      existing.push(file);
    } catch (error) {
      if (error.code !== "ENOENT") throw error;
    }
  }

  if (existing.length !== 1) {
    throw new Error(
      `${config.name}: debe haber un solo roadmap.json en web/app/${config.folder} o web/src/app/${config.folder}.`,
    );
  }
  return existing[0];
}

async function loadRoadmap(file, config) {
  const roadmap = JSON.parse(await readFile(file, "utf8"));
  if (!Array.isArray(roadmap?.milestones) || roadmap.milestones.length === 0) {
    throw new Error(`${config.name}: el roadmap debe tener al menos una semana.`);
  }

  const weeks = new Map();
  const tasks = new Map();

  for (const week of roadmap.milestones) {
    if (
      !Number.isInteger(week?.week) || week.week < 1 ||
      [...weeks.values()].some((place) => place.week === week.week) ||
      typeof week.title !== "string" || !week.title.trim() ||
      !Array.isArray(week.tasks) || week.tasks.length === 0
    ) {
      throw new Error(`${config.name}: hay una semana inválida, repetida o sin tareas.`);
    }

    for (const task of week.tasks) {
      if (
        typeof task?.id !== "string" || !config.idPattern.test(task.id) ||
        tasks.has(task.id) ||
        typeof task.title !== "string" || !task.title.trim() ||
        !states.includes(task.status)
      ) {
        throw new Error(`${config.name}: tarea inválida o repetida en la semana ${week.week}.`);
      }
      const validDate = task.status === "completed"
        ? isDate(task.completedOn)
        : task.completedOn === null;
      if (!validDate) {
        throw new Error(`${config.name}: la fecha de cierre de ${task.id} no corresponde con su estado.`);
      }
      tasks.set(task.id, task);
      weeks.set(task.id, { week: week.week, title: week.title });
    }
  }

  return { roadmap, tasks, weeks };
}

// --- Las dependencias y los criterios: las tablas de cada calendario --------------------

function splitRow(line) {
  return line.trim().replace(/^\|/, "").replace(/\|$/, "").split(/(?<!\\)\|/).map((cell) => cell.trim());
}

function parseDependencies(cell) {
  if (noDependencies.has(cell)) return { list: [] };

  const list = [];
  let rest = cell;
  while (rest.trim()) {
    const match = rest.match(dependencyItem);
    if (!match) {
      return {
        list,
        error: `no se entiende «${cell}» en «${columns.dependsOn}». Escribe «—» o identificadores separados por comas, con su motivo entre paréntesis: «T03 (la ficha), T04 (los cargos)».`,
      };
    }
    if (list.some((dependency) => dependency.id === match[1])) {
      return { list, error: `repite ${match[1]} en «${columns.dependsOn}».` };
    }
    list.push({ id: match[1], reason: match[2]?.trim() || null });
    rest = rest.slice(match[0].length);
  }
  return { list };
}

async function loadCalendar(config) {
  const text = await readFile(fileURLToPath(new URL(`../${config.calendar}`, import.meta.url)), "utf8");
  const rows = new Map();
  const errors = [];
  let week = null;
  let header = null;
  let inFence = false;

  text.split(/\r?\n/).forEach((line, index) => {
    const at = `${config.calendar}:${index + 1}`;
    if (/^\s*```/.test(line)) {
      inFence = !inFence;
      return;
    }
    if (inFence) return;

    const heading = line.match(/^##\s+(.*)$/);
    if (heading) {
      const weekNumber = heading[1].match(/^Semana (\d+)\b/);
      week = weekNumber ? Number(weekNumber[1]) : null;
      header = null;
      return;
    }
    if (!line.trimStart().startsWith("|")) {
      header = null;
      return;
    }

    const cells = splitRow(line);
    if (cells[0] === columns.id) {
      header = { count: cells.length };
      for (const [key, name] of Object.entries(columns)) header[key] = cells.indexOf(name);
      const missing = requiredColumns.filter((key) => header[key] === -1).map((key) => `«${columns[key]}»`);
      if (missing.length > 0) {
        errors.push(`${at}: a la tabla de tareas le falta la columna ${missing.join(" y ")}.`);
        header = null;
      } else if (week === null) {
        errors.push(`${at}: la tabla de tareas no está dentro de una sección «## Semana N».`);
        header = null;
      }
      return;
    }
    if (!header || cells.every((cell) => /^:?-+:?$/.test(cell))) return;

    if (cells.length !== header.count) {
      errors.push(`${at}: la fila tiene ${cells.length} columnas y la tabla, ${header.count}.`);
      return;
    }
    const id = cells[header.id];
    if (!config.idPattern.test(id)) {
      errors.push(`${at}: «${id}» no es un identificador de ${config.name}.`);
      return;
    }
    if (rows.has(id)) {
      errors.push(`${at}: ${id} está repetida en el calendario.`);
      return;
    }

    const dependencies = parseDependencies(cells[header.dependsOn]);
    if (dependencies.error) errors.push(`${at}: ${id} ${dependencies.error}`);
    const criterion = cells[header.criterion];
    if (!criterion) errors.push(`${at}: ${id} no tiene criterio de aceptación («${columns.criterion}»).`);

    for (const key of ["request", "outOfScope"]) {
      if (!cells[header[key]]) errors.push(`${at}: ${id} tiene «${columns[key]}» vacío.`);
    }

    rows.set(id, {
      id,
      at,
      week,
      request: cells[header.request],
      outOfScope: cells[header.outOfScope],
      dependsOn: dependencies.list,
      criterion,
    });
  });

  return { rows, errors };
}

// --- Los dos planes juntos --------------------------------------------------------------

async function loadPlans() {
  const plans = [];
  for (const config of roadmaps) {
    const file = await locateRoadmap(config);
    const { roadmap, tasks, weeks } = await loadRoadmap(file, config);
    plans.push({ config, file, roadmap, tasks, weeks, calendar: await loadCalendar(config) });
  }
  return plans;
}

// Un índice por identificador, con su plan, su estado (JSON) y su fila (calendario).
function indexPlans(plans) {
  const index = new Map();
  const entry = (id, plan) => {
    if (!index.has(id)) index.set(id, { id, plan });
    return index.get(id);
  };
  for (const plan of plans) {
    for (const [id, task] of plan.tasks) entry(id, plan).task = task;
    for (const [id, row] of plan.calendar.rows) entry(id, plan).row = row;
  }
  return index;
}

function validate(plans) {
  const index = indexPlans(plans);
  const errors = plans.flatMap((plan) => plan.calendar.errors);
  const warnings = [];

  // 1. Los mismos identificadores, en la misma semana, en el calendario y en el JSON.
  for (const plan of plans) {
    const json = fromRoot(plan.file);
    for (const [id, row] of plan.calendar.rows) {
      const place = plan.weeks.get(id);
      if (!place) {
        errors.push(`${row.at}: ${id} está en el calendario y falta en ${json}.`);
      } else if (place.week !== row.week) {
        errors.push(`${row.at}: ${id} está en la semana ${row.week} del calendario y en la ${place.week} de ${json}.`);
      }
    }
    for (const id of plan.tasks.keys()) {
      if (!plan.calendar.rows.has(id)) errors.push(`${json}: ${id} está en el JSON y falta en ${plan.config.calendar}.`);
    }
  }

  // 2. Dependencias que existen, en este plan o en el otro.
  for (const { id, row } of index.values()) {
    for (const dependency of row?.dependsOn ?? []) {
      if (!index.get(dependency.id)?.row) {
        errors.push(`${row.at}: ${id} depende de ${dependency.id}, que no existe en ningún calendario.`);
      }
    }
  }

  // 3. Sin ciclos: cada tarea depende de la siguiente de la lista.
  const visiting = [];
  const done = new Set();
  const cycles = new Set();
  const visit = (id) => {
    if (done.has(id)) return;
    const position = visiting.indexOf(id);
    if (position !== -1) {
      const cycle = [...visiting.slice(position), id];
      const key = [...new Set(cycle)].sort().join();
      if (!cycles.has(key)) {
        cycles.add(key);
        errors.push(`Ciclo de dependencias (cada tarea depende de la siguiente): ${cycle.join(" → ")}.`);
      }
      return;
    }
    visiting.push(id);
    for (const dependency of index.get(id)?.row?.dependsOn ?? []) {
      if (index.get(dependency.id)?.row) visit(dependency.id);
    }
    visiting.pop();
    done.add(id);
  };
  for (const id of index.keys()) visit(id);

  // 4. Avisos: una tarea empezada o terminada con una dependencia sin terminar (tras un reopen).
  for (const { id, task, row } of index.values()) {
    if (!task || task.status === "pending") continue;
    for (const dependency of row?.dependsOn ?? []) {
      const other = index.get(dependency.id)?.task;
      if (other && other.status !== "completed") {
        warnings.push(
          `${id} está ${stateLabels[task.status]}, pero depende de ${dependency.id}, que está ${stateLabels[other.status]}.`,
        );
      }
    }
  }

  return { index, errors, warnings };
}

function invalidPlans(errors) {
  return new Error(
    [`No cambia nada: los planes tienen ${errors.length} problema(s).`, ...errors.map((error) => `  ${error}`)].join("\n"),
  );
}

// «T04    pendiente  Registrar el historial de cargos y grupos (Beta del Congreso) · aporta los cargos»
function describe(entry, fromPlan, reason = null) {
  const state = entry.task ? stateLabels[entry.task.status] : "sin estado";
  const title = entry.task?.title ?? "(falta en el JSON)";
  const plan = entry.plan && entry.plan !== fromPlan ? ` (${entry.plan.config.name})` : "";
  return `${entry.id.padEnd(5)}  ${state.padEnd(9)}  ${title}${plan}${reason ? ` · aporta ${reason}` : ""}`;
}

function unfinishedDependencies(index, id) {
  return (index.get(id)?.row?.dependsOn ?? [])
    .map((dependency) => index.get(dependency.id) ?? { id: dependency.id })
    .filter((entry) => entry.task?.status !== "completed");
}

function printProgress(config, tasks) {
  const completed = [...tasks.values()].filter((task) => task.status === "completed").length;
  const percentage = Math.round((completed / tasks.size) * 100);
  console.log(`${config.name}: ${completed} de ${tasks.size} tareas terminadas (${percentage} %).`);
}

// --- Órdenes ----------------------------------------------------------------------------

function check(plans) {
  for (const plan of plans) printProgress(plan.config, plan.tasks);
  const { index, errors, warnings } = validate(plans);

  if (errors.length > 0) {
    console.error(`Los planes tienen ${errors.length} problema(s):`);
    for (const error of errors) console.error(`  ${error}`);
    process.exitCode = 1;
  } else {
    const dependencies = [...index.values()].reduce((total, entry) => total + (entry.row?.dependsOn.length ?? 0), 0);
    console.log(
      `Calendarios y JSON coinciden: ${index.size} tareas y ${dependencies} dependencias, sin referencias rotas ni ciclos.`,
    );
  }
  for (const warning of warnings) console.log(`Aviso: ${warning}`);
}

function nextStep(index, entry) {
  const { id, task } = entry;
  if (!task) return "Siguiente paso: corrige la diferencia entre el calendario y el JSON.";

  const blockers = unfinishedDependencies(index, id).map((dependency) => dependency.id);
  const until = `hasta que ${blockers.length === 1 ? "termine" : "terminen"} ${blockers.join(", ")}`;
  if (task.status === "completed") {
    return `Terminada el ${task.completedOn}. Si deja de cumplir su criterio: node scripts/roadmap.mjs reopen ${id}`;
  }
  if (task.status === "in_progress") {
    return blockers.length > 0
      ? `En curso, pero no se podrá cerrar ${until}.`
      : `En curso. Cuando se cumpla el criterio: node scripts/roadmap.mjs complete ${id}`;
  }
  return blockers.length > 0
    ? `Bloqueada ${until}.`
    : `Se puede empezar: node scripts/roadmap.mjs start ${id}`;
}

function next(plans, selected) {
  const { index, errors, warnings } = validate(plans);
  if (errors.length > 0) throw invalidPlans(errors);

  for (const plan of plans.filter(({ config }) => !selected || config.key === selected)) {
    const unfinished = [...index.values()].filter((entry) => entry.plan === plan && entry.task.status !== "completed");
    const statuses = unfinished.map((entry) => ({ entry, blockers: unfinishedDependencies(index, entry.id) }));
    const active = statuses.filter(({ entry }) => entry.task.status === "in_progress");
    const ready = statuses.filter(({ entry, blockers }) => entry.task.status === "pending" && blockers.length === 0);
    const blocked = statuses.filter(({ entry, blockers }) => entry.task.status === "pending" && blockers.length > 0);

    console.log(`${plan.config.name}:`);
    for (const { entry, blockers } of active) {
      const detail = blockers.length > 0 ? ` · faltan ${blockers.map(({ id }) => id).join(", ")}` : "";
      console.log(`  En curso: ${describe(entry, plan)}${detail}`);
    }
    for (const { entry } of ready) console.log(`  Lista: ${describe(entry, plan)}`);
    if (blocked.length > 0) {
      const first = blocked[0];
      console.log(`  Pendientes bloqueadas: ${blocked.length}; ${first.entry.id} espera ${first.blockers.map(({ id }) => id).join(", ")}.`);
    }

    const resumable = active.find(({ blockers }) => blockers.length === 0);
    const suggested = resumable ?? (active.length === 0 ? ready[0] : null);
    if (suggested) {
      console.log(`  Recomendación: ${resumable ? "Continúa" : "Planifica"} ${suggested.entry.id}. Consulta node scripts/roadmap.mjs show ${suggested.entry.id}.`);
    } else if (active.length > 0) {
      console.log("  Recomendación: resuelve el bloqueo de la tarea en curso antes de abrir otra.");
    } else if (unfinished.length === 0) {
      console.log("  Plan terminado.");
    } else {
      console.log("  No hay tareas listas en este plan.");
    }
  }
  for (const warning of warnings) console.log(`Aviso: ${warning}`);
}

function show(plans, id) {
  const { index, errors } = validate(plans);
  const entry = index.get(id);
  if (!entry) throw new Error(`No existe la tarea ${id}.`);

  const { plan, task, row } = entry;
  const place = plan.weeks.get(id);
  const dependents = [...index.values()]
    .filter((other) => other.row?.dependsOn.some((dependency) => dependency.id === id))
    .map((other) => other.id);

  const lines = [
    `${id} · ${task?.title ?? "(falta en el JSON)"}`,
    `${plan.config.name}, semana ${place?.week ?? row?.week}${place ? `: ${place.title}` : ""}`,
    `Estado: ${task ? stateLabels[task.status] : "sin estado (falta en el JSON)"}${task?.completedOn ? ` el ${task.completedOn}` : ""}`,
    "",
    "Depende de:",
  ];
  if (!row) {
    lines.push("  (no consta: falta en el calendario)");
  } else if (row.dependsOn.length === 0) {
    lines.push("  ninguna tarea");
  } else {
    for (const dependency of row.dependsOn) {
      lines.push(`  ${describe(index.get(dependency.id) ?? { id: dependency.id }, plan, dependency.reason)}`);
    }
  }
  lines.push(`La necesitan: ${dependents.length > 0 ? dependents.join(", ") : "ninguna tarea"}`, "");
  if (row?.request) lines.push(`Entregable: ${row.request}`, "");
  if (row?.outOfScope) lines.push(`Fuera de alcance: ${row.outOfScope}`, "");
  lines.push(
    `Se puede cerrar cuando: ${row?.criterion ?? "(no consta: falta en el calendario)"}`,
    `Fuente: ${row?.at ?? plan.config.calendar}`,
    "",
    nextStep(index, entry),
  );
  console.log(lines.join("\n"));

  if (errors.length > 0) {
    console.error(`\nAviso: los planes tienen ${errors.length} problema(s); node scripts/roadmap.mjs check los enumera.`);
    process.exitCode = 1;
  }
}

async function updateTask(config, action, id) {
  const file = await locateRoadmap(config);
  const lockFile = `${file}.lock`;
  const lock = await open(lockFile, "wx").catch((error) => {
    if (error.code === "EEXIST") {
      throw new Error("El roadmap ya se está actualizando. Reintenta en unos segundos.");
    }
    throw error;
  });
  let replaced = false;

  try {
    // reopen funciona aunque el otro plan tenga problemas: solo necesita su propio JSON.
    let plans = null;
    try {
      plans = await loadPlans();
    } catch (error) {
      if (action !== "reopen") throw error;
    }
    const plan = plans?.find((candidate) => candidate.config === config) ??
      { config, ...(await loadRoadmap(file, config)) };
    const task = plan.tasks.get(id);
    if (!task) throw new Error(`No existe la tarea ${id}.`);

    if (action !== "reopen") {
      const { index, errors } = validate(plans);
      if (errors.length > 0) throw invalidPlans(errors);

      const blockers = unfinishedDependencies(index, id);
      const blockerLines = blockers.map((blocker) => `  ${describe(blocker, plan)}`);
      const blockerIds = blockers.map((blocker) => blocker.id).join(", ");
      const detail = `node scripts/roadmap.mjs show ${id} muestra el detalle.`;

      if (action === "start" && task.status === "completed") {
        throw new Error(`${id} ya está terminada. Usa reopen si necesita otra revisión.`);
      }
      if (action === "start" && blockers.length > 0) {
        throw new Error(
          [`No se puede empezar ${id}: depende de tareas sin terminar.`, ...blockerLines, `Termina antes ${blockerIds}. ${detail}`].join("\n"),
        );
      }
      if (action === "complete" && task.status === "pending") {
        throw new Error(
          `No se puede cerrar ${id}: está pendiente. Empiézala con node scripts/roadmap.mjs start ${id}, que comprueba sus dependencias, y ciérrala cuando cumpla su criterio de aceptación.`,
        );
      }
      if (action === "complete" && task.status === "in_progress" && blockers.length > 0) {
        throw new Error(
          [`No se puede cerrar ${id}: depende de tareas sin terminar.`, ...blockerLines, `Termina antes ${blockerIds} o deja ${id} en curso. ${detail}`].join("\n"),
        );
      }
      if (action === "start") {
        const others = [...index.values()].filter((other) => other.id !== id && other.task?.status === "in_progress");
        if (others.length > 0) {
          const verb = others.length === 1 ? "está" : "están";
          console.log(`Aviso: también ${verb} en curso ${others.map((other) => other.id).join(", ")}. Se trabaja en una tarea cada vez.`);
        }
      }
    }

    const next = transitions[action];
    if (task.status === next) {
      console.log(`${id} ya estaba ${stateLabels[next]}${task.completedOn ? ` (${task.completedOn})` : ""}: no cambia nada.`);
    } else {
      const previous = task.status;
      task.status = next;
      task.completedOn = next === "completed" ? todayInSpain() : null;
      await lock.writeFile(JSON.stringify(plan.roadmap, null, 2) + "\n");
      await lock.close();
      await rename(lockFile, file);
      replaced = true;
      console.log(`${id}: de ${stateLabels[previous]} a ${stateLabels[next]}.`);
    }

    if (action === "reopen" && plans) {
      const dependents = [...indexPlans(plans).values()].filter(
        (other) => other.task && other.task.status !== "pending" && other.row?.dependsOn.some((dependency) => dependency.id === id),
      );
      for (const other of dependents) {
        console.log(`Aviso: ${other.id} está ${stateLabels[other.task.status]} y depende de ${id}. Revisa si sigue cumpliendo su criterio.`);
      }
    }

    printProgress(config, plan.tasks);
  } finally {
    await lock.close();
    if (!replaced) await rm(lockFile, { force: true });
  }
}

async function main(args) {
  const [action, rawId] = args;
  const id = rawId?.toUpperCase();
  const isCheck = action === "check" && args.length === 1;
  const selected = rawId?.toLowerCase();
  const isNext = action === "next" && (args.length === 1 || (args.length === 2 && roadmaps.some(({ key }) => key === selected)));
  const isShow = action === "show" && args.length === 2;
  const isUpdate = Object.hasOwn(transitions, action) && args.length === 2;
  if (!isCheck && !isNext && !isShow && !isUpdate) throw new Error(usage);

  if (isCheck) return check(await loadPlans());
  if (isNext) return next(await loadPlans(), selected);
  if (isShow) return show(await loadPlans(), id);

  const config = roadmaps.find((candidate) => candidate.idPattern.test(id));
  if (!config) throw new Error(`No existe la tarea ${rawId}.`);
  await updateTask(config, action, id);
}

main(process.argv.slice(2)).catch((error) => {
  console.error(error.message);
  process.exitCode = 1;
});

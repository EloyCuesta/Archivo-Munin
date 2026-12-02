import { access, open, readFile, rename, rm } from "node:fs/promises";
import { fileURLToPath } from "node:url";

const states = ["pending", "in_progress", "completed"];
const transitions = { start: "in_progress", complete: "completed", reopen: "pending" };

// Cada roadmap tiene su carpeta en la web y su prefijo de tarea. El prefijo del
// identificador decide qué JSON se cambia: TXX es la beta y CANXX, Cantabria.
const roadmaps = [
  { name: "Beta del Congreso", folder: "roadmap", idPattern: /^T\d{2}[A-Z]?$/ },
  { name: "Piloto de Cantabria", folder: "roadmap/cantabria", idPattern: /^CAN\d{2}[A-Z]?$/ },
];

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

  const weeks = new Set();
  const tasks = new Map();

  for (const week of roadmap.milestones) {
    if (
      !Number.isInteger(week?.week) || week.week < 1 || weeks.has(week.week) ||
      typeof week.title !== "string" || !week.title.trim() ||
      !Array.isArray(week.tasks) || week.tasks.length === 0
    ) {
      throw new Error(`${config.name}: hay una semana inválida, repetida o sin tareas.`);
    }
    weeks.add(week.week);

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
    }
  }

  return { roadmap, tasks };
}

function printProgress(config, tasks) {
  const completed = [...tasks.values()].filter((task) => task.status === "completed").length;
  const percentage = Math.round((completed / tasks.size) * 100);
  console.log(`${config.name}: ${completed} de ${tasks.size} tareas terminadas (${percentage} %).`);
}

async function updateTask(file, config, action, id) {
  const lockFile = `${file}.lock`;
  const lock = await open(lockFile, "wx").catch((error) => {
    if (error.code === "EEXIST") {
      throw new Error("El roadmap ya se está actualizando. Reintenta en unos segundos.");
    }
    throw error;
  });
  let replaced = false;

  try {
    const { roadmap, tasks } = await loadRoadmap(file, config);
    const task = tasks.get(id);
    if (!task) throw new Error(`No existe la tarea ${id}.`);

    if (action === "start" && task.status === "completed") {
      throw new Error(`${id} ya está terminada. Usa reopen si necesita otra revisión.`);
    }

    const next = transitions[action];
    if (task.status !== next) {
      task.status = next;
      task.completedOn = next === "completed" ? todayInSpain() : null;
      await lock.writeFile(JSON.stringify(roadmap, null, 2) + "\n");
      await lock.close();
      await rename(lockFile, file);
      replaced = true;
    }

    printProgress(config, tasks);
  } finally {
    await lock.close();
    if (!replaced) await rm(lockFile, { force: true });
  }
}

async function main(args) {
  const [action, id] = args;
  const isCheck = action === "check" && args.length === 1;
  const isUpdate = Object.hasOwn(transitions, action) && args.length === 2;
  if (!isCheck && !isUpdate) {
    throw new Error(
      "Uso: node scripts/roadmap.mjs check | start ID | complete ID | reopen ID (TXX para la beta, CANXX para Cantabria)",
    );
  }

  if (isCheck) {
    for (const config of roadmaps) {
      const { tasks } = await loadRoadmap(await locateRoadmap(config), config);
      printProgress(config, tasks);
    }
    return;
  }

  const config = roadmaps.find((candidate) => candidate.idPattern.test(id));
  if (!config) throw new Error(`No existe la tarea ${id}.`);
  await updateTask(await locateRoadmap(config), config, action, id);
}

main(process.argv.slice(2)).catch((error) => {
  console.error(error.message);
  process.exitCode = 1;
});

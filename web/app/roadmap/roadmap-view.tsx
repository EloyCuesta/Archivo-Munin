import Link from "next/link";
import styles from "./roadmap.module.css";

// Vista compartida por los roadmaps: la beta del Congreso (/roadmap) y el piloto
// de Cantabria (/roadmap/cantabria). Cada uno tiene su JSON, que solo cambia
// scripts/roadmap.mjs.

type Task = {
  id: string;
  title: string;
  status: string;
  completedOn: string | null;
};

type Roadmap = {
  milestones: { week: number; title: string; tasks: Task[] }[];
};

// idPrefix: Next.js conserva oculta la página anterior al navegar, así que las dos
// vistas pueden estar a la vez en el documento. Cada una usa sus propios id.
const roadmaps = [
  { href: "/roadmap", label: "Beta del Congreso", idPrefix: "beta" },
  { href: "/roadmap/cantabria", label: "Piloto de Cantabria", idPrefix: "cantabria" },
] as const;

type RoadmapViewProps = {
  roadmap: Roadmap;
  current: (typeof roadmaps)[number]["href"];
  eyebrow: string;
  title: string;
  progressTitle: string;
  completeTitle: string;
};

const labels = {
  pending: "Pendiente",
  in_progress: "En curso",
  completed: "Terminada",
};

const dateFormat = new Intl.DateTimeFormat("es-ES", {
  dateStyle: "medium",
  timeZone: "UTC",
});

function taskStatus(task: Task) {
  if (task.status === "in_progress" || task.status === "completed") {
    return task.status;
  }
  return "pending";
}

function countCompleted(tasks: Task[]) {
  return tasks.filter((task) => task.status === "completed").length;
}

function TaskItem({ task }: { task: Task }) {
  const status = taskStatus(task);

  return (
    <li className={styles.task}>
      <div className={styles.taskCopy}>
        <span className={styles.taskTitle}>{task.title}</span>
        {task.completedOn && (
          <time className={styles.taskDate} dateTime={task.completedOn}>
            {dateFormat.format(new Date(task.completedOn))}
          </time>
        )}
      </div>
      <span className={`${styles.badge} ${styles[status]}`}>{labels[status]}</span>
    </li>
  );
}

export function RoadmapView({
  roadmap,
  current,
  eyebrow,
  title,
  progressTitle,
  completeTitle,
}: RoadmapViewProps) {
  const tasks = roadmap.milestones.flatMap((week) => week.tasks);
  const completed = countCompleted(tasks);
  const inProgress = tasks.filter((task) => task.status === "in_progress").length;
  const pending = tasks.length - completed - inProgress;
  const percentage = tasks.length ? Math.round((completed / tasks.length) * 100) : 0;
  const allComplete = completed > 0 && completed === tasks.length;
  const idPrefix = roadmaps.find((item) => item.href === current)?.idPrefix ?? "roadmap";
  const overviewId = `${idPrefix}-resumen`;

  return (
    <main className={styles.page}>
      <header className={styles.heading}>
        <p>{eyebrow}</p>
        <h1>{title}</h1>
      </header>

      <nav className={styles.switch} aria-label="Roadmaps">
        <ul role="list">
          {roadmaps.map((item) => (
            <li key={item.href}>
              <Link href={item.href} aria-current={item.href === current ? "page" : undefined}>
                {item.label}
              </Link>
            </li>
          ))}
        </ul>
      </nav>

      <section className={styles.overview} aria-labelledby={overviewId}>
        <div className={styles.overviewTop}>
          <div>
            <h2 id={overviewId}>{allComplete ? completeTitle : progressTitle}</h2>
            <p>{completed} de {tasks.length} tareas terminadas</p>
          </div>
          <strong className={styles.percentage}>{percentage} %</strong>
        </div>

        <progress className={styles.totalProgress} aria-labelledby={overviewId} value={percentage} max={100} />

        <dl className={styles.counts}>
          <div><dt>En curso</dt><dd>{inProgress}</dd></div>
          <div><dt>Pendientes</dt><dd>{pending}</dd></div>
        </dl>
      </section>

      <div className={styles.weeks}>
        {roadmap.milestones.map((week) => {
          const done = countCompleted(week.tasks);
          const weekPercentage = Math.round((done / week.tasks.length) * 100);
          const weekId = `${idPrefix}-semana-${week.week}`;

          return (
            <section key={week.week} className={styles.week} aria-labelledby={weekId}>
              <header className={styles.weekHeading}>
                <span className={styles.weekLabel}>Semana {week.week}</span>
                <h2 id={weekId}>{week.title}</h2>
              </header>

              <div className={styles.weekMeasure}>
                <progress
                  className={styles.weekProgress}
                  aria-label={`Tareas terminadas en la semana ${week.week}`}
                  value={done}
                  max={week.tasks.length}
                />
                <span>{weekPercentage} % · {done}/{week.tasks.length}</span>
              </div>

              <ul className={styles.tasks} role="list">
                {week.tasks.map((task) => <TaskItem key={task.id} task={task} />)}
              </ul>
            </section>
          );
        })}
      </div>
    </main>
  );
}

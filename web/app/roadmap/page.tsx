import type { Metadata } from "next";
import roadmap from "./roadmap.json";
import styles from "./roadmap.module.css";

export const metadata: Metadata = {
  title: "Roadmap del proyecto",
  description: "Estado de las tareas para lanzar la beta del portal de transparencia política.",
};

type Task = {
  id: string;
  title: string;
  status: string;
  completedOn: string | null;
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

export default function RoadmapPage() {
  const tasks = roadmap.milestones.flatMap((week) => week.tasks);
  const completed = countCompleted(tasks);
  const inProgress = tasks.filter((task) => task.status === "in_progress").length;
  const pending = tasks.length - completed - inProgress;
  const percentage = tasks.length ? Math.round((completed / tasks.length) * 100) : 0;
  const allComplete = completed > 0 && completed === tasks.length;

  return (
    <main className={styles.page}>
      <header className={styles.heading}>
        <p>Portal de transparencia política</p>
        <h1>Roadmap del proyecto</h1>
      </header>

      <section className={styles.overview} aria-labelledby="overview-title">
        <div className={styles.overviewTop}>
          <div>
            <h2 id="overview-title">{allComplete ? "Beta completada" : "Avance de la beta"}</h2>
            <p>{completed} de {tasks.length} tareas terminadas</p>
          </div>
          <strong className={styles.percentage}>{percentage} %</strong>
        </div>

        <progress className={styles.totalProgress} aria-labelledby="overview-title" value={percentage} max={100} />

        <dl className={styles.counts}>
          <div><dt>En curso</dt><dd>{inProgress}</dd></div>
          <div><dt>Pendientes</dt><dd>{pending}</dd></div>
        </dl>
      </section>

      <div className={styles.weeks}>
        {roadmap.milestones.map((week) => {
          const done = countCompleted(week.tasks);
          const weekPercentage = Math.round((done / week.tasks.length) * 100);
          const weekId = `semana-${week.week}`;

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

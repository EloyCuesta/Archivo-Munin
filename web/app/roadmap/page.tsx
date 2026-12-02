import type { Metadata } from "next";
import roadmap from "./roadmap.json";
import { RoadmapView } from "./roadmap-view";

export const metadata: Metadata = {
  title: "Roadmap del proyecto",
  description: "Estado de las tareas para lanzar la beta del portal de transparencia política.",
};

export default function RoadmapPage() {
  return (
    <RoadmapView
      roadmap={roadmap}
      current="/roadmap"
      eyebrow="Portal de transparencia política"
      title="Roadmap del proyecto"
      progressTitle="Avance de la beta"
      completeTitle="Beta completada"
    />
  );
}

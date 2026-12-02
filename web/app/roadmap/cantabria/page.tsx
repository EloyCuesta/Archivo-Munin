import type { Metadata } from "next";
import roadmap from "./roadmap.json";
import { RoadmapView } from "../roadmap-view";

export const metadata: Metadata = {
  title: "Roadmap del piloto de Cantabria",
  description: "Estado de las tareas para llevar el portal de transparencia política al Parlamento de Cantabria.",
};

export default function CantabriaRoadmapPage() {
  return (
    <RoadmapView
      roadmap={roadmap}
      current="/roadmap/cantabria"
      eyebrow="Ampliación autonómica"
      title="Roadmap de Cantabria"
      progressTitle="Avance del piloto"
      completeTitle="Piloto completado"
    />
  );
}

"use client";

import { LoadError } from "@/app/_components/load-error";

// Se muestra si la API falla al cargar la ficha (no si la persona no existe: eso es un 404).
export default function PersonError({ retry }: { error: unknown; retry: () => void }) {
  return <LoadError retry={retry} />;
}

"use client";

import { LoadError } from "@/app/_components/load-error";

// Se muestra si la API falla al cargar la ficha (no si la institución no existe: eso es un 404).
export default function ScalesError({ retry }: { error: unknown; retry: () => void }) {
  return <LoadError retry={retry} />;
}

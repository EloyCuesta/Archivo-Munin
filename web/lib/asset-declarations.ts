import { cacheLife, cacheTag } from "next/cache";
import { apiUrl } from "@/lib/api";
import { directoryCacheTag } from "@/lib/directory-cache";
import type { PublicSource } from "@/lib/people";

/** El apartado del formulario en que figura la partida (D-41). */
export type AssetCategory = "realEstate" | "deposits" | "securities" | "vehicles" | "debts" | "other";

/** El derecho que se declara sobre el bien. */
export type AssetRight = "fullOwnership" | "bareOwnership" | "usufruct" | "other";

/** Por qué se presentó la declaración, si el documento lo dice. */
export type AssetDeclarationReason = "start" | "change" | "end";

/** Una partida publicada (GET /asset-declarations, docs/api.md). */
export type PublicAssetItem = {
  position: number;
  category: AssetCategory;
  ownershipRight: AssetRight | null;
  sharePercent: number | null;
  /** «reported»: la fuente da la cifra. «notStated»: no consta, y value y currency son null, nunca 0. */
  valueStatus: "reported" | "notStated";
  value: number | null;
  currency: string | null;
  reference: string | null;
};

/** Una declaración de bienes publicada: el documento de una fecha, con su fuente y sus partidas. */
export type PublicAssetDeclaration = {
  id: number;
  declaredOn: string;
  reason: AssetDeclarationReason | null;
  source: PublicSource;
  reference: string | null;
  isDemo: boolean;
  items: PublicAssetItem[];
};

/** El apartado como lo nombra el formulario del Congreso, abreviado. */
export const categoryLabels: Record<AssetCategory, string> = {
  realEstate: "Inmueble",
  deposits: "Depósito",
  securities: "Valores, acciones o participaciones",
  vehicles: "Vehículo, embarcación o aeronave",
  debts: "Deuda",
  other: "Otro bien o derecho",
};

/** El derecho declarado. «Otro» remite al documento, que lo nombra con sus palabras. */
export const rightLabels: Record<AssetRight, string> = {
  fullOwnership: "Pleno dominio",
  bareOwnership: "Nuda propiedad",
  usufruct: "Usufructo",
  other: "Otro derecho (lo nombra el documento)",
};

/** El motivo con las palabras del formulario del Congreso. */
export const reasonLabels: Record<AssetDeclarationReason, string> = {
  start: "Toma de posesión",
  change: "Modificación",
  end: "Cese",
};

/** Etiqueta de caché de las declaraciones. Además llevan `directorio`, que invalida el panel. */
export const assetDeclarationsCacheTag = "declaraciones-de-bienes";

/**
 * Las declaraciones de bienes publicadas de una persona, de la más reciente a la más antigua. Se
 * guarda en caché unos minutos. Si la API falla, lanza un error (no se guarda en caché).
 */
export async function listPersonAssetDeclarations(slug: string): Promise<PublicAssetDeclaration[]> {
  "use cache";
  cacheLife("minutes");
  cacheTag(assetDeclarationsCacheTag, directoryCacheTag);
  const response = await fetch(apiUrl(`/asset-declarations?person=${encodeURIComponent(slug)}`), {
    signal: AbortSignal.timeout(5000),
  });
  if (!response.ok) {
    throw new Error(`La API respondió ${response.status} al pedir las declaraciones de bienes.`);
  }
  return (await response.json()) as PublicAssetDeclaration[];
}

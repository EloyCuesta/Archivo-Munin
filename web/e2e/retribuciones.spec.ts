import { expect, test } from "@playwright/test";

// T17: un baremo se presenta como lo que corresponde al cargo según la norma, nunca como cobrado;
// un importe que no consta dice «Sin dato publicado», y un concepto en borrador no sale ni en la
// API pública ni en la ficha. Necesita la API con la demo de `cargar-demo`; sin ella, se salta
// (en la CI no hay API, D-21). La API se busca en API_URL, como la web.
const api = process.env.API_URL ?? "http://localhost:5080";
const draftName = "Indemnización por desplazamiento (demo, borrador)";

test.beforeEach(async ({ request }) => {
  const health = await request.get(`${api}/health`).catch(() => null);
  test.skip(!health?.ok(), "La API no responde: esta prueba necesita la API con la demo cargada.");
});

test("la API pública no devuelve el concepto en borrador", async ({ request }) => {
  const response = await request.get(`${api}/economic-concepts?institution=asamblea-demo`);
  expect(response.ok()).toBe(true);
  const scales = (await response.json()) as { name: string; nature: string; amount: number | null }[];
  expect(scales.map((s) => s.name)).toContain("Asignación mensual (demo)");
  expect(scales.map((s) => s.name)).not.toContain(draftName);
  expect(scales.every((s) => s.nature === "scale")).toBe(true);
  // La dieta sin cuantía llega sin importe, no con 0.
  expect(scales.find((s) => s.name === "Dieta por asistencia a sesión (demo)")?.amount).toBeNull();
});

test("la ficha de baremos identifica el baremo, no lo da por cobrado y no muestra el borrador", async ({ page }) => {
  await page.goto("/instituciones/asamblea-demo/retribuciones");
  const main = page.getByRole("main");
  const scale = main.getByRole("listitem").filter({ hasText: "Asignación mensual (demo)" });
  await expect(scale).toContainText("Baremo: lo que corresponde al cargo «Diputado o diputada (demo)» según la norma");
  await expect(scale).toContainText("No acredita lo que cobra una persona concreta");
  await expect(scale).not.toContainText(/cobrad[oa]|percibid[oa]/i);
  const allowance = main.getByRole("listitem").filter({ hasText: "Dieta por asistencia a sesión (demo)" });
  await expect(allowance).toContainText("Sin dato publicado");
  await expect(allowance).not.toContainText("0,00");
  await expect(main).not.toContainText(draftName);
});

test("la ficha de la persona muestra lo pagado por su cargo y enlaza a los baremos", async ({ page }) => {
  await page.goto("/politicos/persona-demo");
  const section = page.getByRole("region", { name: "Retribuciones y pagos" });
  await expect(section).toContainText("Pago documentado: consta pagado en el documento enlazado.");
  await expect(section).toContainText("Cifra declarada: la declara la propia persona.");
  await expect(section).not.toContainText("Baremo: lo que corresponde");
  await section.getByRole("link", { name: /retribuciones según la norma en Asamblea Demo/ }).click();
  await expect(page.getByRole("heading", { level: 1 })).toContainText("Retribuciones según la norma");
});

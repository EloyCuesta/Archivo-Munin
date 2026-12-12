import { test, expect } from "@playwright/test";

// Solo lecturas. Requiere la muestra de julio de 2023 indicada en docs/verificacion.md.
test.skip(process.env.MUNIN_COMPARISON !== "1", "La base de pruebas no declara la muestra del 23J.");

test("dos programas del mismo periodo conservan el original y la selección", async ({ page }) => {
  await page.goto("/temas/vivienda");
  await page.getByRole("link", { name: "Comparar partidos en este tema" }).click();
  await expect(page.locator("select[name=tema]")).toHaveValue("vivienda");
  await page.getByLabel("Primer partido").selectOption("partido-popular");
  await page.getByLabel("Segundo partido").selectOption("partido-socialista-obrero-espanol");
  await page.getByLabel("Periodo y elección").selectOption("2023-07-01_2023-07-31_2023-07-23");
  await page.getByRole("button", { name: "Comparar propuestas" }).click();
  const sides = page.getByRole("article");
  await expect(sides).toHaveCount(2);
  await page.reload();
  await expect(sides.nth(0).locator("a[href^='https:']")).toHaveAttribute("href", /^https:\/\/www\.pp\.es\/.+\.pdf#page=34$/);
  await expect(sides.nth(1).locator("a[href^='https:']")).toHaveAttribute("href", /^https:\/\/www\.psoe\.es\/.+\.pdf#page=130$/);
  await expect(page.getByText("Cobertura desigual.")).toHaveCount(0);
  await expect(page.getByLabel("Primer partido")).toHaveValue("partido-popular");
  await expect(page.getByLabel("Segundo partido")).toHaveValue("partido-socialista-obrero-espanol");
});

test("sin evidencia en un lado y rechazo de selecciones inválidas", async ({ page }) => {
  const base = "/comparador?tema=vivienda&periodo=2023-07-01_2023-07-31_2023-07-23&a=partido-popular";
  await page.goto(base + "&b=coalicion-canaria");
  await expect(page.getByText("Cobertura desigual.")).toBeVisible();
  await expect(page.getByRole("article").nth(1)).toContainText("Sin posición documentada");
  await expect(page.getByText(/no implica oposición/)).toBeVisible();
  await expect(page.getByRole("combobox", { name: "Tema", exact: true })).toHaveValue("vivienda");
  await expect(page.getByLabel("Periodo y elección")).toHaveValue("2023-07-01_2023-07-31_2023-07-23");
  await page.goto(base + "&b=partido-popular");
  await expect(page.getByText("Elige dos partidos distintos.")).toBeVisible();
  await expect(page.getByRole("article")).toHaveCount(0);
  await page.goto(base + "&b=coalicion-canaria&b=partido-socialista-obrero-espanol");
  await expect(page.getByRole("article")).toHaveCount(0);
});

import AxeBuilder from "@axe-core/playwright";
import { expect, test } from "@playwright/test";

test("del círculo al documento y de vuelta, con historial y lista", async ({ page, isMobile }) => {
  await page.goto("/");
  const button = (name: RegExp) => page.getByRole("button", { name });
  const activate = (name: RegExp) => isMobile ? button(name).tap() : button(name).click();
  const heading = page.getByRole("heading", { level: 1 });
  await expect(page.locator("[data-option]")).toHaveCount(6);
  const overlap = await page.locator("[data-option]").evaluateAll((buttons) => {
    const boxes = buttons.map((button) => button.getBoundingClientRect());
    return boxes.some((a, i) => boxes.slice(i + 1).some((b) =>
      a.left < b.right && a.right > b.left && a.top < b.bottom && a.bottom > b.top));
  });
  expect(overlap, "cada entrada tiene un área táctil independiente").toBe(false);
  await activate(/^Parlamento/);
  await expect(heading).toHaveText("Parlamento de Cantabria");
  expect(await page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
  await activate(/^XI legislatura/);
  await expect(heading).toHaveText("XI legislatura");
  const source = page.getByRole("link", { name: /XI Legislatura/i });
  await expect(source).toHaveAttribute("href", /^https:\/\/parlamento-cantabria.es\//);
  await expect(page.getByRole("main")).toContainText("2023");
  const { violations } = await new AxeBuilder({ page })
    .withTags(["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa"]).analyze();
  expect(violations.map((v) => v.id)).toEqual([]);
  await page.goBack();
  await expect(heading).toHaveText("Parlamento de Cantabria");
  await activate(/^Lista$/);
  await activate(/^XI legislatura/);
  await page.reload();
  await expect(source).toBeVisible();
  await activate(/Volver a Parlamento/);
  await activate(/Volver a la portada/);
  await expect(heading).toHaveText("Índice del archivo");
});

test("buscar por título, año, territorio y tipo, recuperar una búsqueda vacía", async ({ page }) => {
  await page.goto("/");
  const button = (name: string) => page.getByRole("button", { name, exact: true });
  await button("Buscar").click();
  await page.getByLabel("Nombre o título").fill("legislatura");
  await page.getByLabel("Ámbito").selectOption("regional");
  await page.getByLabel("Año del hecho").selectOption("2023");
  await page.getByLabel("Tipo de dato").selectOption("institution");
  await button("Ver resultados").click();
  await expect(page.locator("[data-option]")).toHaveCount(1);
  await page.getByRole("button", { name: /^Parlamento/ }).click();
  await button("XI legislatura").click();
  await expect(page.getByRole("link", { name: /XI Legislatura/i })).toBeVisible();
  await button("Buscar").click();
  await page.getByLabel("Nombre o título").fill("zzzsinresultado");
  await button("Ver resultados").click();
  await expect(page.getByRole("heading", { name: "Sin coincidencias" })).toBeVisible();
  await button("Quitar filtros").click();
  await expect(page.locator("[data-option]")).toHaveCount(6);
});

test("el teclado distingue cobertura económica de evidencia y respeta el movimiento reducido", async ({ page }) => {
  await page.emulateMedia({ reducedMotion: "reduce" });
  await page.goto("/");
  const start = page.getByRole("button", { name: "Ver lista" });
  await start.focus();
  await page.keyboard.press("ArrowRight");
  await expect(page.getByRole("button", { name: "Dinero y vínculos" })).toBeFocused();
  await page.keyboard.press("Enter");
  await page.getByRole("button", { name: "Pagos personales" }).click();
  const heading = page.getByRole("heading", { level: 1 });
  await expect(heading).toHaveText("Pagos personales");
  await expect(page.getByRole("group", { name: "Pagos personales" })).toContainText("Sin dato publicado");
  await expect(page.getByRole("main").locator("a[href^='https:']")).toHaveCount(0);
  await page.keyboard.press("Escape");
  await expect(heading).toHaveText("Dinero y vínculos");
  await page.getByRole("button", { name: "Vínculos públicos" }).click();
  await expect(page.getByRole("main")).toContainText("no prueban pagos");
  await page.getByRole("button", { name: "Cobertura" }).click();
  await expect(page.getByRole("dialog")).toContainText("excluye la demo");
  await page.keyboard.press("Escape");
  await expect(page.getByRole("dialog")).toHaveCount(0);
  await expect(page.getByRole("heading", { level: 1 })).toHaveText("Vínculos públicos");
});

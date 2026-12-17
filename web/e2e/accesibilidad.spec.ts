import AxeBuilder from "@axe-core/playwright";
import { expect, test } from "@playwright/test";

// Las páginas públicas, y «Entrar» al panel, en sus estados sin API (en la CI) o con ella
// (en local, si está encendida). Cada una se prueba en los cuatro proyectos de
// playwright.config.ts. Las demás páginas del panel exigen una sesión: sin la cookie,
// proxy.ts lleva a «Entrar», así que solo se prueban con la API encendida y a mano.
// Sin API, la búsqueda no puede cargar sus desplegables y sus tres variantes muestran el
// mismo «La API no responde»: el formulario, los resultados y el error de fechas solo se
// prueban con la API encendida («Pendiente» en docs/decisiones.md).
const pages = [
  { path: "/comparador", name: "comparador" },
  { path: "/comparador?a=partido-popular&b=partido-socialista-obrero-espanol&tema=vivienda&periodo=2023-07-01_2023-07-31_2023-07-23", name: "comparación de vivienda" },
  { path: "/temas", name: "temas" },
  { path: "/temas/vivienda", name: "posiciones de vivienda" },
  { path: "/votaciones", name: "votaciones nominales" },
  { path: "/votaciones/andalucia-corredores", name: "detalle de la votación" },
  { path: "/", name: "portada" },
  { path: "/politicos", name: "listado de personas" },
  { path: "/partidos", name: "listado de partidos" },
  { path: "/buscar", name: "búsqueda vacía" },
  { path: "/buscar?q=vivienda", name: "búsqueda con texto" },
  { path: "/buscar?desde=2026-02-01&hasta=2026-01-01", name: "búsqueda con fechas que no valen" },
  { path: "/roadmap", name: "roadmap de la beta" },
  { path: "/roadmap/cantabria", name: "roadmap de Cantabria" },
  { path: "/politicos?camara=parlamento-de-cantabria&fecha=2024-05-10", name: "listado de personas filtrado" },
  { path: "/politicos?fecha=no-es-una-fecha", name: "listado de personas con una fecha que no vale" },
  { path: "/autonomicos", name: "parlamentos autonómicos" },
  { path: "/autonomicos/parlamento-de-cantabria", name: "Parlamento de Cantabria (o cámara que no carga)" },
  { path: "/autonomicos/parlamento-autonomico-demo", name: "cámara autonómica de demostración" },
  { path: "/politicos/persona-demo", name: "ficha de demostración con retribuciones y bienes (o que no carga)" },
  { path: "/instituciones/asamblea-demo/retribuciones", name: "baremos de demostración (o ficha que no carga)" },
  { path: "/instituciones/no-existe/retribuciones", name: "baremos de una institución que no existe" },
  { path: "/politicos/no-existe", name: "ficha que no existe o no carga" },
  { path: "/pagina-que-no-existe", name: "página 404" },
  { path: "/rectificar", name: "rectificación sin dato" },
  { path: "/rectificar?tipo=cita&ref=1", name: "formulario de rectificación de una cita (o que no carga)" },
  { path: "/rectificar?tipo=cita&ref=1&error=motivo,evidencia", name: "formulario de rectificación con errores" },
  { path: "/rectificar?tipo=persona&ref=persona-demo&enviada=1", name: "rectificación recibida" },
  { path: "/rectificar?tipo=cita&ref=999999", name: "rectificación de un dato que no se ve" },
  { path: "/panel/entrar", name: "entrar al panel" },
  { path: "/panel/entrar?error=credenciales", name: "entrar al panel con un error" },
];

// Las reglas de WCAG 2.2 de nivel A y AA (D-21 en docs/decisiones.md).
const WCAG_TAGS = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa"];

for (const { path, name } of pages) {
  test(`${name} (${path})`, async ({ page }) => {
    await page.goto(path);
    // Por rol, que solo ve lo visible (las trampas de web/AGENTS.md).
    await expect(page.getByRole("main")).toBeVisible();

    const { violations } = await new AxeBuilder({ page }).withTags(WCAG_TAGS).analyze();
    const summary = violations.map(
      (violation) =>
        `${violation.id}: ${violation.help}\n` +
        violation.nodes.map((node) => `    ${node.target.join(" ")}`).join("\n"),
    );
    expect(summary, "infracciones de accesibilidad (axe)").toEqual([]);

    await expect(page.getByRole("heading", { level: 1 }), "un solo h1 por página").toHaveCount(1);

    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
    );
    expect(overflow, "sin desborde horizontal").toBeLessThanOrEqual(0);
  });
}

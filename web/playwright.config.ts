import { defineConfig, devices } from "@playwright/test";

// Pruebas de accesibilidad de la web compilada (D-21 en docs/decisiones.md).
// Antes: npm run build. Uso: npm run test:a11y.
// Cubren los cuatro casos de docs/diseno.md: escritorio y móvil (360 px), claro y oscuro.

const PORT = 3100;
const desktop = { ...devices["Desktop Chrome"], viewport: { width: 1280, height: 800 } };
const mobile = {
  ...devices["Desktop Chrome"],
  viewport: { width: 360, height: 740 },
  isMobile: true,
  hasTouch: true,
};

export default defineConfig({
  testDir: "./e2e",
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  reporter: process.env.CI ? [["github"], ["list"]] : "list",
  use: {
    baseURL: `http://localhost:${PORT}`,
    trace: "off",
    // Un Chromium ya instalado, de otra versión que la de Playwright (por ejemplo, en una
    // sesión en la nube). Sin la variable, se usa el navegador de Playwright.
    launchOptions: process.env.CHROMIUM_PATH ? { executablePath: process.env.CHROMIUM_PATH } : {},
  },
  projects: [
    { name: "escritorio-claro", use: { ...desktop, colorScheme: "light" } },
    { name: "escritorio-oscuro", use: { ...desktop, colorScheme: "dark" } },
    { name: "movil-claro", use: { ...mobile, colorScheme: "light" } },
    { name: "movil-oscuro", use: { ...mobile, colorScheme: "dark" } },
  ],
  // La web compilada, como en producción. Sin API_URL, la web busca la API en su dirección
  // por defecto: en la CI no hay API y las páginas muestran sus estados de error.
  // Sin API, su registro se llena de ECONNREFUSED esperados, así que no se muestra. Para
  // verlo, arranca antes `npm run start -- -p 3100`: en local, la prueba lo reutiliza.
  webServer: {
    command: `npm run start -- -p ${PORT}`,
    url: `http://localhost:${PORT}`,
    reuseExistingServer: !process.env.CI,
    stderr: "ignore",
    timeout: 60_000,
  },
});

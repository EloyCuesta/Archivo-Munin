# Verificación local

## Durante la implementación

Ejecuta la comprobación más cercana al cambio. Haz las lecturas y comprobaciones independientes en paralelo cuando no compartan artefactos, servidor ni puerto.

| Cambio | Comprobación durante la iteración |
| --- | --- |
| Documentación, reglas, skills o tokens | `node scripts/check-docs.mjs` desde la raíz |
| Calendario o script del roadmap | `node scripts/roadmap.mjs check`. Si cambia el script, ejecuta también `node --test scripts/roadmap.test.mjs`. |
| API | Compila la solución. Prueba las rutas tocadas, reutilizando la API local si sirve la versión que estás verificando. |
| Web | En `web/`, usa `npm run lint -- ruta/al/archivo` para archivos concretos y `npm run typecheck` si cambian los tipos o rutas. Revisa las páginas afectadas en el navegador. |

Para preparar la web en un clon o worktree nuevo, usa `npm ci` en `web/`. Repite la instalación cuando cambie el manifiesto o el lockfile, o cuando falten dependencias. Para EF usa `dotnet tool restore` cuando falte la herramienta o cambie su versión. El arranque de los servicios y la preparación de la base están en [README.md](../README.md).

## Al cerrar

La [integración continua](../.github/workflows/ci.yml) define los tres bloques de comprobaciones. Se pueden ejecutar en paralelo entre bloques. Dentro de API y web mantén el orden indicado.

### API desde la raíz

```bash
dotnet build api/ArchivoMunin.slnx -warnaserror
dotnet ef migrations has-pending-model-changes --project api/ArchivoMunin.Api --no-build
```

Usa `--no-build` solo tras compilar el proyecto y la configuración que compruebas, con el modelo y las migraciones vigentes. Si ejecutas EF por separado y no tienes esa compilación, omite esa opción. Si otra sesión está usando el ejecutable de Debug, puedes añadir `--configuration Release` a los dos comandos.

### Web desde su carpeta

```bash
npm run lint
npm run typecheck
npm run build
npm run test:a11y
```

Playwright prueba la compilación en el puerto 3100. Si ya hay un servidor, comprueba que sirva esa compilación. Instala Chromium con `npx playwright install chromium` si falta, o usa `CHROMIUM_PATH` con un navegador compatible instalado. Incluye la revisión manual descrita en la [guía web](../web/AGENTS.md#pruebas) cuando el cambio sea visible.

### Repositorio desde la raíz

```bash
node scripts/roadmap.mjs check
node --test scripts/roadmap.test.mjs
node --test scripts/sustituciones-cantabria.test.mjs
node scripts/check-docs.mjs
```

Comparte con los revisores los comandos, el alcance, el resultado y quién los ejecutó. Reutiliza esa evidencia mientras los archivos y el entorno que afecten a la comprobación sigan iguales. Registra el resultado junto con la prueba de aceptación y señala qué queda por comprobar.

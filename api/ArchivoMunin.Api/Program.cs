using ArchivoMunin.Api;
using ArchivoMunin.Api.Import;
using ArchivoMunin.Api.Panel;
using ArchivoMunin.Api.Public;
using Microsoft.EntityFrameworkCore;

// En desarrollo, la configuración llega del .env de la raíz del repositorio.
// Las variables de entorno que ya existan tienen prioridad sobre el archivo.
var dotEnv = DotEnv.LoadNearest(Directory.GetCurrentDirectory(), AppContext.BaseDirectory);

// Comandos que aplican las migraciones pendientes, hacen su trabajo y terminan sin servir
// la API: «cargar-demo» carga la demo, «crear-cuenta nombre» crea una cuenta del panel o
// cambia su contraseña e «importar-diputados orden …» revisa e importa un lote del Congreso
// (D-26, D-27). «importar-municipios orden carpeta» comprueba o importa el catálogo de
// municipios del INE (MUN01, D-29). «registrar-institucion orden carpeta» comprueba o registra
// una institución y su legislatura con la fuente de sus fechas (CAN01, D-31), y «registrar-grupos
// orden carpeta», sus grupos con su periodo y los partidos que los vincula la fuente (CAN02, D-32).
// «cargar-bienes orden carpeta» comprueba o carga como borradores las declaraciones de bienes de
// un lote revisado (T20, D-42).
// Cada uno se queda con sus argumentos y pasa el resto al host: los de los importadores llegan
// hasta el primero que empieza por «--».
const string LoadDemoCommand = "cargar-demo";
var command = args.Length > 0 && args[0] is VotingSample.Command or LoadDemoCommand or CreateAccountCommand.Name or ImportDeputiesCommand.Name
        or ImportMunicipalitiesCommand.Name or RegisterInstitutionCommand.Name or RegisterGroupsCommand.Name
        or LoadAssetDeclarationsCommand.Name
    ? args[0]
    : null;
string[] importArguments = command switch
{
    ImportDeputiesCommand.Name => ImportDeputiesCommand.OwnArguments(args),
    ImportMunicipalitiesCommand.Name => ImportMunicipalitiesCommand.OwnArguments(args),
    RegisterInstitutionCommand.Name => RegisterInstitutionCommand.OwnArguments(args),
    RegisterGroupsCommand.Name => RegisterGroupsCommand.OwnArguments(args),
    LoadAssetDeclarationsCommand.Name => LoadAssetDeclarationsCommand.OwnArguments(args),
    _ => [],
};
if ((command == CreateAccountCommand.Name && args.Length < 2)
    || (command == ImportDeputiesCommand.Name && !ImportDeputiesCommand.IsValid(importArguments))
    || (command == ImportMunicipalitiesCommand.Name && !ImportMunicipalitiesCommand.IsValid(importArguments))
    || (command == RegisterInstitutionCommand.Name && !RegisterInstitutionCommand.IsValid(importArguments))
    || (command == RegisterGroupsCommand.Name && !RegisterGroupsCommand.IsValid(importArguments))
    || (command == LoadAssetDeclarationsCommand.Name && !LoadAssetDeclarationsCommand.IsValid(importArguments)))
{
    Console.Error.WriteLine(command switch
    {
        CreateAccountCommand.Name => CreateAccountCommand.Usage,
        ImportDeputiesCommand.Name => ImportDeputiesCommand.Usage,
        RegisterInstitutionCommand.Name => RegisterInstitutionCommand.Usage,
        RegisterGroupsCommand.Name => RegisterGroupsCommand.Usage,
        LoadAssetDeclarationsCommand.Name => LoadAssetDeclarationsCommand.Usage,
        _ => ImportMunicipalitiesCommand.Usage,
    });
    Environment.ExitCode = 1;
    return;
}

var builder = WebApplication.CreateBuilder(command switch
{
    VotingSample.Command or LoadDemoCommand => args[1..],
    CreateAccountCommand.Name => args[2..],
    ImportDeputiesCommand.Name or ImportMunicipalitiesCommand.Name or RegisterInstitutionCommand.Name
        or RegisterGroupsCommand.Name or LoadAssetDeclarationsCommand.Name =>
        args[(1 + importArguments.Length)..],
    _ => args,
});

builder.Services.AddDbContext<MuninDbContext>(options =>
    options.UseMySQL(DatabaseConnection.FromConfiguration(builder.Configuration)));

// Cerrada por defecto: toda ruta exige una sesión del panel salvo las que se abren abajo (D-23).
builder.Services.AddPanelSecurity();

// El límite de frecuencia de la vía pública de rectificación (T21, D-43).
builder.Services.AddRectificationRateLimit();

var app = builder.Build();

// Al arrancar, deja constancia de la configuración usada (nombres, nunca valores).
if (dotEnv.Path is null)
{
    app.Logger.LogInformation("No hay .env: la API usa solo las variables de entorno.");
}
else
{
    app.Logger.LogInformation(
        ".env cargado desde {Ruta}. Aplicadas: {Aplicadas}. Ya definidas en el entorno, se respetan: {YaDefinidas}. Vacías: {Vacias}.",
        dotEnv.Path,
        Names(dotEnv.Applied),
        Names(dotEnv.AlreadyDefined),
        Names(dotEnv.Empty));
}

app.Logger.LogInformation("Base de datos: {Destino}.", DatabaseConnection.Describe(builder.Configuration));

if (command == VotingSample.Command)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<MuninDbContext>();
    await db.Database.MigrateAsync();
    Environment.ExitCode = await VotingSample.LoadAsync(db);
    return;
}

if (command == LoadDemoCommand)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<MuninDbContext>();

    var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
    await db.Database.MigrateAsync();
    Console.WriteLine(pending.Count == 0
        ? "Migraciones: la base ya estaba al día."
        : $"Migraciones aplicadas: {string.Join(", ", pending)}.");

    var counts = await DemoData.LoadAsync(db);
    Console.WriteLine($"Demo cargada. Filas en la base: {counts}.");
    return;
}

if (command == CreateAccountCommand.Name)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<MuninDbContext>();
    Environment.ExitCode = await CreateAccountCommand.RunAsync(db, args[1]);
    return;
}

if (command == ImportDeputiesCommand.Name)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<MuninDbContext>();
    Environment.ExitCode = await ImportDeputiesCommand.RunAsync(db, importArguments);
    return;
}

if (command == ImportMunicipalitiesCommand.Name)
{
    using var scope = app.Services.CreateScope();
    var db = ImportMunicipalitiesCommand.NeedsDatabase(importArguments)
        ? scope.ServiceProvider.GetRequiredService<MuninDbContext>()
        : null;
    Environment.ExitCode = await ImportMunicipalitiesCommand.RunAsync(db, importArguments);
    return;
}

if (command == RegisterInstitutionCommand.Name)
{
    using var scope = app.Services.CreateScope();
    var db = RegisterInstitutionCommand.NeedsDatabase(importArguments)
        ? scope.ServiceProvider.GetRequiredService<MuninDbContext>()
        : null;
    Environment.ExitCode = await RegisterInstitutionCommand.RunAsync(db, importArguments);
    return;
}

if (command == RegisterGroupsCommand.Name)
{
    using var scope = app.Services.CreateScope();
    var db = RegisterGroupsCommand.NeedsDatabase(importArguments)
        ? scope.ServiceProvider.GetRequiredService<MuninDbContext>()
        : null;
    Environment.ExitCode = await RegisterGroupsCommand.RunAsync(db, importArguments);
    return;
}

if (command == LoadAssetDeclarationsCommand.Name)
{
    using var scope = app.Services.CreateScope();
    var db = LoadAssetDeclarationsCommand.NeedsDatabase(importArguments)
        ? scope.ServiceProvider.GetRequiredService<MuninDbContext>()
        : null;
    Environment.ExitCode = await LoadAssetDeclarationsCommand.RunAsync(db, importArguments);
    return;
}

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

// Las rutas públicas, que se leen sin sesión. Solo de lectura: EndpointGuard lo comprueba.
var publicRoutes = app.MapGroup("").AllowAnonymous();
publicRoutes.MapVotings();

// Responde 200 si la API llega a MySQL y 503 si no puede conectarse.
// El motivo de un fallo va al registro de la API, no a la respuesta.
publicRoutes.MapGet("/health", async (MuninDbContext db, ILoggerFactory loggerFactory, CancellationToken cancellationToken) =>
{
    var databaseReachable = false;
    try
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        await db.Database.CloseConnectionAsync();
        databaseReachable = true;
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
        loggerFactory.CreateLogger("Health")
            .LogWarning("No se puede conectar con la base de datos: {Motivo}", exception.Message);
    }

    var body = new HealthResponse(
        Status: databaseReachable ? "ok" : "degraded",
        Database: databaseReachable ? "ok" : "unreachable");

    return databaseReachable
        ? Results.Ok(body)
        : Results.Json(body, statusCode: StatusCodes.Status503ServiceUnavailable);
});

publicRoutes.MapPublicPeople();
publicRoutes.MapPublicParties();
publicRoutes.MapPublicTopics();
publicRoutes.MapPublicStatements();
publicRoutes.MapPublicInstitutions();
publicRoutes.MapPublicEconomicConcepts();
publicRoutes.MapPublicAssetDeclarations();

// La vía pública de rectificación (T21, D-43): leer el dato afectado y enviar una solicitud. El
// envío es la única escritura sin sesión además de entrar, y va marcado con AllowAnonymousWrite.
publicRoutes.MapPublicRectifications();

// Las del panel: entrar, la sesión y salir, y editar partidos, personas y citas. Exigen
// sesión por la política por defecto, salvo entrar (D-23).
app.MapAuth();
app.MapPanelParties();
app.MapPanelPeople();
app.MapPanelStatements();
app.MapPanelEconomicConcepts();
app.MapPanelAssetDeclarations();
app.MapPanelRectifications();
app.MapPolicies(publicRoutes);

// Si una ruta que escribe ha quedado abierta sin sesión, la API no arranca.
var openWrites = EndpointGuard.OpenWrites(app);
if (openWrites.Count > 0)
{
    app.Logger.LogCritical(
        "La API no arranca: estas rutas escriben y no piden sesión: {Rutas}. Quita su AllowAnonymous o, si de verdad deben ser públicas, márcalas con AllowAnonymousWrite y explica por qué (D-23).",
        string.Join("; ", openWrites));
    Environment.ExitCode = 1;
    return;
}

app.Run();

static string Names(IReadOnlyList<string> names) => names.Count == 0 ? "ninguna" : string.Join(", ", names);

internal sealed record HealthResponse(string Status, string Database);

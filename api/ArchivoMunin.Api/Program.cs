using ArchivoMunin.Api;
using ArchivoMunin.Api.Public;
using Microsoft.EntityFrameworkCore;

// En desarrollo, la configuración llega del .env de la raíz del repositorio.
// Las variables de entorno que ya existan tienen prioridad sobre el archivo.
var dotEnv = DotEnv.LoadNearest(Directory.GetCurrentDirectory(), AppContext.BaseDirectory);

// «cargar-demo» aplica las migraciones pendientes, carga la demo y termina sin servir la API.
const string LoadDemoCommand = "cargar-demo";
var loadDemo = args.Length > 0 && args[0] == LoadDemoCommand;

var builder = WebApplication.CreateBuilder(loadDemo ? args[1..] : args);

builder.Services.AddDbContext<MuninDbContext>(options =>
    options.UseMySQL(DatabaseConnection.FromConfiguration(builder.Configuration)));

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

if (loadDemo)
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

// Responde 200 si la API llega a MySQL y 503 si no puede conectarse.
// El motivo de un fallo va al registro de la API, no a la respuesta.
app.MapGet("/health", async (MuninDbContext db, ILoggerFactory loggerFactory, CancellationToken cancellationToken) =>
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

app.MapPublicPeople();
app.MapPublicParties();
app.MapPublicTopics();
app.MapPublicStatements();

app.Run();

static string Names(IReadOnlyList<string> names) => names.Count == 0 ? "ninguna" : string.Join(", ", names);

internal sealed record HealthResponse(string Status, string Database);

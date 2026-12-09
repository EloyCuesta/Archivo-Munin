using System.Text.Json;
using System.Text.Json.Serialization;
using ArchivoMunin.Api.Model;
using ArchivoMunin.Api.Public;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Import;

/// <summary>
/// <c>registrar-institucion</c>: una institución y una de sus legislaturas, con su ámbito, sus
/// fechas y la fuente que las acredita, desde un <c>lote.json</c> revisable (CAN01, D-31).
/// <c>comprobar</c> lee y comprueba el lote sin abrir la base; <c>aplicar</c> da de alta lo que
/// falta, reconoce la institución por su enlace y la legislatura por su nombre, y nunca cambia lo
/// que ya estaba: una diferencia sale como conflicto.
/// </summary>
public static class RegisterInstitutionCommand
{
    public const string Name = "registrar-institucion";

    public const string Usage = """
        Uso: dotnet run --project api/ArchivoMunin.Api -- registrar-institucion ORDEN carpeta-del-lote
          comprobar   lee y comprueba el lote, sin abrir la base
          aplicar     aplica las migraciones pendientes y registra la institución y la legislatura
        Formato y pasos: docs/instituciones.md.
        """;

    public const string ManifestName = "lote.json";

    private const string CheckOrder = "comprobar";
    private const string ApplyOrder = "aplicar";
    private const int MaxReferenceLength = 200;

    private static readonly JsonSerializerOptions ManifestOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,

        // Un campo mal escrito para el lote en lugar de quedarse sin leer, como en los otros lotes.
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    /// <summary>Los argumentos del comando, hasta el primero que empieza por «--», que es del host.</summary>
    public static string[] OwnArguments(string[] args) =>
        [.. args.Skip(1).TakeWhile(a => !a.StartsWith("--", StringComparison.Ordinal))];

    public static bool IsValid(string[] own) => own is [CheckOrder or ApplyOrder, _];

    /// <summary>Si la orden necesita la base.</summary>
    public static bool NeedsDatabase(string[] own) => own is [ApplyOrder, _];

    /// <summary>
    /// Ejecuta la orden. Devuelve 0 si todo cuadra, 2 si la base ya tenía algo distinto (no se
    /// cambia) y 1 si el lote no vale.
    /// </summary>
    public static async Task<int> RunAsync(MuninDbContext? db, string[] own)
    {
        var (manifest, errors) = await ReadAsync(FindFolder(own[1]), Dates.MadridToday());
        foreach (var error in errors)
        {
            Console.Error.WriteLine(error);
        }

        if (manifest is null)
        {
            Console.Error.WriteLine("No se ha registrado nada.");
            return 1;
        }

        var institution = manifest.Institution!;
        var legislature = manifest.Legislature!;
        var source = manifest.Source!;
        Console.WriteLine(
            $"{institution.Name} ({institution.Slug}), ámbito {Show(institution.Scope)}"
            + (institution.Territory is null ? "" : $", {institution.Territory}") + ".");
        Console.WriteLine(
            $"{legislature.Name}: desde el {legislature.StartsOn:yyyy-MM-dd}"
            + (legislature.EndsOn is { } endsOn ? $" hasta el {endsOn:yyyy-MM-dd}" : ", abierta") + ".");
        Console.WriteLine($"Fuente: {source.Title}, {source.Url}, consultada el {source.AccessedOn:yyyy-MM-dd}.");

        if (own[0] == CheckOrder)
        {
            Console.WriteLine("Comprobado: el lote se puede registrar. No se ha abierto la base.");
            return 0;
        }

        return await ApplyAsync(db!, manifest);
    }

    /// <summary>
    /// <c>dotnet run --project</c> arranca en la carpeta del proyecto: una ruta relativa se busca
    /// también desde la raíz del repositorio, como en <c>importar-diputados</c>.
    /// </summary>
    internal static string FindFolder(string folder)
    {
        if (Path.IsPathRooted(folder) || Directory.Exists(folder))
        {
            return folder;
        }

        for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, folder);
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        return folder;
    }

    /// <summary>Lee <c>lote.json</c> y lo comprueba entero. Sin errores, devuelve el lote.</summary>
    public static async Task<(Manifest? Manifest, List<string> Errors)> ReadAsync(string folder, DateOnly today)
    {
        var errors = new List<string>();
        var path = Path.Combine(folder, ManifestName);
        if (!File.Exists(path))
        {
            errors.Add($"No está {path}.");
            return (null, errors);
        }

        Manifest? manifest;
        try
        {
            await using var stream = File.OpenRead(path);
            manifest = await JsonSerializer.DeserializeAsync<Manifest>(stream, ManifestOptions);
        }
        catch (JsonException exception)
        {
            errors.Add($"{ManifestName} no se puede leer: {exception.Message}");
            return (null, errors);
        }

        if (manifest is null)
        {
            errors.Add($"{ManifestName} está vacío.");
            return (null, errors);
        }

        Validate(manifest, today, errors);
        return (errors.Count == 0 ? manifest : null, errors);
    }

    private static void Validate(Manifest manifest, DateOnly today, List<string> errors)
    {
        if (manifest.Institution is not { } institution)
        {
            errors.Add($"{ManifestName}: falta «institution».");
        }
        else
        {
            if (institution.Slug is null || !Slugs.IsValid(institution.Slug))
            {
                errors.Add($"{ManifestName}: «institution.slug» tiene que ser un enlace válido: minúsculas sin tilde, cifras y guiones.");
            }
            Text(institution.Name, "institution.name", 200, required: true, errors);
            Text(institution.ShortName, "institution.shortName", 40, required: false, errors);
            Text(institution.Reference, "institution.reference", MaxReferenceLength, required: true, errors);
            Text(institution.Territory, "institution.territory", 100, required: false, errors);
            switch (institution.Scope)
            {
                case null:
                    errors.Add($"{ManifestName}: falta «institution.scope» («State» o «Regional»).");
                    break;
                // El conversor acepta también números: uno que no es ningún ámbito para el lote.
                case { } scope when !Enum.IsDefined(scope):
                    errors.Add($"{ManifestName}: «institution.scope» tiene que ser «State» o «Regional».");
                    break;
                case InstitutionScope.Regional when institution.Territory is null:
                    errors.Add($"{ManifestName}: una institución autonómica necesita «institution.territory».");
                    break;
                case InstitutionScope.State when institution.Territory is not null:
                    errors.Add($"{ManifestName}: una institución estatal no lleva «institution.territory».");
                    break;
            }
        }

        if (manifest.Legislature is not { } legislature)
        {
            errors.Add($"{ManifestName}: falta «legislature».");
        }
        else
        {
            Text(legislature.Name, "legislature.name", 100, required: true, errors);
            Text(legislature.Reference, "legislature.reference", MaxReferenceLength, required: true, errors);
            if (legislature.StartsOn is not { } startsOn)
            {
                errors.Add($"{ManifestName}: falta «legislature.startsOn».");
            }
            else if (legislature.EndsOn is { } endsOn && endsOn < startsOn)
            {
                errors.Add($"{ManifestName}: «legislature.endsOn» es anterior a «legislature.startsOn».");
            }
        }

        if (manifest.Source is not { } source)
        {
            errors.Add($"{ManifestName}: falta «source».");
            return;
        }

        Text(source.Title, "source.title", 300, required: true, errors);
        Text(source.Publisher, "source.publisher", 200, required: true, errors);
        if (!Uri.TryCreate(source.Url, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps)
        {
            errors.Add($"{ManifestName}: «source.url» tiene que ser una dirección https.");
        }
        if (source.AccessedOn is not { } accessedOn)
        {
            errors.Add($"{ManifestName}: falta «source.accessedOn», el día de la consulta.");
            return;
        }
        if (accessedOn > today)
        {
            errors.Add($"{ManifestName}: «source.accessedOn» es posterior a hoy.");
        }
        if (source.PublishedOn is { } publishedOn && publishedOn > accessedOn)
        {
            errors.Add($"{ManifestName}: «source.publishedOn» es posterior a la consulta.");
        }
        // Una fecha que la fuente aún no podía dar: la legislatura empieza o termina después de consultarla.
        if (manifest.Legislature?.StartsOn > accessedOn || manifest.Legislature?.EndsOn > accessedOn)
        {
            errors.Add($"{ManifestName}: las fechas de la legislatura son posteriores a la consulta de la fuente.");
        }
    }

    internal static void Text(string? value, string field, int maxLength, bool required, List<string> errors)
    {
        if (value is null)
        {
            if (required)
            {
                errors.Add($"{ManifestName}: falta «{field}».");
            }
            return;
        }

        if (value.Length == 0 || value != value.Trim() || value.Length > maxLength)
        {
            errors.Add($"{ManifestName}: «{field}» tiene que tener entre 1 y {maxLength} caracteres, sin espacios al principio ni al final.");
        }
        else if (Texts.HasHiddenCharacters(value))
        {
            errors.Add($"{ManifestName}: «{field}» tiene caracteres invisibles.");
        }
    }

    private static async Task<int> ApplyAsync(MuninDbContext db, Manifest manifest)
    {
        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        await db.Database.MigrateAsync();
        Console.WriteLine(pending.Count == 0
            ? "Migraciones: la base ya estaba al día."
            : $"Migraciones aplicadas: {string.Join(", ", pending)}.");

        await using var transaction = await db.Database.BeginTransactionAsync();

        var row = manifest.Institution!;
        var legislatureRow = manifest.Legislature!;
        var sourceRow = manifest.Source!;
        var conflicts = new List<string>();

        // La fuente: la misma página consultada el mismo día se reutiliza. Las URL no son únicas
        // en la base, así que se busca en código (api/AGENTS.md).
        var source = (await db.Sources
                .Where(s => s.Title == sourceRow.Title && s.AccessedOn == sourceRow.AccessedOn && !s.IsDemo)
                .ToListAsync())
            .FirstOrDefault(s => s.Url == sourceRow.Url);

        Source NewSource() => source ??= db.Sources.Add(new Source
        {
            Url = sourceRow.Url!,
            Title = sourceRow.Title!,
            Publisher = sourceRow.Publisher,
            PublishedOn = sourceRow.PublishedOn,
            AccessedOn = sourceRow.AccessedOn!.Value,
        }).Entity;

        var institution = await db.Institutions.Include(i => i.Source).SingleOrDefaultAsync(i => i.Slug == row.Slug);
        if (institution is null)
        {
            institution = db.Institutions.Add(new Institution
            {
                Slug = row.Slug!,
                Name = row.Name!,
                ShortName = row.ShortName,
                Scope = row.Scope!.Value,
                Territory = row.Territory,
                Source = NewSource(),
                Reference = row.Reference,
            }).Entity;
            Console.WriteLine($"Alta de la institución {row.Name}.");
        }
        else if (institution.IsDemo)
        {
            Console.Error.WriteLine($"La institución «{row.Slug}» de la base es de demostración. No se ha registrado nada.");
            return 1;
        }
        else
        {
            var differences = new List<string>();
            Compare(differences, "nombre", institution.Name, row.Name);
            Compare(differences, "nombre corto", institution.ShortName, row.ShortName);
            Compare(differences, "ámbito", Show(institution.Scope), Show(row.Scope!.Value));
            Compare(differences, "territorio", institution.Territory, row.Territory);
            Compare(differences, "referencia", institution.Reference, row.Reference);
            CompareSource(differences, institution.Source, sourceRow, "de la institución");
            Report(conflicts, $"Institución {row.Slug}", differences);
        }

        var legislature = institution.Id == 0
            ? null
            : await db.Legislatures.Include(l => l.Source).SingleOrDefaultAsync(l => l.InstitutionId == institution.Id && l.Name == legislatureRow.Name);
        if (legislature is null)
        {
            db.Legislatures.Add(new Legislature
            {
                Institution = institution,
                Name = legislatureRow.Name!,
                StartsOn = legislatureRow.StartsOn!.Value,
                EndsOn = legislatureRow.EndsOn,
                Source = NewSource(),
                Reference = legislatureRow.Reference,
            });
            Console.WriteLine($"Alta de la {legislatureRow.Name}.");
        }
        else
        {
            var differences = new List<string>();
            Compare(differences, "inicio", legislature.StartsOn.ToString("yyyy-MM-dd"), legislatureRow.StartsOn!.Value.ToString("yyyy-MM-dd"));
            Compare(differences, "fin", legislature.EndsOn?.ToString("yyyy-MM-dd"), legislatureRow.EndsOn?.ToString("yyyy-MM-dd"));
            Compare(differences, "referencia", legislature.Reference, legislatureRow.Reference);
            CompareSource(differences, legislature.Source, sourceRow, "de sus fechas");
            Report(conflicts, legislatureRow.Name!, differences);
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        foreach (var conflict in conflicts)
        {
            Console.WriteLine($"  Conflicto: {conflict}");
        }
        Console.WriteLine(conflicts.Count == 0 ? "Registrado: la base coincide con el lote." : "Lo que ya estaba no se ha cambiado.");
        return conflicts.Count == 0 ? 0 : 2;
    }

    internal static void Compare(List<string> differences, string field, string? inDatabase, string? inBatch)
    {
        if (inDatabase != inBatch)
        {
            differences.Add($"{field} «{inDatabase ?? "(vacío)"}» en la base, «{inBatch ?? "(vacío)"}» en el lote");
        }
    }

    /// <summary>La fuente de la base frente a la del lote: la página, su título y el día de la consulta.</summary>
    private static void CompareSource(List<string> differences, Source? inDatabase, SourceRow inBatch, string of)
    {
        if (inDatabase is null)
        {
            differences.Add($"la base no tiene la fuente {of}");
            return;
        }

        Compare(differences, $"URL de la fuente {of}", inDatabase.Url, inBatch.Url);
        Compare(differences, $"título de la fuente {of}", inDatabase.Title, inBatch.Title);
        Compare(differences, $"consulta de la fuente {of}",
            inDatabase.AccessedOn.ToString("yyyy-MM-dd"), inBatch.AccessedOn?.ToString("yyyy-MM-dd"));
    }

    internal static void Report(List<string> conflicts, string what, List<string> differences)
    {
        if (differences.Count == 0)
        {
            Console.WriteLine($"{what}: ya estaba igual.");
        }
        else
        {
            conflicts.Add($"{what}: {string.Join("; ", differences)}. No se cambia.");
        }
    }

    private static string Show(InstitutionScope? scope) => scope switch
    {
        InstitutionScope.State => "estatal",
        InstitutionScope.Regional => "autonómico",
        _ => "sin ámbito",
    };

    public sealed class Manifest
    {
        public InstitutionRow? Institution { get; init; }
        public LegislatureRow? Legislature { get; init; }
        public SourceRow? Source { get; init; }
        public string? Note { get; init; }
    }

    public sealed class InstitutionRow
    {
        public string? Slug { get; init; }
        public string? Name { get; init; }
        public string? ShortName { get; init; }

        [JsonConverter(typeof(JsonStringEnumConverter<InstitutionScope>))]
        public InstitutionScope? Scope { get; init; }

        public string? Territory { get; init; }
        public string? Reference { get; init; }
    }

    public sealed class LegislatureRow
    {
        public string? Name { get; init; }
        public DateOnly? StartsOn { get; init; }
        public DateOnly? EndsOn { get; init; }
        public string? Reference { get; init; }
    }

    public sealed class SourceRow
    {
        public string? Url { get; init; }
        public string? Title { get; init; }
        public string? Publisher { get; init; }
        public DateOnly? PublishedOn { get; init; }
        public DateOnly? AccessedOn { get; init; }
    }
}

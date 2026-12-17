using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Import;

/// <summary>
/// <c>cargar-bienes</c>: las declaraciones de bienes de un lote revisado a mano, documento por
/// documento (T20, D-42). Cada una entra como borrador, con su fuente oficial y sus partidas; una
/// persona la publica después en el panel. <c>comprobar</c> lee y comprueba el lote sin abrir la
/// base; <c>aplicar</c> da de alta lo que falta y nunca cambia lo que ya estaba: una diferencia
/// sale como conflicto y entonces no se aplica nada.
/// </summary>
public static partial class LoadAssetDeclarationsCommand
{
    public const string Name = "cargar-bienes";

    public const string Usage = """
        Uso: dotnet run --project api/ArchivoMunin.Api -- cargar-bienes ORDEN carpeta-del-lote
          comprobar   lee y comprueba el lote, sin abrir la base
          aplicar     aplica las migraciones pendientes y carga las declaraciones como borradores
        Formato y pasos: datos/congreso/xv/bienes-piloto/LEEME.md.
        """;

    private const string ManifestName = "lote.json";
    private const string CheckOrder = "comprobar";
    private const string ApplyOrder = "aplicar";
    private const int MaxReferenceLength = 200;

    [GeneratedRegex("^[A-Z]{3}$")]
    private static partial Regex CurrencyPattern();

    private static readonly JsonSerializerOptions ManifestOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public sealed record SourceRow(string? Url, string? Title, string? Publisher, DateOnly? PublishedOn, DateOnly? AccessedOn);

    public sealed record ItemRow(
        string? Category, string? OwnershipRight, decimal? SharePercent, string? ValueStatus, decimal? Value, string? Currency, string? Reference);

    public sealed record DeclarationRow(
        string? CodParlamentario, string? Person, DateOnly? DeclaredOn, string? Reason, string? Reference, SourceRow? Source, List<ItemRow>? Items);

    public sealed record Manifest(string? Institution, string? Legislature, string? Note, List<DeclarationRow>? Declarations);

    /// <summary>Los argumentos del comando, hasta el primero que empieza por «--», que es del host.</summary>
    public static string[] OwnArguments(string[] args) =>
        [.. args.Skip(1).TakeWhile(a => !a.StartsWith("--", StringComparison.Ordinal))];

    public static bool IsValid(string[] own) => own is [CheckOrder or ApplyOrder, _];

    public static bool NeedsDatabase(string[] own) => own is [ApplyOrder, _];

    /// <summary>
    /// Ejecuta la orden. Devuelve 0 si todo cuadra, 2 si la base ya tenía algo distinto (no se
    /// cambia nada) y 1 si el lote no vale o no se puede aplicar.
    /// </summary>
    public static async Task<int> RunAsync(MuninDbContext? db, string[] own)
    {
        var (manifest, errors) = await ReadAsync(RegisterInstitutionCommand.FindFolder(own[1]), Dates.MadridToday());
        foreach (var error in errors)
        {
            Console.Error.WriteLine(error);
        }

        if (manifest is null)
        {
            Console.Error.WriteLine("No se ha cargado nada.");
            return 1;
        }

        foreach (var row in manifest.Declarations!)
        {
            var reported = row.Items!.Count(i => i.ValueStatus == "reported");
            Console.WriteLine(
                $"  {row.Person} ({row.CodParlamentario}), {row.DeclaredOn:yyyy-MM-dd}: {row.Items!.Count} partidas, "
                + $"{reported} con valor informado y {row.Items.Count - reported} sin valor.");
        }

        if (own[0] == CheckOrder)
        {
            Console.WriteLine($"Comprobado: {manifest.Declarations.Count} declaraciones se pueden cargar. No se ha abierto la base.");
            return 0;
        }

        return await ApplyAsync(db!, manifest);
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
        if (manifest.Institution is null || !Public.Slugs.IsValid(manifest.Institution))
        {
            errors.Add($"{ManifestName}: «institution» tiene que ser el identificador de una institución registrada.");
        }
        RegisterInstitutionCommand.Text(manifest.Legislature, "legislature", 100, required: true, errors);

        if (manifest.Declarations is not { Count: > 0 } declarations)
        {
            errors.Add($"{ManifestName}: «declarations» no trae ninguna declaración.");
            return;
        }

        var keys = new HashSet<(string, DateOnly)>();
        foreach (var (row, i) in declarations.Select((d, i) => (d, i)))
        {
            var field = $"declarations[{i}]";
            if (row.CodParlamentario is null || !row.CodParlamentario.All(char.IsAsciiDigit) || row.CodParlamentario.Length is 0 or > 6)
            {
                errors.Add($"{ManifestName}: «{field}.codParlamentario» tiene que ser el número de la ficha.");
            }
            RegisterInstitutionCommand.Text(row.Person, $"{field}.person", 200, required: true, errors);
            if (row.DeclaredOn is not { } declaredOn || declaredOn > today)
            {
                errors.Add($"{ManifestName}: «{field}.declaredOn» falta o es posterior a hoy.");
            }
            else if (row.CodParlamentario is not null && !keys.Add((row.CodParlamentario, declaredOn)))
            {
                errors.Add($"{ManifestName}: «{field}» repite la persona y la fecha de otra declaración.");
            }
            if (row.Reason is not null && ParseReason(row.Reason) is null)
            {
                errors.Add($"{ManifestName}: «{field}.reason» es «start», «change», «end» o null si no consta.");
            }
            RegisterInstitutionCommand.Text(row.Reference, $"{field}.reference", MaxReferenceLength, required: false, errors);
            ValidateSource(row.Source, $"{field}.source", row.DeclaredOn, today, errors);

            if (row.Items is not { Count: > 0 } items)
            {
                errors.Add($"{ManifestName}: «{field}.items» no trae ninguna partida.");
                continue;
            }

            foreach (var (item, j) in items.Select((item, j) => (item, j)))
            {
                ValidateItem(item, $"{field}.items[{j}]", errors);
            }
        }
    }

    private static void ValidateSource(SourceRow? source, string field, DateOnly? declaredOn, DateOnly today, List<string> errors)
    {
        if (source is null)
        {
            errors.Add($"{ManifestName}: falta «{field}», el documento oficial.");
            return;
        }
        if (!Uri.TryCreate(source.Url, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps
            || source.Url!.Length > 2048)
        {
            errors.Add($"{ManifestName}: «{field}.url» tiene que ser una dirección https.");
        }
        RegisterInstitutionCommand.Text(source.Title, $"{field}.title", 300, required: true, errors);
        RegisterInstitutionCommand.Text(source.Publisher, $"{field}.publisher", 200, required: true, errors);
        if (source.AccessedOn is not { } accessedOn || accessedOn > today)
        {
            errors.Add($"{ManifestName}: «{field}.accessedOn» falta o es posterior a hoy.");
        }
        else if (source.PublishedOn is { } publishedOn && publishedOn > accessedOn)
        {
            errors.Add($"{ManifestName}: «{field}.publishedOn» es posterior a la consulta.");
        }
        if (declaredOn is { } date && source.PublishedOn is { } published && published < date)
        {
            errors.Add($"{ManifestName}: «{field}.publishedOn» es anterior a la fecha de la declaración.");
        }
    }

    private static void ValidateItem(ItemRow item, string field, List<string> errors)
    {
        if (ParseCategory(item.Category) is null)
        {
            errors.Add($"{ManifestName}: «{field}.category» no es un apartado del formulario.");
        }
        if (item.OwnershipRight is not null && ParseRight(item.OwnershipRight) is null)
        {
            errors.Add($"{ManifestName}: «{field}.ownershipRight» es «fullOwnership», «bareOwnership», «usufruct», «other» o null.");
        }
        if (item.SharePercent is { } share && (share <= 0 || share > 100 || decimal.Round(share, 2) != share))
        {
            errors.Add($"{ManifestName}: «{field}.sharePercent» va de 0 (sin incluir) a 100, con dos decimales como mucho.");
        }

        // «No consta» no lleva cifra ni moneda; «valor informado» lleva las dos. Nunca 0 por defecto (D-41).
        switch (ParseValueStatus(item.ValueStatus))
        {
            case AssetValueStatus.Reported:
                if (item.Value is not { } value || value < 0 || decimal.Round(value, 2) != value || value >= 1_000_000_000_000m)
                {
                    errors.Add($"{ManifestName}: «{field}.value» tiene que ser la cifra de la fuente, no negativa y con dos decimales como mucho.");
                }
                if (item.Currency is null || !CurrencyPattern().IsMatch(item.Currency))
                {
                    errors.Add($"{ManifestName}: «{field}.currency» tiene que ser un código ISO 4217, como «EUR».");
                }
                break;
            case AssetValueStatus.NotStated:
                if (item.Value is not null || item.Currency is not null)
                {
                    errors.Add($"{ManifestName}: «{field}» no consta: no lleva «value» ni «currency».");
                }
                break;
            default:
                errors.Add($"{ManifestName}: «{field}.valueStatus» es «reported» o «notStated».");
                break;
        }
        RegisterInstitutionCommand.Text(item.Reference, $"{field}.reference", MaxReferenceLength, required: true, errors);
    }

    private static async Task<int> ApplyAsync(MuninDbContext db, Manifest manifest)
    {
        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        await db.Database.MigrateAsync();
        if (pending.Count > 0)
        {
            Console.WriteLine($"Migraciones aplicadas: {string.Join(", ", pending)}.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        var positions = await db.Positions.Include(p => p.Person)
            .Where(p => p.Legislature.Institution.Slug == manifest.Institution
                && p.Legislature.Name == manifest.Legislature
                && !p.IsDemo && p.ExternalId != null)
            .ToListAsync();

        int added = 0, matched = 0, conflicts = 0;
        foreach (var row in manifest.Declarations!)
        {
            var position = positions.SingleOrDefault(p => p.ExternalId == row.CodParlamentario);
            if (position is null || position.Person.FullName != row.Person)
            {
                Console.Error.WriteLine(
                    $"{row.Person} ({row.CodParlamentario}): no hay un cargo de esa ficha en la {manifest.Legislature} con ese nombre. "
                    + "Importa antes a los diputados (importar-diputados). No se ha cargado nada.");
                return 1;
            }

            var declaredOn = row.DeclaredOn!.Value;
            var existing = await db.AssetDeclarations.Include(d => d.Source).Include(d => d.Items)
                .SingleOrDefaultAsync(d => d.PersonId == position.PersonId && d.DeclaredOn == declaredOn);
            if (existing is not null)
            {
                if (Same(existing, row))
                {
                    matched++;
                }
                else
                {
                    conflicts++;
                    Console.Error.WriteLine(
                        $"Conflicto: {row.Person} ya tiene una declaración del {declaredOn:yyyy-MM-dd} distinta del lote "
                        + $"(id {existing.Id}, {DescribeStatus(existing.Status)}). No se cambia.");
                }
                continue;
            }

            db.AssetDeclarations.Add(Build(row, position.Person, await SourceAsync(db, row.Source!)));
            added++;
        }

        if (conflicts > 0)
        {
            Console.Error.WriteLine($"{conflicts} conflictos: no se ha cargado nada. Revisa el lote o la base.");
            return 2;
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        Console.WriteLine($"Declaraciones nuevas en borrador: {added}. Coincidencias: {matched}.");
        return 0;
    }

    /// <summary>Una fuente con los mismos datos, si ya está, o una nueva: nunca se cambia una que ya existe (D-24).</summary>
    private static async Task<Source> SourceAsync(MuninDbContext db, SourceRow row)
    {
        var candidates = await db.Sources.Where(s => s.Url == row.Url && !s.IsDemo).ToListAsync();
        var same = candidates.FirstOrDefault(s => s.Title == row.Title && s.Publisher == row.Publisher
            && s.PublishedOn == row.PublishedOn && s.AccessedOn == row.AccessedOn);
        if (same is not null)
        {
            return same;
        }

        var source = new Source
        {
            Url = row.Url!,
            Title = row.Title!,
            Publisher = row.Publisher,
            PublishedOn = row.PublishedOn,
            AccessedOn = row.AccessedOn!.Value,
        };
        db.Sources.Add(source);
        return source;
    }

    private static AssetDeclaration Build(DeclarationRow row, Person person, Source source)
    {
        var declaration = new AssetDeclaration
        {
            Person = person,
            DeclaredOn = row.DeclaredOn!.Value,
            Reason = ParseReason(row.Reason),
            Source = source,
            Reference = row.Reference,
            Status = StatementStatus.Draft,
        };
        foreach (var (item, i) in row.Items!.Select((item, i) => (item, i)))
        {
            declaration.Items.Add(new AssetDeclarationItem
            {
                Position = i + 1,
                Category = ParseCategory(item.Category)!.Value,
                OwnershipRight = ParseRight(item.OwnershipRight),
                SharePercent = item.SharePercent,
                ValueStatus = ParseValueStatus(item.ValueStatus)!.Value,
                Value = item.Value,
                Currency = item.Currency,
                Reference = item.Reference,
            });
        }

        return declaration;
    }

    /// <summary>Si lo que está en la base es lo mismo que trae el lote: motivo, referencia, fuente y partidas.</summary>
    private static bool Same(AssetDeclaration existing, DeclarationRow row)
    {
        var source = row.Source!;
        if (existing.Reason != ParseReason(row.Reason) || existing.Reference != row.Reference
            || existing.Source.Url != source.Url || existing.Source.Title != source.Title
            || existing.Source.Publisher != source.Publisher || existing.Source.PublishedOn != source.PublishedOn
            || existing.Items.Count != row.Items!.Count)
        {
            return false;
        }

        var items = existing.Items.OrderBy(i => i.Position).ToList();
        return row.Items.Select((item, i) => (item, i)).All(pair =>
        {
            var (item, i) = pair;
            var stored = items[i];
            return stored.Category == ParseCategory(item.Category)
                && stored.OwnershipRight == ParseRight(item.OwnershipRight)
                && stored.SharePercent == item.SharePercent
                && stored.ValueStatus == ParseValueStatus(item.ValueStatus)
                && stored.Value == item.Value
                && stored.Currency == item.Currency
                && stored.Reference == item.Reference;
        });
    }

    private static string DescribeStatus(StatementStatus status) => status switch
    {
        StatementStatus.Published => "publicada",
        StatementStatus.Retired => "retirada",
        _ => "en borrador",
    };

    private static AssetDeclarationReason? ParseReason(string? name) => name switch
    {
        "start" => AssetDeclarationReason.Start,
        "change" => AssetDeclarationReason.Change,
        "end" => AssetDeclarationReason.End,
        _ => null,
    };

    private static AssetCategory? ParseCategory(string? name) => name switch
    {
        "realEstate" => AssetCategory.RealEstate,
        "deposits" => AssetCategory.Deposits,
        "securities" => AssetCategory.Securities,
        "vehicles" => AssetCategory.Vehicles,
        "debts" => AssetCategory.Debts,
        "other" => AssetCategory.Other,
        _ => null,
    };

    private static AssetRight? ParseRight(string? name) => name switch
    {
        "fullOwnership" => AssetRight.FullOwnership,
        "bareOwnership" => AssetRight.BareOwnership,
        "usufruct" => AssetRight.Usufruct,
        "other" => AssetRight.Other,
        _ => null,
    };

    private static AssetValueStatus? ParseValueStatus(string? name) => name switch
    {
        "reported" => AssetValueStatus.Reported,
        "notStated" => AssetValueStatus.NotStated,
        _ => null,
    };
}

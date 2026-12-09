using System.Text.Json;
using System.Text.Json.Serialization;
using ArchivoMunin.Api.Model;
using ArchivoMunin.Api.Panel;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Import;

/// <summary>
/// <c>registrar-grupos</c>: los grupos parlamentarios de una legislatura ya registrada, con su
/// periodo y su fuente, y los partidos a los que los vincula una fuente (CAN02, D-32). Un partido
/// que no está se crea como borrador: publicarlo exige la fuente de su nombre (D-24).
/// <c>comprobar</c> lee y comprueba el lote sin abrir la base; <c>aplicar</c> da de alta lo que
/// falta y nunca cambia lo que ya estaba: una diferencia sale como conflicto.
/// </summary>
public static class RegisterGroupsCommand
{
    public const string Name = "registrar-grupos";

    public const string Usage = """
        Uso: dotnet run --project api/ArchivoMunin.Api -- registrar-grupos ORDEN carpeta-del-lote
          comprobar   lee y comprueba el lote, sin abrir la base
          aplicar     aplica las migraciones pendientes y registra los grupos y sus vínculos
        Formato y pasos: docs/instituciones.md.
        """;

    private const string ManifestName = RegisterInstitutionCommand.ManifestName;
    private const string CheckOrder = "comprobar";
    private const string ApplyOrder = "aplicar";
    private const int MaxReferenceLength = 200;

    private static readonly JsonSerializerOptions ManifestOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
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
    /// cambia) y 1 si el lote no vale o no se puede aplicar.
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
            Console.Error.WriteLine("No se ha registrado nada.");
            return 1;
        }

        Console.WriteLine($"{manifest.Legislature} de «{manifest.Institution}»: {manifest.Groups!.Count} grupos.");
        foreach (var group in manifest.Groups)
        {
            var parties = group.Parties.Count == 0 ? "sin partido" : string.Join(", ", group.Parties.Select(p => p.Name));
            Console.WriteLine(
                $"  {group.Name}: desde el {group.StartsOn?.ToString("yyyy-MM-dd") ?? "(no consta)"}"
                + (group.EndsOn is { } endsOn ? $" hasta el {endsOn:yyyy-MM-dd}" : "") + $"; {parties}.");
        }

        if (own[0] == CheckOrder)
        {
            Console.WriteLine("Comprobado: el lote se puede registrar. No se ha abierto la base.");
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

        var sources = new Dictionary<string, SourceRow>(StringComparer.Ordinal);
        foreach (var (source, i) in (manifest.Sources ?? []).Select((s, i) => (s, i)))
        {
            var field = $"sources[{i}]";
            if (source.Key is null || source.Key.Length == 0 || !sources.TryAdd(source.Key, source))
            {
                errors.Add($"{ManifestName}: «{field}.key» falta o está repetida.");
            }
            RegisterInstitutionCommand.Text(source.Title, $"{field}.title", 300, required: true, errors);
            RegisterInstitutionCommand.Text(source.Publisher, $"{field}.publisher", 200, required: true, errors);
            if (!Uri.TryCreate(source.Url, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps)
            {
                errors.Add($"{ManifestName}: «{field}.url» tiene que ser una dirección https.");
            }
            if (source.AccessedOn is not { } accessedOn)
            {
                errors.Add($"{ManifestName}: falta «{field}.accessedOn», el día de la consulta.");
                continue;
            }
            if (accessedOn > today)
            {
                errors.Add($"{ManifestName}: «{field}.accessedOn» es posterior a hoy.");
            }
            if (source.PublishedOn > accessedOn)
            {
                errors.Add($"{ManifestName}: «{field}.publishedOn» es posterior a la consulta.");
            }
        }

        if (manifest.Groups is not { Count: > 0 } groups)
        {
            errors.Add($"{ManifestName}: «groups» no tiene ningún grupo.");
            return;
        }

        var names = new HashSet<string>(SameName.Instance);
        foreach (var (group, i) in groups.Select((g, i) => (g, i)))
        {
            var field = $"groups[{i}]";
            RegisterInstitutionCommand.Text(group.Name, $"{field}.name", 200, required: true, errors);
            if (group.Name is not null && !names.Add(group.Name))
            {
                errors.Add($"{ManifestName}: el grupo «{group.Name}» está repetido.");
            }
            RegisterInstitutionCommand.Text(group.ShortName, $"{field}.shortName", 40, required: false, errors);
            RegisterInstitutionCommand.Text(group.Reference, $"{field}.reference", MaxReferenceLength, required: true, errors);
            if (group.EndsOn is { } endsOn && group.StartsOn is { } startsOn && endsOn < startsOn)
            {
                errors.Add($"{ManifestName}: «{field}.endsOn» es anterior a «{field}.startsOn».");
            }
            if (Known(group.Source, $"{field}.source", sources, errors) is { AccessedOn: { } groupAccessed }
                && (group.StartsOn > groupAccessed || group.EndsOn > groupAccessed))
            {
                errors.Add($"{ManifestName}: las fechas de «{field}» son posteriores a la consulta de su fuente.");
            }

            var parties = new HashSet<string>(SameName.Instance);
            foreach (var (party, j) in group.Parties.Select((p, j) => (p, j)))
            {
                var partyField = $"{field}.parties[{j}]";
                RegisterInstitutionCommand.Text(party.Name, $"{partyField}.name", 200, required: true, errors);
                if (party.Name is not null && !parties.Add(party.Name))
                {
                    errors.Add($"{ManifestName}: el partido «{party.Name}» está repetido en «{group.Name}».");
                }
                RegisterInstitutionCommand.Text(party.Reference, $"{partyField}.reference", MaxReferenceLength, required: true, errors);
                if (party.Slug is not null && !Public.Slugs.IsValid(party.Slug))
                {
                    errors.Add($"{ManifestName}: «{partyField}.slug» no es un enlace válido.");
                }
                Known(party.Source, $"{partyField}.source", sources, errors);
            }
        }
    }

    private static SourceRow? Known(string? key, string field, Dictionary<string, SourceRow> sources, List<string> errors)
    {
        if (key is not null && sources.TryGetValue(key, out var source))
        {
            return source;
        }
        errors.Add($"{ManifestName}: «{field}» tiene que ser la «key» de una de «sources».");
        return null;
    }

    private static async Task<int> ApplyAsync(MuninDbContext db, Manifest manifest)
    {
        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        await db.Database.MigrateAsync();
        Console.WriteLine(pending.Count == 0
            ? "Migraciones: la base ya estaba al día."
            : $"Migraciones aplicadas: {string.Join(", ", pending)}.");

        await using var transaction = await db.Database.BeginTransactionAsync();

        var legislature = await db.Legislatures
            .Include(l => l.Institution)
            .SingleOrDefaultAsync(l => l.Institution.Slug == manifest.Institution && l.Name == manifest.Legislature);
        if (legislature is null)
        {
            Console.Error.WriteLine(
                $"No está la {manifest.Legislature} de «{manifest.Institution}»: regístrala antes con registrar-institucion. No se ha registrado nada.");
            return 1;
        }
        if (legislature.IsDemo || legislature.Institution.IsDemo)
        {
            Console.Error.WriteLine($"La {manifest.Legislature} de «{manifest.Institution}» es de demostración. No se ha registrado nada.");
            return 1;
        }

        // Un grupo no existe fuera de su legislatura.
        foreach (var group in manifest.Groups!)
        {
            if (group.StartsOn < legislature.StartsOn || (legislature.EndsOn is { } ends && (group.EndsOn ?? group.StartsOn) > ends))
            {
                Console.Error.WriteLine($"Las fechas de «{group.Name}» se salen de la {legislature.Name}. No se ha registrado nada.");
                return 1;
            }
        }

        var sourceRows = manifest.Sources!.ToDictionary(s => s.Key!, StringComparer.Ordinal);
        var sources = new Dictionary<string, Source>(StringComparer.Ordinal);
        async Task<Source> SourceAsync(string key)
        {
            if (sources.TryGetValue(key, out var found))
            {
                return found;
            }

            // La misma página consultada el mismo día se reutiliza. Las URL no son únicas en la
            // base, así que se busca en código (api/AGENTS.md).
            var row = sourceRows[key];
            var source = (await db.Sources
                    .Where(s => s.Title == row.Title && s.AccessedOn == row.AccessedOn && !s.IsDemo)
                    .ToListAsync())
                .FirstOrDefault(s => s.Url == row.Url)
                ?? db.Sources.Add(new Source
                {
                    Url = row.Url!,
                    Title = row.Title!,
                    Publisher = row.Publisher,
                    PublishedOn = row.PublishedOn,
                    AccessedOn = row.AccessedOn!.Value,
                }).Entity;
            sources[key] = source;
            return source;
        }

        var conflicts = new List<string>();
        var created = new Counts();
        var parties = new Dictionary<string, Party>(SameName.Instance);
        foreach (var row in manifest.Groups!)
        {
            var group = await db.ParliamentaryGroups
                .Include(g => g.Source)
                .Include(g => g.Parties).ThenInclude(l => l.Party)
                .Include(g => g.Parties).ThenInclude(l => l.Source)
                .SingleOrDefaultAsync(g => g.LegislatureId == legislature.Id && g.Name == row.Name);
            var groupExisted = group is not null;
            if (group is null)
            {
                group = db.ParliamentaryGroups.Add(new ParliamentaryGroup
                {
                    Legislature = legislature,
                    Name = row.Name!,
                    ShortName = row.ShortName,
                    StartsOn = row.StartsOn,
                    EndsOn = row.EndsOn,
                    Source = await SourceAsync(row.Source!),
                    Reference = row.Reference,
                }).Entity;
                created.Groups++;
            }
            else
            {
                var differences = new List<string>();
                RegisterInstitutionCommand.Compare(differences, "nombre corto", group.ShortName, row.ShortName);
                RegisterInstitutionCommand.Compare(differences, "inicio", Show(group.StartsOn), Show(row.StartsOn));
                RegisterInstitutionCommand.Compare(differences, "fin", Show(group.EndsOn), Show(row.EndsOn));
                RegisterInstitutionCommand.Compare(differences, "referencia", group.Reference, row.Reference);
                CompareSource(differences, group.Source, sourceRows[row.Source!]);
                RegisterInstitutionCommand.Report(conflicts, row.Name!, differences);
            }

            foreach (var partyRow in row.Parties)
            {
                var link = group.Parties.FirstOrDefault(l => SameName.Instance.Equals(l.Party.Name, partyRow.Name));

                // En un grupo que ya estaba, un partido que sus vínculos no tienen no se añade: puede
                // ser el mismo con el nombre corregido en el panel al publicarlo (D-32), y crearlo
                // otra vez lo duplicaría.
                if (link is null && groupExisted)
                {
                    conflicts.Add($"{row.Name} y {partyRow.Name}: el vínculo está en el lote y no en la base. No se crea.");
                    continue;
                }

                if (link is null)
                {
                    var party = await PartyAsync(db, parties, partyRow, created);
                    if (party is null)
                    {
                        return 1;
                    }

                    group.Parties.Add(new ParliamentaryGroupParty
                    {
                        Party = party,
                        Source = await SourceAsync(partyRow.Source!),
                        Reference = partyRow.Reference,
                    });
                    created.Links++;
                }
                else
                {
                    var differences = new List<string>();
                    RegisterInstitutionCommand.Compare(differences, "referencia", link.Reference, partyRow.Reference);
                    CompareSource(differences, link.Source, sourceRows[partyRow.Source!]);
                    RegisterInstitutionCommand.Report(conflicts, $"{row.Name} y {link.Party.Name}", differences);
                }
            }

            // Un vínculo de la base que el lote ya no trae no se borra: se avisa.
            foreach (var link in group.Parties.Where(l => l.Id != 0
                         && row.Parties.All(p => !SameName.Instance.Equals(p.Name, l.Party.Name))))
            {
                conflicts.Add($"{row.Name} y {link.Party.Name}: el vínculo está en la base y no en el lote. No se borra.");
            }
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        Console.WriteLine(
            $"Altas: {created.Groups} grupos, {created.Parties} partidos (en borrador) y {created.Links} vínculos. Conflictos: {conflicts.Count}.");
        foreach (var conflict in conflicts)
        {
            Console.WriteLine($"  Conflicto: {conflict}");
        }
        return conflicts.Count == 0 ? 0 : 2;
    }

    /// <summary>
    /// El partido de <c>slug</c>, si el lote lo da (uno que ya está, con otro nombre que el del
    /// boletín); si no, el que tiene ese nombre (la base no distingue tildes ni mayúsculas) o uno
    /// nuevo en borrador, sin fuente: el boletín lo nombra, pero la fuente del nombre de un partido
    /// es el Registro de Partidos o el BOE (D-24). Null si no se puede usar.
    /// </summary>
    private static async Task<Party?> PartyAsync(MuninDbContext db, Dictionary<string, Party> parties, PartyRow row, Counts created)
    {
        var name = row.Name!;
        if (row.Slug is { } wanted)
        {
            var bySlug = await db.Parties.SingleOrDefaultAsync(p => p.Slug == wanted);
            if (bySlug is null || bySlug.IsDemo)
            {
                Console.Error.WriteLine(bySlug is null
                    ? $"No hay ningún partido «{wanted}» para «{name}». No se ha registrado nada."
                    : $"El partido «{wanted}» de la base es de demostración. No se ha registrado nada.");
                return null;
            }
            return bySlug;
        }

        if (parties.TryGetValue(name, out var known))
        {
            return known;
        }

        var party = await db.Parties.SingleOrDefaultAsync(p => p.Name == name);
        if (party is { IsDemo: true })
        {
            Console.Error.WriteLine($"El partido «{name}» de la base es de demostración. No se ha registrado nada.");
            return null;
        }

        if (party is null)
        {
            var slug = await DirectoryEditing.FreeSlugAsync(db.Parties.Select(p => p.Slug), name, "partido", CancellationToken.None);
            party = db.Parties.Add(new Party { Slug = slug, Name = name, Status = PublicationStatus.Draft }).Entity;
            created.Parties++;
            Console.WriteLine($"Partido nuevo en borrador: {name} ({slug}).");
        }

        parties[name] = party;
        return party;
    }

    private static void CompareSource(List<string> differences, Source? inDatabase, SourceRow inBatch)
    {
        if (inDatabase is null)
        {
            differences.Add("la base no tiene su fuente");
            return;
        }

        RegisterInstitutionCommand.Compare(differences, "URL de la fuente", inDatabase.Url, inBatch.Url);
        RegisterInstitutionCommand.Compare(differences, "título de la fuente", inDatabase.Title, inBatch.Title);
        RegisterInstitutionCommand.Compare(differences, "consulta de la fuente", Show(inDatabase.AccessedOn), Show(inBatch.AccessedOn));
    }

    private static string? Show(DateOnly? date) => date?.ToString("yyyy-MM-dd");

    /// <summary>
    /// Dos nombres iguales sin distinguir tildes ni mayúsculas, como los compara la base
    /// (<c>utf8mb4_0900_ai_ci</c>): así el lote no da por distintos dos nombres que la base confunde.
    /// </summary>
    private sealed class SameName : IEqualityComparer<string>
    {
        public static readonly SameName Instance = new();

        public bool Equals(string? x, string? y) =>
            string.Equals(Key(x), Key(y), StringComparison.OrdinalIgnoreCase);

        public int GetHashCode(string text) => StringComparer.OrdinalIgnoreCase.GetHashCode(Key(text)!);

        private static string? Key(string? text) => text is null ? null : Texts.WithoutAccents(text);
    }

    private sealed class Counts
    {
        public int Groups { get; set; }
        public int Parties { get; set; }
        public int Links { get; set; }
    }

    public sealed class Manifest
    {
        public string? Institution { get; init; }
        public string? Legislature { get; init; }
        public List<SourceRow>? Sources { get; init; }
        public List<GroupRow>? Groups { get; init; }
        public string? Note { get; init; }
    }

    public sealed class SourceRow
    {
        public string? Key { get; init; }
        public string? Url { get; init; }
        public string? Title { get; init; }
        public string? Publisher { get; init; }
        public DateOnly? PublishedOn { get; init; }
        public DateOnly? AccessedOn { get; init; }
    }

    public sealed class GroupRow
    {
        public string? Name { get; init; }
        public string? ShortName { get; init; }
        public DateOnly? StartsOn { get; init; }
        public DateOnly? EndsOn { get; init; }
        public string? Source { get; init; }
        public string? Reference { get; init; }
        /// <summary>Vacía si el lote no la trae o la trae como null.</summary>
        public List<PartyRow> Parties { get => parties; init => parties = value ?? []; }

        private readonly List<PartyRow> parties = [];
    }

    public sealed class PartyRow
    {
        /// <summary>Como lo escribe la fuente.</summary>
        public string? Name { get; init; }

        /// <summary>
        /// Opcional: el partido de la base que es ese, si ya está con otro nombre (el del Registro,
        /// por ejemplo). Sin él, se reconoce por el nombre.
        /// </summary>
        public string? Slug { get; init; }

        public string? Source { get; init; }
        public string? Reference { get; init; }
    }
}

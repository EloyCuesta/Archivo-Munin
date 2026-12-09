using System.Text.Json;
using System.Text.Json.Nodes;
using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Import;

/// <summary>
/// Una fila del lote frente a la base: cómo queda, por qué y, si es válida, qué diputado es y qué
/// persona de la base le corresponde.
/// </summary>
internal sealed record PlannedRow(
    string Origin,
    string? ExternalId,
    string? Name,
    ImportOutcome Outcome,
    string? Detail,
    BatchDeputy? Deputy,
    int? PersonId);

/// <summary>
/// Lo que haría un lote con la base (D-27): cada fila es un alta, una coincidencia, un conflicto,
/// una retenida o una rechazada. Se calcula igual en la vista previa y al aplicar, para comprobar
/// que nada ha cambiado entre medias. No escribe nada.
/// </summary>
internal sealed class BatchPlan
{
    public required DeputyBatch Batch { get; init; }

    /// <summary>La institución del lote, si ya está en la base.</summary>
    public Institution? Institution { get; init; }

    /// <summary>La legislatura del lote, si ya está en la base.</summary>
    public Legislature? Legislature { get; init; }

    /// <summary>Por qué el lote no encaja con la base, si es así: entonces no hay filas.</summary>
    public string? Error { get; init; }

    public required IReadOnlyList<PlannedRow> Rows { get; init; }

    public int Count(ImportOutcome outcome) => Rows.Count(r => r.Outcome == outcome);

    public static async Task<BatchPlan> BuildAsync(MuninDbContext db, DeputyBatch batch)
    {
        var slug = batch.Institution.Slug;
        var institution = await db.Institutions.SingleOrDefaultAsync(i => i.Slug == slug);
        if (institution is { IsDemo: true })
        {
            return Failed(batch, $"la institución «{slug}» de la base es de demostración.");
        }

        var legislature = institution is null
            ? null
            : await db.Legislatures.SingleOrDefaultAsync(l => l.InstitutionId == institution.Id && l.Name == batch.LegislatureName);
        if (legislature is not null && (legislature.IsDemo || legislature.StartsOn != batch.LegislatureStartsOn))
        {
            return Failed(
                batch,
                $"la {legislature.Name} ya está en la base con inicio el {DeputyBatch.Show(legislature.StartsOn)}"
                + $"{(legislature.IsDemo ? ", como dato de demostración" : "")}, y el lote dice "
                + $"{DeputyBatch.Show(batch.LegislatureStartsOn)}. Revisa cuál es el correcto.");
        }

        // Una institución que se registra con su fuente (D-31) no la da de alta el importador.
        if (batch.Institution.MustBeRegistered && legislature is null)
        {
            return Failed(
                batch,
                $"la {batch.LegislatureName} de «{slug}» aún no está en la base. Regístrala antes, con su fuente: "
                + "dotnet run --project api/ArchivoMunin.Api -- registrar-institucion aplicar carpeta (docs/instituciones.md).");
        }

        // Lo importado en la legislatura, con su persona, y las pertenencias a sus grupos.
        var imported = legislature is null
            ? []
            : await db.Positions
                .Where(p => p.LegislatureId == legislature.Id && p.ExternalId != null)
                .Select(p => new ImportedPosition(
                    p.ExternalId!, p.PersonId, p.Person.FullName, p.Title, p.StartsOn, p.EndsOn, p.ElectoralList, p.Reference, p.SourceId))
                .ToListAsync();
        var groupMemberships = legislature is null
            ? []
            : await db.Memberships
                .Where(m => m.ParliamentaryGroup != null && m.ParliamentaryGroup.LegislatureId == legislature.Id)
                .Select(m => new GroupMembership(m.PersonId, m.SourceId, m.ParliamentaryGroup!.Name, m.StartsOn, m.EndsOn))
                .ToListAsync();
        var importedById = imported.ToDictionary(p => p.ExternalId, StringComparer.Ordinal);
        var people = await db.People.Select(p => new { p.Id, p.FullName, p.Slug }).ToListAsync();
        var peopleByName = people
            .GroupBy(p => NameKey(p.FullName))
            .ToDictionary(g => g.Key, g => g.OrderBy(p => p.Id).First());

        // Primero, las diferencias de lo ya importado; después, de qué nombres hay un cambio en el
        // historial del panel, para decirlo en el conflicto.
        var differences = new Dictionary<string, List<Difference>>(StringComparer.Ordinal);
        foreach (var deputy in batch.Deputies)
        {
            if (importedById.TryGetValue(deputy.ExternalId, out var position))
            {
                differences[deputy.ExternalId] = Compare(deputy, position, groupMemberships);
            }
        }

        var renamedIds = differences
            .Where(d => d.Value.Any(x => x.Field == NameField))
            .Select(d => importedById[d.Key].PersonId)
            .ToList();
        var renamedInPanel = (await db.Revisions
                .Where(r => r.PersonId != null && renamedIds.Contains(r.PersonId.Value))
                .Select(r => new { PersonId = r.PersonId!.Value, r.Changes })
                .ToListAsync())
            .Where(r => ChangesField(r.Changes, "fullName"))
            .Select(r => r.PersonId)
            .ToHashSet();

        var newNames = batch.Deputies
            .Where(d => !importedById.ContainsKey(d.ExternalId))
            .GroupBy(d => NameKey(d.FullName))
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToHashSet(StringComparer.Ordinal);

        var rows = new List<PlannedRow>();
        foreach (var deputy in batch.Deputies)
        {
            if (importedById.TryGetValue(deputy.ExternalId, out var position))
            {
                var found = differences[deputy.ExternalId];
                rows.Add(found.Count == 0
                    ? Row(deputy, ImportOutcome.Match, null, position.PersonId)
                    : Row(
                        deputy,
                        ImportOutcome.Conflict,
                        Describe(found, renamedInPanel.Contains(position.PersonId)),
                        position.PersonId));
                continue;
            }

            var nameKey = NameKey(deputy.FullName);
            if (peopleByName.TryGetValue(nameKey, out var namesake))
            {
                rows.Add(Row(
                    deputy,
                    ImportOutcome.Held,
                    $"ya hay una persona con el mismo nombre en la base («{namesake.Slug}»).",
                    namesake.Id));
            }
            else if (newNames.Contains(nameKey))
            {
                rows.Add(Row(deputy, ImportOutcome.Held, $"otra fila nueva del lote, con otro {batch.Institution.IdName}, tiene el mismo nombre.", null));
            }
            else
            {
                rows.Add(Row(deputy, ImportOutcome.New, null, null));
            }
        }

        rows.AddRange(batch.Rejected.Select(r => new PlannedRow(
            r.Origin, null, r.Name, ImportOutcome.Rejected, string.Join(" ", r.Problems), null, null)));

        return new BatchPlan { Batch = batch, Institution = institution, Legislature = legislature, Rows = rows };
    }

    /// <summary>Un nombre para comparar: sin tildes, en minúsculas y con un solo espacio entre palabras.</summary>
    public static string NameKey(string name) =>
        string.Join(' ', Texts.WithoutAccents(name).ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private const string NameField = "nombre";

    private static BatchPlan Failed(DeputyBatch batch, string error) => new() { Batch = batch, Error = error, Rows = [] };

    private static PlannedRow Row(BatchDeputy deputy, ImportOutcome outcome, string? detail, int? personId) =>
        new(deputy.Origin, deputy.ExternalId, deputy.FullName, outcome, detail, deputy, personId);

    /// <summary>Lo que la base dice distinto que el lote de un diputado ya importado.</summary>
    private static List<Difference> Compare(
        BatchDeputy deputy, ImportedPosition position, IReadOnlyList<GroupMembership> groupMemberships)
    {
        var found = new List<Difference>();
        Add(found, NameField, position.FullName, deputy.FullName);
        Add(found, "cargo", position.Title, deputy.Title);
        Add(found, "formación electoral", position.ElectoralList, deputy.ElectoralList);
        Add(found, "inicio del cargo", ShowDate(position.StartsOn), ShowDate(deputy.StartsOn));
        Add(found, "fin del cargo", ShowDate(position.EndsOn), ShowDate(deputy.LeftOn));
        Add(found, "referencia", position.Reference, deputy.Reference);

        // El grupo que se importó con este cargo: el de la persona con la misma fuente.
        var memberships = groupMemberships
            .Where(m => m.PersonId == position.PersonId && m.SourceId == position.SourceId)
            .ToList();
        if (memberships.Count > 1)
        {
            found.Add(new Difference("grupo", $"{memberships.Count} pertenencias con la fuente de este cargo", deputy.Group ?? "ninguno"));
            return found;
        }

        var membership = memberships.SingleOrDefault();
        if (membership is null || deputy.Group is null)
        {
            Add(found, "grupo", membership?.GroupName ?? "ninguno", deputy.Group ?? "ninguno");
            return found;
        }

        if (NameKey(membership.GroupName) != NameKey(deputy.Group))
        {
            found.Add(new Difference("grupo", membership.GroupName, deputy.Group));
        }

        Add(found, "alta en el grupo", ShowDate(membership.StartsOn), ShowDate(deputy.GroupStartsOn));
        Add(found, "baja en el grupo", ShowDate(membership.EndsOn), ShowDate(deputy.GroupEndsOn));
        return found;
    }

    private static void Add(List<Difference> found, string field, string? inDatabase, string? inBatch)
    {
        if (!string.Equals(inDatabase, inBatch, StringComparison.Ordinal))
        {
            found.Add(new Difference(field, inDatabase ?? "nada", inBatch ?? "nada"));
        }
    }

    private static string ShowDate(DateOnly? date) => date is { } value ? DeputyBatch.Show(value) : "sin fecha";

    private static string Describe(IEnumerable<Difference> found, bool renamedInPanel) =>
        string.Join("; ", found.Select(d =>
            $"{d.Field}: en la base «{d.InDatabase}»"
            + (d.Field == NameField && renamedInPanel ? " (cambiado en el panel)" : "")
            + $", en el lote «{d.InBatch}»")) + ".";

    /// <summary>Si un cambio del historial (D-25) toca ese campo.</summary>
    private static bool ChangesField(string changes, string field)
    {
        try
        {
            return JsonNode.Parse(changes) is JsonObject fields && fields.ContainsKey(field);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private sealed record ImportedPosition(
        string ExternalId, int PersonId, string FullName, string Title, DateOnly? StartsOn, DateOnly? EndsOn,
        string? ElectoralList, string? Reference, int SourceId);

    private sealed record GroupMembership(int PersonId, int SourceId, string GroupName, DateOnly? StartsOn, DateOnly? EndsOn);

    private sealed record Difference(string Field, string InDatabase, string InBatch);
}

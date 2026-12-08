using ArchivoMunin.Api.Model;
using ArchivoMunin.Api.Public;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace ArchivoMunin.Api.Import;

/// <summary>
/// <c>importar-diputados carpeta</c>: importa un lote de diputados del Congreso (D-26). Cada fila
/// válida que no se había importado da una persona en borrador, su cargo en la legislatura, su
/// grupo parlamentario y, como fuente de los tres, su ficha en la web del Congreso. Lo que ya
/// estaba no se toca: una fila ya importada se reconoce por su codParlamentario, y una persona
/// con el mismo nombre se deja para revisar, porque no se empareja solo por el nombre.
/// </summary>
public static class ImportDeputiesCommand
{
    public const string Name = "importar-diputados";

    public const string Usage = "Uso: dotnet run --project api/ArchivoMunin.Api -- importar-diputados carpeta-del-lote";

    private const string InstitutionSlug = "congreso-de-los-diputados";

    /// <summary>
    /// Devuelve el código de salida: 0 si todo el lote está en la base (importado ahora o antes),
    /// 2 si se ha importado lo válido y quedan filas sin importar, y 1 si no se ha importado nada
    /// (las migraciones pendientes, si las había, sí quedan aplicadas).
    /// </summary>
    public static async Task<int> RunAsync(MuninDbContext db, string folder)
    {
        var (batch, errors) = await CongressBatch.ReadAsync(folder, Dates.MadridToday());
        if (batch is null)
        {
            Console.Error.WriteLine($"No se ha importado nada: el lote de «{folder}» no se puede leer.");
            foreach (var error in errors)
            {
                Console.Error.WriteLine($"  - {error}");
            }

            return 1;
        }

        Console.WriteLine(
            $"Lote de «{folder}»: {CongressBatch.InstitutionName}, {batch.LegislatureName}, consultado el {CongressBatch.Show(batch.AccessedOn)}.");
        foreach (var file in batch.Files)
        {
            Console.WriteLine($"  {file.Path}: {file.Rows} filas ({file.Url}).");
        }

        Console.WriteLine($"Filas válidas: {batch.Deputies.Count}. Filas rechazadas, que no se importan: {batch.Rejected.Count}.");
        foreach (var row in batch.Rejected)
        {
            var name = row.Name is null ? "" : $" ({row.Name})";
            Console.WriteLine($"  - {row.Origin}{name}: {string.Join(" ", row.Problems)}");
        }

        if (batch.UnmatchedSearchRows > 0)
        {
            Console.WriteLine(
                $"Aviso: {batch.UnmatchedSearchRows} filas del buscador no casan con ninguna de los ficheros. Si son muchas, puede que no sean del mismo día.");
        }

        if (batch.Deputies.Count == 0)
        {
            Console.Error.WriteLine("No se ha importado nada: el lote no tiene ninguna fila válida.");
            return 1;
        }

        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        await db.Database.MigrateAsync();
        Console.WriteLine(pending.Count == 0
            ? "Migraciones: la base ya estaba al día."
            : $"Migraciones aplicadas: {string.Join(", ", pending)}.");

        // Todo o nada: si algo falla a medias, o choca con otra importación a la vez, no queda nada.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var institution = await db.Institutions.SingleOrDefaultAsync(i => i.Slug == InstitutionSlug);
        var institutionIsNew = institution is null;
        if (institution is null)
        {
            institution = new Institution { Slug = InstitutionSlug, Name = CongressBatch.InstitutionName, ShortName = "Congreso" };
            db.Institutions.Add(institution);
        }
        else if (institution.IsDemo)
        {
            Console.Error.WriteLine($"No se ha importado nada: la institución «{InstitutionSlug}» de la base es de demostración.");
            return 1;
        }

        var legislature = institutionIsNew
            ? null
            : await db.Legislatures.SingleOrDefaultAsync(l => l.InstitutionId == institution.Id && l.Name == batch.LegislatureName);
        var legislatureIsNew = legislature is null;
        if (legislature is null)
        {
            legislature = new Legislature { Institution = institution, Name = batch.LegislatureName, StartsOn = batch.LegislatureStartsOn };
            db.Legislatures.Add(legislature);
        }
        else if (legislature.IsDemo || legislature.StartsOn != batch.LegislatureStartsOn)
        {
            Console.Error.WriteLine(
                $"No se ha importado nada: la {legislature.Name} ya está en la base con inicio el {CongressBatch.Show(legislature.StartsOn)}"
                + $"{(legislature.IsDemo ? ", como dato de demostración" : "")}, y el lote dice {CongressBatch.Show(batch.LegislatureStartsOn)}. Revisa cuál es el correcto.");
            return 1;
        }

        // Lo que ya está en la base: los codParlamentario de la legislatura, sus grupos y las
        // personas, por nombre (sin distinguir tildes ni mayúsculas) y por enlace.
        HashSet<string> imported = legislatureIsNew
            ? []
            : (await db.Positions
                .Where(p => p.LegislatureId == legislature.Id && p.ExternalId != null)
                .Select(p => p.ExternalId!)
                .ToListAsync()).ToHashSet(StringComparer.Ordinal);
        var groups = legislatureIsNew
            ? new Dictionary<string, ParliamentaryGroup>()
            : (await db.ParliamentaryGroups.Where(g => g.LegislatureId == legislature.Id).ToListAsync())
                .GroupBy(g => NameKey(g.Name))
                .ToDictionary(g => g.Key, g => g.First());
        var people = await db.People.Select(p => new { p.FullName, p.Slug }).ToListAsync();
        var slugsByName = people.GroupBy(p => NameKey(p.FullName)).ToDictionary(g => g.Key, g => g.First().Slug);
        var takenSlugs = people.Select(p => p.Slug).ToHashSet(StringComparer.Ordinal);

        var toImport = batch.Deputies.Where(d => !imported.Contains(d.ExternalId)).ToList();
        var repeatedNames = toImport.GroupBy(d => NameKey(d.FullName)).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        var held = new List<(CongressDeputy Deputy, string Reason)>();
        var newGroups = new List<ParliamentaryGroup>();
        var created = 0;
        foreach (var deputy in toImport)
        {
            // Una persona con el mismo nombre puede ser la misma o no: se deja para revisar.
            var nameKey = NameKey(deputy.FullName);
            if (slugsByName.TryGetValue(nameKey, out var existingSlug))
            {
                held.Add((deputy, $"ya hay una persona con el mismo nombre en la base («{existingSlug}»)."));
                continue;
            }

            if (repeatedNames.Contains(nameKey))
            {
                held.Add((deputy, "otra fila del lote, con otro codParlamentario, tiene el mismo nombre."));
                continue;
            }

            var source = new Source
            {
                Url = batch.ProfileUrl(deputy.ExternalId),
                Title = batch.ProfileTitle(deputy.FullName),
                Publisher = CongressBatch.InstitutionName,
                AccessedOn = batch.AccessedOn,
            };
            var person = new Person
            {
                Slug = FreeSlug(takenSlugs, deputy.FullName),
                FullName = deputy.FullName,
                Status = PublicationStatus.Draft,
                Source = source,
            };
            db.People.Add(person);
            db.Positions.Add(new Position
            {
                Person = person,
                Legislature = legislature,
                Title = deputy.Title,
                StartsOn = deputy.FullStatusOn,
                EndsOn = deputy.LeftOn,
                ExternalId = deputy.ExternalId,
                ElectoralList = deputy.ElectoralList,
                Source = source,
            });

            if (deputy.Group is { } groupName)
            {
                var groupKey = NameKey(groupName);
                if (!groups.TryGetValue(groupKey, out var group))
                {
                    group = new ParliamentaryGroup { Legislature = legislature, Name = groupName };
                    groups[groupKey] = group;
                    newGroups.Add(group);
                    db.ParliamentaryGroups.Add(group);
                }

                db.Memberships.Add(new Membership
                {
                    Person = person,
                    ParliamentaryGroup = group,
                    StartsOn = deputy.GroupStartsOn,
                    EndsOn = deputy.GroupEndsOn,
                    Source = source,
                });
            }

            created++;
        }

        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException exception) when (exception.InnerException is MySqlException { Number: 1062 })
        {
            // Choque con un índice único: otra importación, o el panel, ha guardado a la vez el
            // mismo codParlamentario, el mismo enlace o el mismo grupo. Al repetir, se verá lo que
            // ya está. Cualquier otro error de la base sube tal cual.
            Console.Error.WriteLine(
                "No se ha importado nada: la base ha cambiado mientras se importaba (otra importación o una edición a la vez). Vuelve a ejecutar el comando.");
            return 1;
        }

        Console.WriteLine(
            $"Institución: {institution.Name} ({(institutionIsNew ? "nueva" : "ya estaba")}). "
            + $"Legislatura: {legislature.Name}, desde el {CongressBatch.Show(legislature.StartsOn)} ({(legislatureIsNew ? "nueva" : "ya estaba")}).");
        Console.WriteLine(newGroups.Count == 0
            ? "Grupos parlamentarios nuevos: ninguno."
            : $"Grupos parlamentarios nuevos ({newGroups.Count}): {string.Join("; ", newGroups.Select(g => g.Name))}.");
        Console.WriteLine(created == 1
            ? "Altas: 1 persona en borrador, con su cargo, su grupo si consta y su ficha del Congreso como fuente."
            : $"Altas: {created} personas en borrador, cada una con su cargo, su grupo si consta y su ficha del Congreso como fuente.");
        if (created > 0)
        {
            Console.WriteLine(
                "  No se publican hasta que alguien abra su ficha y la compruebe, ni antes de T11 (docs/fuentes-y-evidencias.md, «Cargos y pertenencias»).");
        }

        Console.WriteLine($"Ya importadas antes (mismo codParlamentario en la {legislature.Name}): {batch.Deputies.Count - toImport.Count}.");
        Console.WriteLine($"Sin importar por posible duplicado: {held.Count}.");
        foreach (var (deputy, reason) in held)
        {
            Console.WriteLine($"  - {deputy.Origin} ({deputy.FullName}, codParlamentario {deputy.ExternalId}): {reason}");
        }

        return batch.Rejected.Count + held.Count == 0 ? 0 : 2;
    }

    /// <summary>Un nombre para comparar: sin tildes, en minúsculas y con un solo espacio entre palabras.</summary>
    private static string NameKey(string name) =>
        string.Join(' ', Texts.WithoutAccents(name).ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Un enlace libre a partir del nombre, como en el panel: el nombre y, si ya existe, «-2», «-3»…</summary>
    private static string FreeSlug(HashSet<string> taken, string name)
    {
        var baseSlug = Slugs.FromName(name);
        if (baseSlug.Length == 0)
        {
            baseSlug = "persona";
        }

        var slug = baseSlug;
        for (var n = 2; taken.Contains(slug); n++)
        {
            slug = $"{baseSlug}-{n}";
        }

        taken.Add(slug);
        return slug;
    }
}

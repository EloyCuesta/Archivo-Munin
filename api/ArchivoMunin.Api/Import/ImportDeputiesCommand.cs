using System.Globalization;
using ArchivoMunin.Api.Model;
using ArchivoMunin.Api.Public;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace ArchivoMunin.Api.Import;

/// <summary>
/// <c>importar-diputados</c>: importa un lote de diputados en pasos separados (D-26, D-27): del
/// Congreso o, desde CAN04, del directorio de una legislatura del Parlamento de Cantabria (D-34).
/// La vista previa clasifica cada fila frente a la base y solo escribe en el registro de
/// importaciones; las decisiones resuelven los posibles duplicados; la aplicación crea las altas de esa
/// vista previa, si ni el lote ni la base han cambiado, y nunca toca lo que ya estaba. Aparte,
/// <c>comprobar</c> registra que alguien abrió la ficha de un cargo importado y la comparó con lo
/// importado, lo que el panel exige para publicar a la persona.
/// </summary>
public static class ImportDeputiesCommand
{
    public const string Name = "importar-diputados";

    public const string Usage = """
        Uso: dotnet run --project api/ArchivoMunin.Api -- importar-diputados ORDEN
          vista-previa carpeta-del-lote
          decidir número-de-vista-previa identificador misma-persona enlace-de-la-persona
          decidir número-de-vista-previa identificador otra-persona
          aplicar carpeta-del-lote número-de-vista-previa
          comprobar [institución] número-de-legislatura identificador [AAAA-MM-DD]
        El identificador es el codParlamentario en el Congreso y el enlace de la ficha en el
        Parlamento de Cantabria. Sin institución, «comprobar» es del Congreso.
        Cómo se revisa un lote: docs/importacion.md.
        """;

    private const string PreviewOrder = "vista-previa";
    private const string DecideOrder = "decidir";
    private const string ApplyOrder = "aplicar";
    private const string CheckOrder = "comprobar";
    private const string SamePersonWord = "misma-persona";
    private const string OtherPersonWord = "otra-persona";

    private const string Command = "dotnet run --project api/ArchivoMunin.Api -- importar-diputados";

    /// <summary>La institución de «comprobar» cuando no se nombra, como antes de CAN04.</summary>
    private static readonly string Congress = BatchInstitution.Congress.Slug;

    /// <summary>Cómo llama la fuente de esa institución al identificador de cada fila.</summary>
    private static string IdNameOf(string? institutionSlug) =>
        BatchInstitution.Known.FirstOrDefault(i => i.Slug == institutionSlug)?.IdName ?? "identificador";

    /// <summary>
    /// Los argumentos del comando: los que siguen a su nombre hasta el primero que empieza por
    /// «--», que ya es del host (por ejemplo, <c>--urls</c>).
    /// </summary>
    public static string[] OwnArguments(string[] args) =>
        [.. args.Skip(1).TakeWhile(a => !a.StartsWith("--", StringComparison.Ordinal))];

    /// <summary>Si los argumentos forman una orden conocida. Se comprueba antes de arrancar nada.</summary>
    public static bool IsValid(string[] own) => own switch
    {
        [PreviewOrder, _] => true,
        [ApplyOrder, _, var run] => Number(run) is not null,
        [DecideOrder, var run, _, SamePersonWord, _] => Number(run) is not null,
        [DecideOrder, var run, _, OtherPersonWord] => Number(run) is not null,
        [CheckOrder, var legislature, _] => Number(legislature) is <= 99,
        [CheckOrder, var first, var second, _] => Number(first) is <= 99 || (Number(first) is null && Number(second) is <= 99),
        [CheckOrder, var institution, var legislature, _, _] => Number(institution) is null && Number(legislature) is <= 99,
        _ => false,
    };

    /// <summary>
    /// Aplica las migraciones pendientes y ejecuta la orden. Devuelve el código de salida: 1 si no
    /// ha hecho nada; en la vista previa y la aplicación, 2 si quedan filas por revisar o sin
    /// importar (conflictos, retenidas sin decidir o rechazadas), y 0 si no.
    /// </summary>
    public static async Task<int> RunAsync(MuninDbContext db, string[] own)
    {
        await MigrateAsync(db);
        return own switch
        {
            [PreviewOrder, var folder] => await PreviewAsync(db, folder),
            [ApplyOrder, var folder, var run] => await ApplyAsync(db, folder, Number(run)!.Value),
            [DecideOrder, var run, var externalId, SamePersonWord, var slug] =>
                await DecideAsync(db, Number(run)!.Value, externalId, DuplicateDecision.SamePerson, slug),
            [DecideOrder, var run, var externalId, OtherPersonWord] =>
                await DecideAsync(db, Number(run)!.Value, externalId, DuplicateDecision.OtherPerson, null),
            [CheckOrder, var legislature, var externalId] => await CheckAsync(db, Congress, Number(legislature)!.Value, externalId, null),
            [CheckOrder, var legislature, var externalId, var date] when Number(legislature) is not null =>
                await CheckAsync(db, Congress, Number(legislature)!.Value, externalId, date),
            [CheckOrder, var institution, var legislature, var externalId] =>
                await CheckAsync(db, institution, Number(legislature)!.Value, externalId, null),
            [CheckOrder, var institution, var legislature, var externalId, var date] =>
                await CheckAsync(db, institution, Number(legislature)!.Value, externalId, date),
            _ => Fail(Usage),
        };
    }

    // ---- Vista previa ----------------------------------------------------------------------

    private static async Task<int> PreviewAsync(MuninDbContext db, string folder)
    {
        var batch = await ReadBatchAsync(db, ImportAction.Preview, folder, null);
        if (batch is null)
        {
            return 1;
        }

        var plan = await BatchPlan.BuildAsync(db, batch);
        if (plan.Error is not null)
        {
            return await RefuseAsync(db, NewRun(ImportAction.Preview, folder, batch, null), $"este lote no encaja con la base: {plan.Error}");
        }

        var run = NewRun(ImportAction.Preview, folder, batch, null);
        run.ExitCode = Pending(plan.Rows, decided: []) ? 2 : 0;
        run.Items.AddRange(plan.Rows.Select(ToItem));
        db.ImportRuns.Add(run);
        await db.SaveChangesAsync();

        Console.WriteLine(plan.Institution is null
            ? $"La institución ({batch.Institution.Name}) y la {batch.LegislatureName} aún no están en la base: se darán de alta al aplicar, si se importa alguna fila."
            : plan.Legislature is null
                ? $"La {batch.LegislatureName} aún no está en la base: se dará de alta al aplicar, si se importa alguna fila."
                : $"La institución y la {batch.LegislatureName} ya están en la base.");
        var newGroups = await NewGroupNamesAsync(db, plan);
        Console.WriteLine(newGroups.Count == 0
            ? "Grupos parlamentarios que aún no están en la base: ninguno."
            : $"Grupos parlamentarios que aún no están en la base ({newGroups.Count}), y se crean al aplicar con su primera alta: {string.Join("; ", newGroups)}.");
        PrintPlan(plan.Rows, batch.Institution.IdName, applied: false);
        Console.WriteLine($"Vista previa n.º {run.Id}: no ha cambiado ningún dato; solo queda en el registro de importaciones.");
        if (plan.Count(ImportOutcome.Held) > 0)
        {
            Console.WriteLine("Antes de aplicarla, decide cada retenida; si no, se queda sin importar:");
            Console.WriteLine($"  {Command} {DecideOrder} {run.Id} {batch.Institution.IdName} {SamePersonWord} enlace-de-la-persona");
            Console.WriteLine($"  {Command} {DecideOrder} {run.Id} {batch.Institution.IdName} {OtherPersonWord}");
        }

        if (plan.Count(ImportOutcome.New) + plan.Count(ImportOutcome.Held) > 0)
        {
            Console.WriteLine($"Cuando la hayas revisado, para aplicarla: {Command} {ApplyOrder} {folder} {run.Id}");
        }

        return run.ExitCode;
    }

    // ---- Revisión: decidir un posible duplicado --------------------------------------------

    private static async Task<int> DecideAsync(
        MuninDbContext db, int previewId, string externalId, DuplicateDecision decision, string? slug)
    {
        var preview = await db.ImportRuns.SingleOrDefaultAsync(r => r.Id == previewId);

        // Cada decisión queda en el registro, también la que no se guarda: cambiar una decisión no
        // borra el rastro de la anterior.
        var run = new ImportRun
        {
            Action = ImportAction.Decide,
            Folder = preview?.Folder,
            InstitutionSlug = preview?.InstitutionSlug,
            LegislatureNumber = preview?.LegislatureNumber,
            AccessedOn = preview?.AccessedOn,
            BatchHash = preview?.BatchHash,
            PreviewRunId = preview?.Id,
        };
        if (await PreviewProblemAsync(db, preview, previewId) is { } problem)
        {
            return await RefuseAsync(db, run, problem, DecisionRefused);
        }

        var idName = IdNameOf(preview?.InstitutionSlug);
        var item = await db.ImportRunItems.SingleOrDefaultAsync(
            i => i.RunId == previewId && i.ExternalId == externalId && i.Outcome == ImportOutcome.Held);
        if (item is null)
        {
            return await RefuseAsync(
                db, run, $"en la vista previa n.º {previewId} no hay ninguna fila retenida con el {idName} {externalId}.", DecisionRefused);
        }

        Person? person = null;
        if (decision == DuplicateDecision.SamePerson)
        {
            person = await db.People.SingleOrDefaultAsync(p => p.Slug == slug);
            var samePersonProblem = await SamePersonProblemAsync(db, person, slug!, item.Name!, preview!.LegislatureNumber, preview.InstitutionSlug);
            if (samePersonProblem is null
                && await db.ImportRunItems.AnyAsync(i => i.RunId == previewId && i.Id != item.Id && i.DecisionPersonId == person!.Id))
            {
                samePersonProblem = $"otra fila retenida de esta vista previa ya es «{person!.Slug}».";
            }

            if (samePersonProblem is not null)
            {
                return await RefuseAsync(db, run, $"{idName} {externalId}: {samePersonProblem}", DecisionRefused);
            }
        }

        item.Decision = decision;
        item.DecisionPersonId = person?.Id;
        run.Items.Add(new ImportRunItem
        {
            Origin = item.Origin,
            ExternalId = item.ExternalId,
            Name = item.Name,
            Outcome = ImportOutcome.Held,
            Detail = person is not null
                ? $"decidido en la vista previa n.º {previewId}: la misma persona que «{person.Slug}»."
                : $"decidido en la vista previa n.º {previewId}: otra persona con el mismo nombre.",
            PersonId = item.PersonId,
            Decision = decision,
            DecisionPersonId = person?.Id,
        });
        db.ImportRuns.Add(run);
        await db.SaveChangesAsync();

        Console.WriteLine(person is not null
            ? $"Decisión n.º {run.Id} guardada en la vista previa n.º {previewId}: {item.Name} ({idName} {externalId}) es «{person.Slug}». Al aplicar, se le añadirán el cargo y, si el lote lo trae, el grupo."
            : $"Decisión n.º {run.Id} guardada en la vista previa n.º {previewId}: {item.Name} ({idName} {externalId}) es otra persona. Al aplicar, se dará de alta aparte.");
        return 0;
    }

    // ---- Aplicación ------------------------------------------------------------------------

    private static async Task<int> ApplyAsync(MuninDbContext db, string folder, int previewId)
    {
        // La ejecución solo apunta a la vista previa si existe: es una clave foránea.
        var preview = await db.ImportRuns.Include(r => r.Items).SingleOrDefaultAsync(r => r.Id == previewId);
        int? previewRef = preview is null ? null : previewId;
        var batch = await ReadBatchAsync(db, ImportAction.Apply, folder, previewRef);
        if (batch is null)
        {
            return 1;
        }

        var refusal = await PreviewProblemAsync(db, preview, previewId);
        if (refusal is null && preview!.BatchHash != batch.Hash)
        {
            refusal = $"el lote no es el que se revisó en la vista previa n.º {previewId}: algún fichero ha cambiado. Haz otra vista previa.";
        }

        if (refusal is not null)
        {
            return await RefuseAsync(db, NewRun(ImportAction.Apply, folder, batch, previewRef), refusal);
        }

        var decisions = preview!.Items
            .Where(i => i.Outcome == ImportOutcome.Held && i.Decision is not null)
            .ToDictionary(i => i.ExternalId!, StringComparer.Ordinal);

        // Todo o nada: la comprobación de que la base no ha cambiado y las altas van en una
        // transacción. Si algo no cuadra, se deshace al salir del bloque sin confirmarla.
        var run = NewRun(ImportAction.Apply, folder, batch, previewId);
        var created = new Created();
        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            var plan = await BatchPlan.BuildAsync(db, batch);
            refusal = plan.Error is { } planError
                ? $"este lote no encaja con la base: {planError}"
                : Changes(preview.Items, plan.Rows, previewId) ?? await AddImportsAsync(db, plan, decisions, run, created);
            if (refusal is null)
            {
                run.ExitCode = Pending(plan.Rows, decisions.Keys) ? 2 : 0;
                db.ImportRuns.Add(run);
                try
                {
                    await db.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    // Una persona a la que se añadía un cargo ha cambiado a la vez en el panel.
                    refusal = "una persona a la que se añadía un cargo ha cambiado en el panel mientras se aplicaba. Haz otra vista previa.";
                }
                catch (DbUpdateException exception) when (exception.InnerException is MySqlException { Number: 1062 })
                {
                    // Choque con un índice único: otra importación, o el panel, ha guardado a la vez
                    // el mismo identificador, el mismo enlace o el mismo grupo. Cualquier otro
                    // error de la base sube tal cual.
                    refusal = "la base ha cambiado mientras se aplicaba (otra importación o una edición a la vez). Haz otra vista previa.";
                }
            }
        }

        if (refusal is not null)
        {
            // La transacción no se ha confirmado: no ha quedado nada. Se olvida lo preparado y
            // queda en el registro por qué.
            db.ChangeTracker.Clear();
            return await RefuseAsync(db, NewRun(ImportAction.Apply, folder, batch, previewId), refusal);
        }

        if (created.Institution || created.Legislature)
        {
            Console.WriteLine(created.Institution
                ? $"Dadas de alta la institución ({batch.Institution.Name}) y la {batch.LegislatureName}."
                : $"Dada de alta la {batch.LegislatureName}.");
        }

        Console.WriteLine(created.Groups.Count == 0
            ? "Grupos parlamentarios nuevos: ninguno."
            : $"Grupos parlamentarios nuevos ({created.Groups.Count}): {string.Join("; ", created.Groups)}.");
        PrintPlan(run.Items.Select(i => (i.Origin, i.ExternalId, i.Name, i.Outcome, i.Detail)), batch.Institution.IdName, applied: true);
        Console.WriteLine(run.Items.Any(i => i.Outcome == ImportOutcome.Linked)
            ? $"Aplicación n.º {run.Id} de la vista previa n.º {previewId}. De lo que ya estaba no ha cambiado nada, salvo el cargo (y el grupo, si el lote lo trae) añadido a las personas unidas."
            : $"Aplicación n.º {run.Id} de la vista previa n.º {previewId}. Lo que ya estaba no ha cambiado.");
        if (run.Items.Any(i => i.Outcome is ImportOutcome.New or ImportOutcome.Linked))
        {
            var institution = batch.Institution;
            var check = institution == BatchInstitution.Congress
                ? $"{Command} {CheckOrder} {batch.LegislatureNumber} {institution.IdName} AAAA-MM-DD"
                : $"{Command} {CheckOrder} {institution.Slug} {batch.LegislatureNumber} {institution.IdName} AAAA-MM-DD";
            Console.WriteLine(
                $"  Las altas son borradores, con su ficha ({institution.Name}) como fuente. La API no publica a nadie con un cargo importado hasta que alguien abre su ficha, la compara con lo importado y lo registra: {check}.");
        }

        return run.ExitCode;
    }

    /// <summary>Lo que ha creado una aplicación, además de las personas, para contarlo.</summary>
    private sealed class Created
    {
        public bool Institution { get; set; }

        public bool Legislature { get; set; }

        public List<string> Groups { get; } = [];
    }

    /// <summary>
    /// Añade al contexto las altas y los duplicados decididos, y cada fila a <paramref name="run"/>.
    /// Devuelve por qué no se puede, si una decisión ya no vale.
    /// </summary>
    private static async Task<string?> AddImportsAsync(
        MuninDbContext db, BatchPlan plan, IReadOnlyDictionary<string, ImportRunItem> decisions, ImportRun run, Created created)
    {
        var batch = plan.Batch;
        var toImport = plan.Rows
            .Where(r => r.Outcome == ImportOutcome.New || (r.Outcome == ImportOutcome.Held && decisions.ContainsKey(r.ExternalId!)))
            .ToHashSet();

        // La institución y la legislatura, solo si hay alguien que importar.
        var institution = plan.Institution;
        var legislature = plan.Legislature;
        if (toImport.Count > 0 && institution is null)
        {
            // Solo llega aquí una institución que el importador puede dar de alta: las que se
            // registran con su fuente las rechaza antes el plan.
            institution = new Institution
            {
                Slug = batch.Institution.Slug, Name = batch.Institution.Name, ShortName = batch.Institution.ShortName,
                Scope = batch.Institution.Scope,
            };
            db.Institutions.Add(institution);
            created.Institution = true;
        }

        if (toImport.Count > 0 && legislature is null)
        {
            legislature = new Legislature { Institution = institution!, Name = batch.LegislatureName, StartsOn = batch.LegislatureStartsOn };
            db.Legislatures.Add(legislature);
            created.Legislature = true;
        }

        var groups = plan.Legislature is null
            ? new Dictionary<string, ParliamentaryGroup>(StringComparer.Ordinal)
            : (await db.ParliamentaryGroups.Where(g => g.LegislatureId == plan.Legislature.Id).ToListAsync())
                .GroupBy(g => BatchPlan.NameKey(g.Name))
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var takenSlugs = (await db.People.Select(p => p.Slug).ToListAsync()).ToHashSet(StringComparer.Ordinal);
        var linked = new HashSet<int>();

        foreach (var row in plan.Rows)
        {
            var item = ToItem(row);
            run.Items.Add(item);
            if (!toImport.Contains(row) || row.Deputy is not { } deputy)
            {
                continue;
            }

            Person? existing = null;
            if (row.Outcome == ImportOutcome.Held && decisions[deputy.ExternalId].Decision == DuplicateDecision.SamePerson)
            {
                var personId = decisions[deputy.ExternalId].DecisionPersonId;
                existing = await db.People.SingleOrDefaultAsync(p => p.Id == personId);
                var problem = await SamePersonProblemAsync(db, existing, existing?.Slug ?? $"n.º {personId}", deputy.FullName, batch.LegislatureNumber, batch.Institution.Slug);
                if (problem is null && !linked.Add(existing!.Id))
                {
                    problem = $"otra fila retenida ya es «{existing.Slug}».";
                }

                if (problem is not null)
                {
                    return $"la decisión sobre el {batch.Institution.IdName} {deputy.ExternalId} ya no vale: {problem} Haz otra vista previa.";
                }

                // Se cambia su versión (UpdatedAt, el control de concurrencia): si el panel la
                // publica mientras tanto, el guardado de uno de los dos falla y no queda publicada
                // con un cargo sin comprobar.
                db.Entry(existing!).Property(p => p.UpdatedAt).IsModified = true;
            }

            // La ficha del diputado: la fuente de su nombre (si es nuevo), de su cargo y de su grupo,
            // con la última actualización de lo que se reutiliza, si consta (D-28).
            var source = new Source
            {
                Url = deputy.ProfileUrl,
                Title = deputy.ProfileTitle,
                Publisher = batch.Institution.Name,
                AccessedOn = batch.AccessedOn,
                LastUpdatedOn = deputy.SourceUpdatedOn,
            };
            var person = existing ?? new Person
            {
                Slug = FreeSlug(takenSlugs, deputy.FullName),
                FullName = deputy.FullName,
                Status = PublicationStatus.Draft,
                Source = source,
            };
            if (existing is null)
            {
                db.People.Add(person);
            }

            db.Positions.Add(new Position
            {
                Person = person,
                Legislature = legislature!,
                Title = deputy.Title,
                StartsOn = deputy.StartsOn,
                EndsOn = deputy.LeftOn,
                ExternalId = deputy.ExternalId,
                ElectoralList = deputy.ElectoralList,
                Reference = deputy.Reference,
                Source = source,
            });

            if (deputy.Group is { } groupName)
            {
                var groupKey = BatchPlan.NameKey(groupName);
                if (!groups.TryGetValue(groupKey, out var group))
                {
                    group = new ParliamentaryGroup { Legislature = legislature!, Name = groupName };
                    groups[groupKey] = group;
                    db.ParliamentaryGroups.Add(group);
                    created.Groups.Add(groupName);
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

            item.Outcome = existing is null ? ImportOutcome.New : ImportOutcome.Linked;
            item.Detail = existing is not null
                ? $"la misma persona que «{existing.Slug}», según la decisión."
                : row.Outcome == ImportOutcome.Held ? "otra persona con el mismo nombre, según la decisión." : null;
            item.PersonId = existing?.Id;
            item.Person = person;
        }

        return null;
    }

    /// <summary>
    /// Si la base ya no da lo mismo que en la vista previa: alguna fila ha pasado a otra clase (por
    /// ejemplo, de alta a retenida) o se compara con otra persona de la base (una retenida, con
    /// otra del mismo nombre). Lo que se aplica tiene que ser lo que se revisó.
    /// </summary>
    private static string? Changes(IReadOnlyList<ImportRunItem> previewItems, IReadOnlyList<PlannedRow> rows, int previewId)
    {
        var before = previewItems.ToDictionary(i => i.Origin, StringComparer.Ordinal);
        var changed = rows
            .Where(r => !before.TryGetValue(r.Origin, out var item)
                || item.Outcome != r.Outcome || item.ExternalId != r.ExternalId || item.PersonId != r.PersonId)
            .Select(r => !before.TryGetValue(r.Origin, out var item)
                ? $"{r.Origin} ({r.Name}) no estaba"
                : item.Outcome != r.Outcome
                    ? $"{r.Origin} ({r.Name}) era «{OutcomeName(item.Outcome)}» y ahora es «{OutcomeName(r.Outcome)}»"
                    : $"{r.Origin} ({r.Name}) ya no se compara con la misma persona de la base")
            .ToList();
        if (changed.Count == 0 && before.Count == rows.Count)
        {
            return null;
        }

        var shown = changed.Count == 0
            ? "no tiene las mismas filas"
            : string.Join("; ", changed.Take(5)) + (changed.Count > 5 ? $"; y {changed.Count - 5} más" : "");
        return $"la base ha cambiado desde la vista previa n.º {previewId}: {shown}. Haz otra vista previa.";
    }

    /// <summary>Los grupos de las altas y las retenidas que aún no están en la legislatura.</summary>
    private static async Task<List<string>> NewGroupNamesAsync(MuninDbContext db, BatchPlan plan)
    {
        var existing = plan.Legislature is null
            ? []
            : await db.ParliamentaryGroups.Where(g => g.LegislatureId == plan.Legislature.Id).Select(g => g.Name).ToListAsync();
        var keys = existing.Select(BatchPlan.NameKey).ToHashSet(StringComparer.Ordinal);
        return plan.Rows
            .Where(r => r.Outcome is ImportOutcome.New or ImportOutcome.Held)
            .Select(r => r.Deputy?.Group)
            .OfType<string>()
            .DistinctBy(BatchPlan.NameKey)
            .Where(g => !keys.Contains(BatchPlan.NameKey(g)))
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    // ---- Comprobación de la ficha ----------------------------------------------------------

    private static async Task<int> CheckAsync(
        MuninDbContext db, string institutionSlug, int legislatureNumber, string externalId, string? dateText)
    {
        var legislatureName = DeputyBatch.LegislatureNameOf(legislatureNumber);
        var idName = IdNameOf(institutionSlug);
        var position = await db.Positions
            .Include(p => p.Person)
            .Include(p => p.Source)
            .SingleOrDefaultAsync(p => p.ExternalId == externalId
                && p.Legislature.Name == legislatureName
                && p.Legislature.Institution.Slug == institutionSlug);
        if (position is null)
        {
            return await RefuseCheckAsync(
                db, institutionSlug, legislatureNumber, externalId, dateText,
                $"no hay ningún cargo importado con el {idName} {externalId} en la {legislatureName} de «{institutionSlug}».");
        }

        var memberships = await db.Memberships
            .Include(m => m.ParliamentaryGroup!).ThenInclude(g => g.Legislature)
            .Include(m => m.Party)
            .Where(m => m.PersonId == position.PersonId)
            .OrderBy(m => m.StartsOn)
            .ToListAsync();
        var problems = await ReviewProblemsAsync(db, position, memberships);

        // Si la última vista previa que trae este cargo da un conflicto, la base no coincide con el
        // lote oficial, y tampoco con la ficha: registrar la fecha alargaría lo que ya no vale (D-18).
        var latest = await db.ImportRunItems
            .Where(i => i.ExternalId == externalId
                && i.Run.Action == ImportAction.Preview
                && i.Run.InstitutionSlug == institutionSlug
                && i.Run.LegislatureNumber == legislatureNumber)
            .OrderByDescending(i => i.RunId)
            .Select(i => new { i.RunId, i.Outcome, i.Detail })
            .FirstOrDefaultAsync();
        if (latest is { Outcome: ImportOutcome.Conflict })
        {
            problems.Add($"la última vista previa que trae este cargo (n.º {latest.RunId}) da un conflicto, que aún no tiene cómo resolverse: {latest.Detail}");
        }

        Console.WriteLine($"Ficha: {position.Source.Url}");
        Console.WriteLine("Compara con ella lo importado:");
        Console.WriteLine($"  Nombre: {position.Person.FullName}");
        Console.WriteLine($"  Cargo: {position.Title}. Periodo: {Period(position.StartsOn, position.EndsOn)}");
        Console.WriteLine($"  Formación electoral: {position.ElectoralList ?? NoData}");
        if (position.Reference is { } reference)
        {
            Console.WriteLine($"  Dónde lo dice: {reference}");
        }

        var groups = memberships.Where(m => m.SourceId == position.SourceId && m.ParliamentaryGroup is not null).ToList();
        if (groups.Count == 0)
        {
            Console.WriteLine($"  Grupo: {NoData}");
        }

        foreach (var membership in groups)
        {
            Console.WriteLine($"  Grupo: {membership.ParliamentaryGroup!.Name}. Periodo: {Period(membership.StartsOn, membership.EndsOn)}");
        }

        Console.WriteLine(
            $"Fuente consultada el {DeputyBatch.Show(position.Source.AccessedOn)}; "
            + (position.CheckedOn is { } checkedOn ? $"ficha comprobada por última vez el {DeputyBatch.Show(checkedOn)}." : "ficha sin comprobar."));

        if (problems.Count > 0)
        {
            Console.Error.WriteLine("No se puede registrar la comprobación mientras haya esto:");
            foreach (var problem in problems)
            {
                Console.Error.WriteLine($"  - {problem}");
            }

            return dateText is null
                ? 1
                : await RefuseAsync(db, CheckRun(institutionSlug, legislatureNumber), $"{idName} {externalId}, {dateText}: {string.Join(" ", problems)}", CheckRefused, echoReason: false);
        }

        if (dateText is null)
        {
            var order = institutionSlug == Congress ? $"{legislatureNumber}" : $"{institutionSlug} {legislatureNumber}";
            Console.WriteLine($"Si todo coincide con la ficha: {Command} {CheckOrder} {order} {externalId} AAAA-MM-DD (el día en que la abriste). Si no coincide, no registres nada.");
            return 0;
        }

        var today = Dates.MadridToday();
        if (!DateOnly.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            || date > today || date < position.Source.AccessedOn)
        {
            return await RefuseCheckAsync(
                db,
                institutionSlug,
                legislatureNumber,
                externalId,
                dateText,
                $"la fecha tiene que ser el día en que abriste la ficha (AAAA-MM-DD), no posterior a hoy ni anterior a la consulta que ya consta ({DeputyBatch.Show(position.Source.AccessedOn)}).");
        }

        var before = position.Source.AccessedOn;
        position.Source.AccessedOn = date;
        position.CheckedOn = date;

        // Cambia también la versión de la persona (UpdatedAt, el control de concurrencia): la fuente
        // de la ficha puede ser la de su nombre, y un formulario del panel abierto antes la enviaría
        // con la fecha antigua. Así el panel avisa de que ha cambiado y pide volver a abrirla.
        db.Entry(position.Person).Property(p => p.UpdatedAt).IsModified = true;
        var run = CheckRun(institutionSlug, legislatureNumber);
        run.AccessedOn = date;
        run.Items.Add(new ImportRunItem
        {
            Origin = $"ficha de {position.Source.Publisher}, {legislatureName}",
            ExternalId = externalId,
            Name = position.Person.FullName,
            Outcome = ImportOutcome.Checked,
            Detail = $"{position.Source.Url}: consultada el {DeputyBatch.Show(date)}; antes constaba el {DeputyBatch.Show(before)}.",
            PersonId = position.PersonId,
        });
        db.ImportRuns.Add(run);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return await RefuseCheckAsync(
                db, institutionSlug, legislatureNumber, externalId, dateText, "la persona ha cambiado en el panel mientras se registraba. Vuelve a ejecutar la orden.");
        }

        Console.WriteLine(
            $"Comprobación n.º {run.Id} registrada: la ficha de {position.Person.FullName} se consultó el {DeputyBatch.Show(date)}. "
            + $"Esa es ahora la fecha de consulta de su fuente, que acredita su cargo{(groups.Count > 0 ? " y su grupo" : "")}"
            + (position.Person.SourceId == position.SourceId ? " y también su nombre." : ".")
            + (position.Person.Status == PublicationStatus.Published ? " Está publicada: la nueva fecha ya se ve en la web." : ""));
        return 0;
    }

    private const string NoData = "Sin dato publicado";

    private const string DecisionRefused = "No se ha guardado la decisión";

    private const string CheckRefused = "No se ha registrado la comprobación";

    private static ImportRun CheckRun(string institutionSlug, int legislatureNumber) => new()
    {
        Action = ImportAction.Check,
        InstitutionSlug = institutionSlug.Length <= 120 ? institutionSlug : institutionSlug[..120],
        LegislatureNumber = legislatureNumber,
    };

    /// <summary>
    /// Por qué no se registra una comprobación. Con fecha, era un intento de registrarla y queda en
    /// el registro; sin fecha, solo se consultaba, y no queda.
    /// </summary>
    private static async Task<int> RefuseCheckAsync(
        MuninDbContext db, string institutionSlug, int legislatureNumber, string externalId, string? dateText, string reason) =>
        dateText is null
            ? Fail($"No se puede comprobar: {reason}")
            : await RefuseAsync(db, CheckRun(institutionSlug, legislatureNumber), $"{IdNameOf(institutionSlug)} {externalId}, {dateText}: {reason}", CheckRefused);

    /// <summary>
    /// Lo que impide dar por revisado un cargo importado (D-18): una fuente que también citan otros
    /// registros, pertenencias que se solapan o un grupo fuera de su legislatura.
    /// </summary>
    private static async Task<List<string>> ReviewProblemsAsync(MuninDbContext db, Position position, List<Membership> memberships)
    {
        var problems = new List<string>();
        var sourceId = position.SourceId;
        var otherUses =
            await db.People.CountAsync(p => p.SourceId == sourceId && p.Id != position.PersonId)
            + await db.Parties.CountAsync(p => p.SourceId == sourceId)
            + await db.Statements.CountAsync(s => s.SourceId == sourceId)
            + await db.Positions.CountAsync(p => p.SourceId == sourceId && p.Id != position.Id)
            + await db.Memberships.CountAsync(m => m.SourceId == sourceId && m.PersonId != position.PersonId);
        if (otherUses > 0)
        {
            problems.Add(otherUses == 1
                ? "la fuente de este cargo la cita también otro registro, y renovar su fecha de consulta lo daría por comprobado también."
                : $"la fuente de este cargo la citan también otros {otherUses} registros, y renovar su fecha de consulta los daría por comprobados también.");
        }

        foreach (var kind in memberships.GroupBy(m => m.ParliamentaryGroupId is null ? "partido" : "grupo"))
        {
            var list = kind.ToList();
            for (var i = 0; i < list.Count; i++)
            {
                for (var j = i + 1; j < list.Count; j++)
                {
                    if (Overlap(list[i], list[j]))
                    {
                        problems.Add($"dos pertenencias a un {kind.Key} a la vez: {Describe(list[i])} y {Describe(list[j])}.");
                    }
                }
            }
        }

        foreach (var membership in memberships.Where(m => m.ParliamentaryGroup is not null))
        {
            var legislature = membership.ParliamentaryGroup!.Legislature;
            if (membership.StartsOn < legislature.StartsOn
                || (legislature.EndsOn is { } end && (membership.EndsOn is null || membership.EndsOn > end || membership.StartsOn > end)))
            {
                problems.Add($"{Describe(membership)} se sale de la {legislature.Name} ({Period(legislature.StartsOn, legislature.EndsOn)}).");
            }
        }

        return problems;
    }

    private static bool Overlap(Membership a, Membership b) =>
        (a.StartsOn ?? DateOnly.MinValue) <= (b.EndsOn ?? DateOnly.MaxValue)
        && (b.StartsOn ?? DateOnly.MinValue) <= (a.EndsOn ?? DateOnly.MaxValue);

    private static string Describe(Membership membership) =>
        $"{membership.ParliamentaryGroup?.Name ?? membership.Party?.Name} ({Period(membership.StartsOn, membership.EndsOn)})";

    private static string Period(DateOnly? startsOn, DateOnly? endsOn) => (startsOn, endsOn) switch
    {
        ({ } start, { } end) => $"Del {DeputyBatch.Show(start)} al {DeputyBatch.Show(end)}",
        ({ } start, null) => $"Desde el {DeputyBatch.Show(start)}, sin fecha de fin publicada",
        (null, { } end) => $"Hasta el {DeputyBatch.Show(end)}, sin fecha de inicio publicada",
        _ => NoData,
    };

    // ---- Comunes ---------------------------------------------------------------------------

    private static async Task MigrateAsync(MuninDbContext db)
    {
        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        await db.Database.MigrateAsync();
        Console.WriteLine(pending.Count == 0
            ? "Migraciones: la base ya estaba al día."
            : $"Migraciones aplicadas: {string.Join(", ", pending)}.");
    }

    /// <summary>Lee el lote y lo describe. Si no se puede leer, lo registra y devuelve null.</summary>
    private static async Task<DeputyBatch?> ReadBatchAsync(MuninDbContext db, ImportAction action, string folder, int? previewId)
    {
        var (batch, errors) = await DeputyBatch.ReadAsync(folder, Dates.MadridToday());
        if (batch is null)
        {
            var run = NewRun(action, folder, null, previewId);
            run.ExitCode = 1;
            run.Error = string.Join(" ", errors);
            db.ImportRuns.Add(run);
            await db.SaveChangesAsync();

            Console.Error.WriteLine($"No se ha hecho nada (ejecución n.º {run.Id} del registro): el lote de «{folder}» no se puede leer.");
            foreach (var error in errors)
            {
                Console.Error.WriteLine($"  - {error}");
            }

            return null;
        }

        Console.WriteLine(
            $"Lote de «{folder}»: {batch.Institution.Name}, {batch.LegislatureName}, consultado el {DeputyBatch.Show(batch.AccessedOn)}.");
        foreach (var file in batch.Files)
        {
            var updated = file.UpdatedOn is { } day ? $", actualizado el {DeputyBatch.Show(day)}" : "";
            Console.WriteLine($"  {file.Path}: {file.Rows} filas{updated} ({file.Url}).");
        }

        if (batch.UnmatchedSearchRows > 0)
        {
            Console.WriteLine(batch.UnmatchedSearchRows == 1
                ? "Aviso: 1 fila del buscador no casa con ninguna fila de los ficheros."
                : $"Aviso: {batch.UnmatchedSearchRows} filas del buscador no casan con ninguna fila de los ficheros. Si son muchas, puede que no sean del mismo día.");
        }

        return batch;
    }

    /// <summary>
    /// Registra una ejecución que no ha hecho nada, con el motivo, y lo dice: «No se ha hecho nada
    /// (ejecución n.º 3 del registro): motivo». Sin <paramref name="echoReason"/>, el motivo ya se ha
    /// mostrado y solo da el número.
    /// </summary>
    private static async Task<int> RefuseAsync(
        MuninDbContext db, ImportRun run, string reason, string lead = "No se ha hecho nada", bool echoReason = true)
    {
        run.ExitCode = 1;
        run.Error = reason;
        db.ImportRuns.Add(run);
        await db.SaveChangesAsync();
        Console.Error.WriteLine(echoReason
            ? $"{lead} (ejecución n.º {run.Id} del registro): {reason}"
            : $"{lead} (ejecución n.º {run.Id} del registro).");
        return 1;
    }

    /// <summary>
    /// Por qué esa ejecución no se puede revisar ni aplicar: no existe, no es una vista previa que
    /// llegara a clasificar el lote o ya se aplicó.
    /// </summary>
    private static async Task<string?> PreviewProblemAsync(MuninDbContext db, ImportRun? preview, int previewId)
    {
        if (preview is null)
        {
            return $"no hay ninguna ejecución n.º {previewId} en el registro.";
        }

        if (preview.Action != ImportAction.Preview || preview.ExitCode == 1)
        {
            return $"la ejecución n.º {previewId} no es una vista previa con el lote clasificado.";
        }

        var applied = await db.ImportRuns
            .Where(r => r.PreviewRunId == previewId && r.Action == ImportAction.Apply && r.ExitCode != 1)
            .Select(r => (int?)r.Id)
            .FirstOrDefaultAsync();
        return applied is { } appliedId
            ? $"la vista previa n.º {previewId} ya se aplicó (aplicación n.º {appliedId}). Para volver a aplicar el lote, haz otra."
            : null;
    }

    /// <summary>
    /// Por qué una fila retenida no se puede unir a esa persona: no existe, es de la demo, no tiene
    /// el mismo nombre, está publicada o ya tiene un cargo importado en la legislatura.
    /// </summary>
    private static async Task<string?> SamePersonProblemAsync(
        MuninDbContext db, Person? person, string slug, string name, int? legislatureNumber, string? institutionSlug)
    {
        if (person is null)
        {
            return $"no hay ninguna persona con el enlace «{slug}».";
        }

        if (person.IsDemo)
        {
            return $"«{person.Slug}» es de la demo.";
        }

        // Exactamente el mismo nombre: si solo difiriera en tildes o mayúsculas, la unión dejaría un
        // conflicto de nombre en cada vista previa. Se corrige antes en el panel.
        if (!string.Equals(person.FullName, name, StringComparison.Ordinal))
        {
            return BatchPlan.NameKey(person.FullName) == BatchPlan.NameKey(name)
                ? $"«{person.Slug}» se llama {person.FullName}, y la fila, {name}: para unirlas, el nombre tiene que ser exactamente el de la ficha. Si es la misma persona, corrige antes su nombre en el panel y vuelve a decidir."
                : $"«{person.Slug}» se llama {person.FullName}, no {name}.";
        }

        // Su cargo y su grupo se verían en la web antes de comprobar la ficha.
        if (person.Status != PublicationStatus.Draft)
        {
            return $"«{person.Slug}» ya está publicada, y lo importado se vería en la web antes de comprobar la ficha. Deja la fila sin decidir: se queda sin importar.";
        }

        var legislatureName = legislatureNumber is { } number ? DeputyBatch.LegislatureNameOf(number) : null;
        var alreadyImported = await db.Positions.AnyAsync(p => p.PersonId == person.Id
            && p.ExternalId != null
            && p.Legislature.Name == legislatureName
            && p.Legislature.Institution.Slug == institutionSlug);
        return alreadyImported
            ? $"«{person.Slug}» ya tiene un cargo importado en la {legislatureName}, con otro {IdNameOf(institutionSlug)}."
            : null;
    }

    private static ImportRun NewRun(ImportAction action, string folder, DeputyBatch? batch, int? previewId) => new()
    {
        Action = action,
        Folder = folder.Length <= 500 ? folder : folder[..500],
        InstitutionSlug = batch?.Institution.Slug,
        LegislatureNumber = batch?.LegislatureNumber,
        AccessedOn = batch?.AccessedOn,
        BatchHash = batch?.Hash,
        PreviewRunId = previewId,
    };

    private static ImportRunItem ToItem(PlannedRow row) => new()
    {
        Origin = row.Origin,
        ExternalId = row.ExternalId,
        Name = row.Name,
        Outcome = row.Outcome,
        Detail = row.Detail,
        PersonId = row.PersonId,
    };

    /// <summary>Si queda algo por revisar o sin importar: conflictos, retenidas sin decidir o rechazadas.</summary>
    private static bool Pending(IEnumerable<PlannedRow> rows, IEnumerable<string> decided)
    {
        var decidedIds = decided.ToHashSet(StringComparer.Ordinal);
        return rows.Any(r => r.Outcome is ImportOutcome.Conflict or ImportOutcome.Rejected
            || (r.Outcome == ImportOutcome.Held && !decidedIds.Contains(r.ExternalId!)));
    }

    private static void PrintPlan(IEnumerable<PlannedRow> rows, string idName, bool applied) =>
        PrintPlan(rows.Select(r => (r.Origin, r.ExternalId, r.Name, r.Outcome, r.Detail)), idName, applied);

    private static void PrintPlan(
        IEnumerable<(string Origin, string? ExternalId, string? Name, ImportOutcome Outcome, string? Detail)> rows,
        string idName,
        bool applied)
    {
        var byOutcome = rows.ToLookup(r => r.Outcome);
        var sections = new (ImportOutcome Outcome, string Title, char Mark, bool Detailed)[]
        {
            (ImportOutcome.New, applied ? "Altas creadas, en borrador" : "Altas, que se crearán en borrador", '+', true),
            (ImportOutcome.Linked, "Unidas a una persona que ya estaba, según la decisión", '=', true),
            (ImportOutcome.Match, "Coincidencias: ya importadas, y la base dice lo mismo", ' ', false),
            (ImportOutcome.Conflict, "Conflictos: ya importadas, y la base dice otra cosa, que no se toca", '!', true),
            (ImportOutcome.Held, applied ? "Retenidas sin decidir, que no se han importado" : "Retenidas por posible duplicado, a la espera de una decisión", '?', true),
            (ImportOutcome.Rejected, "Rechazadas, que no se importan", '-', true),
        };
        foreach (var (outcome, title, mark, detailed) in sections)
        {
            var list = byOutcome[outcome].ToList();
            if (outcome == ImportOutcome.Linked && list.Count == 0)
            {
                continue;
            }

            Console.WriteLine($"{title}: {list.Count}.");
            if (!detailed)
            {
                continue;
            }

            foreach (var row in list)
            {
                var who = row.Name is null ? "" : row.ExternalId is null ? $" ({row.Name})" : $" ({row.Name}, {idName} {row.ExternalId})";
                Console.WriteLine($"  {mark} {row.Origin}{who}{(row.Detail is null ? "." : $": {row.Detail}")}");
            }
        }
    }

    private static string OutcomeName(ImportOutcome outcome) => outcome switch
    {
        ImportOutcome.New => "alta",
        ImportOutcome.Match => "coincidencia",
        ImportOutcome.Conflict => "conflicto",
        ImportOutcome.Held => "retenida",
        ImportOutcome.Rejected => "rechazada",
        ImportOutcome.Linked => "unida a una persona que ya estaba",
        ImportOutcome.Checked => "comprobada",
        _ => outcome.ToString(),
    };

    /// <summary>Un número positivo escrito solo con cifras, o null.</summary>
    private static int? Number(string text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0 ? number : null;

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }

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

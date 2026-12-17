using System.Globalization;
using System.Security.Claims;
using System.Text.RegularExpressions;
using ArchivoMunin.Api.Model;
using ArchivoMunin.Api.Public;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Panel;

/// <summary>
/// Lo que envía el formulario de un concepto económico (T17). <c>amount</c> llega como texto
/// («1234,56» o «1234.56») y vacío significa que la fuente no da la cuantía. <c>version</c> es la
/// que leyó el formulario; <c>reason</c>, el motivo de una corrección de lo publicado.
/// </summary>
public sealed record EconomicConceptInput(
    string? Name,
    string? Nature,
    int? InstitutionId,
    string? Role,
    int? PositionId,
    string? Amount,
    string? Currency,
    string? Unit,
    string? StartsOn,
    string? EndsOn,
    SourceInput? Source,
    string? Reference,
    string? Reason,
    int? Version);

/// <summary>Lo que envían «Publicar» y «Retirar»: la versión que leyó el formulario y, al retirar, el motivo.</summary>
public sealed record EconomicConceptStateInput(int? Version, string? Reason);

/// <summary>A qué se refiere un concepto, tal como lo ve el panel: la institución y el cargo de la norma, o el cargo de una persona.</summary>
public sealed record PanelConceptScope(
    int? InstitutionId,
    string Institution,
    string? Role,
    int? PositionId,
    string? Position,
    string? PersonSlug,
    string? Person,
    string? PersonStatus);

/// <summary>Un concepto en la lista del panel, en cualquier estado.</summary>
public sealed record PanelEconomicConceptSummary(
    int Id,
    string Name,
    string Nature,
    PanelConceptScope Scope,
    decimal? Amount,
    string? Currency,
    string? Unit,
    DateOnly? StartsOn,
    DateOnly? EndsOn,
    string Status,
    bool IsDemo,
    int Version);

/// <summary>Un concepto en su página del panel, con su fuente y su historial.</summary>
public sealed record PanelEconomicConcept(
    int Id,
    string Name,
    string Nature,
    PanelConceptScope Scope,
    decimal? Amount,
    string? Currency,
    string? Unit,
    DateOnly? StartsOn,
    DateOnly? EndsOn,
    PanelSource Source,
    string? Reference,
    string Status,
    bool IsDemo,
    int Version,
    IReadOnlyList<PanelRevision> Revisions);

/// <summary>Una institución que se puede elegir para un baremo.</summary>
public sealed record PanelConceptInstitutionOption(int Id, string Name, bool IsDemo);

/// <summary>Un cargo de una persona que se puede elegir para una cifra declarada o un pago.</summary>
public sealed record PanelConceptPositionOption(
    int Id,
    string Person,
    string Title,
    string Legislature,
    string Institution,
    DateOnly? StartsOn,
    DateOnly? EndsOn,
    bool IsDemo);

/// <summary>Lo que se puede elegir en el formulario.</summary>
public sealed record PanelConceptOptions(
    IReadOnlyList<PanelConceptInstitutionOption> Institutions,
    IReadOnlyList<PanelConceptPositionOption> Positions);

/// <summary>
/// Las rutas del panel para los conceptos económicos (T17): crear un borrador, guardarlo,
/// publicarlo, corregir lo publicado con un motivo y retirarlo. Como las posiciones (T14), cada
/// cambio sube la versión, que es el control de concurrencia; como las citas (D-25), cada cambio
/// queda en el historial con su cuenta. Exigen sesión (D-23).
/// </summary>
public static partial class EconomicConceptsPanelEndpoints
{
    public const int MaxNameLength = 200;
    public const int MaxRoleLength = 120;

    /// <summary>Hasta diez cifras enteras y dos decimales, con coma o punto: lo que cabe en decimal(12,2).</summary>
    [GeneratedRegex(@"^\d{1,10}(?:[.,]\d{1,2})?$")]
    private static partial Regex AmountPattern();

    [GeneratedRegex("^[A-Z]{3}$")]
    private static partial Regex CurrencyPattern();

    private const string Record = "este concepto";

    public static void MapPanelEconomicConcepts(this IEndpointRouteBuilder app)
    {
        var concepts = app.MapGroup("/panel/economic-concepts")
            .WithMetadata(new RequestSizeLimitAttribute(DirectoryEditing.MaxBodyBytes));
        concepts.MapGet("", List);
        concepts.MapGet("/options", Options);
        concepts.MapGet("/{id:int}", Get);
        concepts.MapPost("", Create);
        concepts.MapPut("/{id:int}", Update);
        concepts.MapPost("/{id:int}/publish", Publish);
        concepts.MapPost("/{id:int}/retire", Retire);
    }

    private static async Task<IResult> List(MuninDbContext db, CancellationToken cancellationToken)
    {
        var rows = await Query(db.EconomicConcepts.AsNoTracking())
            .OrderByDescending(c => c.UpdatedAt)
            .ThenByDescending(c => c.Id)
            .ToListAsync(cancellationToken);
        return Results.Ok(rows.Select(c => new PanelEconomicConceptSummary(
            c.Id, c.Name, EconomicConceptText.NatureName(c.Nature), ScopeOf(c), c.Amount, c.Currency,
            EconomicConceptText.UnitName(c.Unit), c.StartsOn, c.EndsOn, DirectoryEditing.StatusName(c.Status), c.IsDemo, c.Version)));
    }

    /// <summary>Las instituciones y los cargos que se pueden elegir. Los de la demo van marcados: el panel no los usa en conceptos nuevos.</summary>
    private static async Task<IResult> Options(MuninDbContext db, CancellationToken cancellationToken)
    {
        var institutions = await db.Institutions.AsNoTracking()
            .OrderBy(i => i.Name)
            .Select(i => new PanelConceptInstitutionOption(i.Id, i.Name, i.IsDemo))
            .ToListAsync(cancellationToken);
        var positions = await db.Positions.AsNoTracking()
            .OrderBy(p => p.Person.FullName)
            .ThenBy(p => p.StartsOn)
            .Select(p => new PanelConceptPositionOption(
                p.Id, p.Person.FullName, p.Title, p.Legislature.Name, p.Legislature.Institution.Name,
                p.StartsOn, p.EndsOn, p.IsDemo))
            .ToListAsync(cancellationToken);
        return Results.Ok(new PanelConceptOptions(institutions, positions));
    }

    private static async Task<IResult> Get(int id, MuninDbContext db, CancellationToken cancellationToken)
    {
        var concept = await FindAsync(db.EconomicConcepts.AsNoTracking(), id, cancellationToken);
        return concept is null ? NotFound(id) : Results.Ok(await ToPanelAsync(concept, db, cancellationToken));
    }

    private static Task<IResult> Create(
        EconomicConceptInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken) =>
        SaveAsync(new EconomicConcept { Name = "" }, input, db, user, loggerFactory, cancellationToken);

    private static async Task<IResult> Update(
        int id, EconomicConceptInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var concept = await FindAsync(db.EconomicConcepts, id, cancellationToken);
        return concept is null ? NotFound(id) : await SaveAsync(concept, input, db, user, loggerFactory, cancellationToken);
    }

    /// <summary>
    /// Publica el concepto. Hace falta una fuente que no sea de demostración: la demo solo
    /// publica lo que carga <c>cargar-demo</c>. Sobre uno publicado, no cambia nada.
    /// </summary>
    private static async Task<IResult> Publish(
        int id, EconomicConceptStateInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var concept = await FindAsync(db.EconomicConcepts, id, cancellationToken);
        if (concept is null)
        {
            return NotFound(id);
        }

        if (concept.Status == StatementStatus.Retired)
        {
            return RetiredConflict(id);
        }

        if (CheckVersion(input?.Version, concept) is { } stale)
        {
            return stale;
        }

        if (concept.Status == StatementStatus.Published)
        {
            return Results.Ok(await ToPanelAsync(concept, db, cancellationToken));
        }

        if (concept.Source.IsDemo)
        {
            var errors = new FormErrors();
            errors.Add("source", "Para publicar un concepto hace falta una fuente que no sea de demostración.");
            return errors.ToResult();
        }

        var before = Revisions.Of(concept);
        concept.Status = StatementStatus.Published;
        concept.Version++;
        Revisions.Add(db, user, concept, RevisionAction.Published, Revisions.Changes(before, Revisions.Of(concept))!, null);
        if (await TrySaveAsync(db, cancellationToken) is { } conflict)
        {
            return conflict;
        }

        loggerFactory.CreateLogger("Panel.Conceptos").LogInformation(
            "Concepto económico {Concepto} publicado por la cuenta {Cuenta}.", concept.Id, DirectoryEditing.AccountId(user));
        return Results.Ok(await ToPanelAsync(concept, db, cancellationToken));
    }

    /// <summary>Retira el concepto con un motivo: deja de verse en la web. No tiene vuelta atrás.</summary>
    private static async Task<IResult> Retire(
        int id, EconomicConceptStateInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var concept = await FindAsync(db.EconomicConcepts, id, cancellationToken);
        if (concept is null)
        {
            return NotFound(id);
        }

        if (concept.Status == StatementStatus.Retired)
        {
            return Results.Ok(await ToPanelAsync(concept, db, cancellationToken));
        }

        if (CheckVersion(input?.Version, concept) is { } stale)
        {
            return stale;
        }

        var errors = new FormErrors();
        var reason = Revisions.ReadReason(errors, input?.Reason);
        if (!errors.HasAny && reason is null)
        {
            errors.Add("reason", "Para retirar un concepto hace falta el motivo: queda en el historial.");
        }

        if (errors.HasAny)
        {
            return errors.ToResult();
        }

        var before = Revisions.Of(concept);
        concept.Status = StatementStatus.Retired;
        concept.Version++;
        Revisions.Add(db, user, concept, RevisionAction.Retired, Revisions.Changes(before, Revisions.Of(concept))!, reason);
        if (await TrySaveAsync(db, cancellationToken) is { } conflict)
        {
            return conflict;
        }

        loggerFactory.CreateLogger("Panel.Conceptos").LogInformation(
            "Concepto económico {Concepto} retirado por la cuenta {Cuenta}.", concept.Id, DirectoryEditing.AccountId(user));
        return Results.Ok(await ToPanelAsync(concept, db, cancellationToken));
    }

    private static async Task<IResult> SaveAsync(
        EconomicConcept concept, EconomicConceptInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var isNew = concept.Id == 0;
        if (concept.Status == StatementStatus.Retired)
        {
            return RetiredConflict(concept.Id);
        }

        if (!isNew && CheckVersion(input?.Version, concept) is { } stale)
        {
            return stale;
        }

        var published = concept.Status == StatementStatus.Published;
        var errors = new FormErrors();

        var name = DirectoryEditing.ReadText(errors, "name", input?.Name, MaxNameLength, "El concepto", "Falta el concepto, como lo nombra la fuente.");
        var nature = EconomicConceptText.ParseNature(input?.Nature);
        if (nature is null)
        {
            errors.Add("nature", "Elige la naturaleza de la cifra: baremo, cifra declarada o pago documentado.");
        }

        // A qué se refiere: un baremo, a la institución y al cargo de la norma; lo demás, al cargo de una persona.
        Institution? institution = null;
        Position? position = null;
        string? role = null;
        if (nature == AmountNature.Scale)
        {
            institution = await ReadInstitutionAsync(errors, input?.InstitutionId, concept, published, db, cancellationToken);
            role = DirectoryEditing.ReadText(errors, "role", input?.Role, MaxRoleLength, "El cargo", "Falta el cargo, como lo nombra la norma.");
        }
        else if (nature is not null)
        {
            position = await ReadPositionAsync(errors, input?.PositionId, concept, published, db, cancellationToken);
        }

        if (published && nature is not null && nature != concept.Nature)
        {
            errors.Add("nature", "La naturaleza de un concepto publicado no cambia: crea otro con la que corresponde y retira este.");
        }

        var amount = ReadAmount(errors, input?.Amount);
        var currency = input?.Currency?.Trim().ToUpperInvariant();
        currency = string.IsNullOrEmpty(currency) ? null : currency;
        if (amount is not null && currency is null)
        {
            errors.Add("currency", "Un importe lleva su moneda (código ISO 4217, como EUR).");
        }
        else if (amount is null && currency is not null && !errors.HasField("amount"))
        {
            errors.Add("currency", "Sin importe no hay moneda: déjala vacía.");
        }
        else if (currency is not null && !CurrencyPattern().IsMatch(currency))
        {
            errors.Add("currency", "La moneda es un código ISO 4217 de tres letras, como EUR.");
        }

        AmountUnit? unit = null;
        if (!string.IsNullOrWhiteSpace(input?.Unit))
        {
            unit = EconomicConceptText.ParseUnit(input.Unit);
            if (unit is null)
            {
                errors.Add("unit", "Elige la unidad: mensual, anual, diaria, por sesión, por kilómetro o pago puntual.");
            }
        }
        else if (amount is not null)
        {
            errors.Add("unit", "Un importe lleva su unidad: a qué se refiere (mes, año, día, sesión, kilómetro o pago puntual).");
        }

        var startsOn = ReadPeriodDate(errors, "startsOn", input?.StartsOn, "El inicio");
        var endsOn = ReadPeriodDate(errors, "endsOn", input?.EndsOn, "El fin");
        if (startsOn is { } from && endsOn is { } to && to < from)
        {
            errors.Add("endsOn", "El fin no puede ser anterior al inicio.");
        }

        // Lo declarado o pagado se refiere a un periodo del cargo (D-38).
        if (position is not null)
        {
            if (startsOn is { } s && position.StartsOn is { } ps && s < ps)
            {
                errors.Add("startsOn", $"El periodo empieza antes que el cargo ({ps:yyyy-MM-dd}).");
            }

            if (endsOn is { } e && position.EndsOn is { } pe && e > pe)
            {
                errors.Add("endsOn", $"El periodo acaba después que el cargo ({pe:yyyy-MM-dd}).");
            }
        }

        // ReadSource devuelve null si ya hay cualquier error: que falte la fuente se mira en lo que llega.
        var sourceInput = input?.Source;
        if (sourceInput is null
            || new[] { sourceInput.Url, sourceInput.Title, sourceInput.Publisher, sourceInput.PublishedOn, sourceInput.AccessedOn }
                .All(string.IsNullOrWhiteSpace))
        {
            errors.Add("source.url", "Falta la fuente del importe: la URL, el título y la fecha de consulta.");
        }

        var source = DirectoryEditing.ReadSource(errors, sourceInput);

        DirectoryEditing.CheckReplacement(errors, isNew ? null : concept.Source, source);
        var reference = DirectoryEditing.ReadText(errors, "reference", input?.Reference, DirectoryEditing.MaxReferenceLength, "La referencia", null);
        var reason = Revisions.ReadReason(errors, input?.Reason);

        if (errors.HasAny)
        {
            return errors.ToResult();
        }

        var before = isNew ? null : Revisions.Of(concept);

        // IsDemo no cambia: un concepto nuevo nunca es de demostración (esos solo los carga cargar-demo).
        concept.Name = name!;
        concept.Nature = nature!.Value;
        concept.Institution = institution;
        concept.InstitutionId = institution?.Id;
        concept.Role = role;
        concept.Position = position;
        concept.PositionId = position?.Id;
        concept.Amount = amount;
        concept.Currency = currency;
        concept.Unit = unit;
        concept.StartsOn = startsOn;
        concept.EndsOn = endsOn;
        concept.Source = DirectoryEditing.Resolve(isNew ? null : concept.Source, source, concept.IsDemo)!;
        concept.Reference = reference;

        var changes = Revisions.Changes(before, Revisions.Of(concept));
        if (changes is null)
        {
            return Results.Ok(await ToPanelAsync(concept, db, cancellationToken));
        }

        if (published && reason is null)
        {
            var missing = new FormErrors();
            missing.Add("reason", "Para corregir un concepto publicado hace falta el motivo: queda en el historial.");
            return missing.ToResult();
        }

        if (isNew)
        {
            concept.Status = StatementStatus.Draft;
            db.EconomicConcepts.Add(concept);
        }

        concept.Version++;
        var action = isNew ? RevisionAction.Created : published ? RevisionAction.Corrected : RevisionAction.Edited;
        Revisions.Add(db, user, concept, action, changes, reason);
        if (await TrySaveAsync(db, cancellationToken) is { } conflict)
        {
            return conflict;
        }

        loggerFactory.CreateLogger("Panel.Conceptos").LogInformation(
            "Concepto económico {Concepto} {Accion} por la cuenta {Cuenta}.",
            concept.Id, isNew ? "creado" : published ? "corregido" : "guardado", DirectoryEditing.AccountId(user));

        var saved = await ToPanelAsync(concept, db, cancellationToken);
        return isNew ? Results.Created($"/panel/economic-concepts/{concept.Id}", saved) : Results.Ok(saved);
    }

    /// <summary>
    /// La institución de un baremo. En uno publicado no cambia; uno de la demo tampoco, y uno
    /// nuevo no usa una institución de la demo.
    /// </summary>
    private static async Task<Institution?> ReadInstitutionAsync(
        FormErrors errors, int? id, EconomicConcept concept, bool published, MuninDbContext db, CancellationToken cancellationToken)
    {
        if (id is null)
        {
            errors.Add("institutionId", "Falta la institución donde rige el baremo.");
            return null;
        }

        if (id == concept.InstitutionId && concept.Institution is not null)
        {
            return concept.Institution;
        }

        if (published || concept.IsDemo)
        {
            errors.Add("institutionId", published
                ? "La institución de un concepto publicado no cambia: crea otro y retira este."
                : "Un concepto de demostración no cambia de institución: la carga de la demo lo deja como estaba.");
            return null;
        }

        var institution = await db.Institutions.SingleOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (institution is null || institution.IsDemo)
        {
            errors.Add("institutionId", institution is null
                ? "No hay ninguna institución con ese número."
                : "Las instituciones de demostración solo tienen los conceptos que carga la demo.");
            return null;
        }

        return institution;
    }

    /// <summary>El cargo de la persona que declara o recibe la cifra, con las mismas reglas que la institución de un baremo.</summary>
    private static async Task<Position?> ReadPositionAsync(
        FormErrors errors, int? id, EconomicConcept concept, bool published, MuninDbContext db, CancellationToken cancellationToken)
    {
        if (id is null)
        {
            errors.Add("positionId", "Falta el cargo de la persona que declara o recibe la cifra.");
            return null;
        }

        if (id == concept.PositionId && concept.Position is not null)
        {
            return concept.Position;
        }

        if (published || concept.IsDemo)
        {
            errors.Add("positionId", published
                ? "El cargo de un concepto publicado no cambia: crea otro y retira este."
                : "Un concepto de demostración no cambia de cargo: la carga de la demo lo deja como estaba.");
            return null;
        }

        var position = await db.Positions.Include(p => p.Person).Include(p => p.Legislature).ThenInclude(l => l.Institution)
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (position is null || position.IsDemo)
        {
            errors.Add("positionId", position is null
                ? "No hay ningún cargo con ese número."
                : "Los cargos de demostración solo tienen los conceptos que carga la demo.");
            return null;
        }

        return position;
    }

    /// <summary>El importe, o null si llega vacío: la fuente no da la cuantía. Nunca se convierte en 0.</summary>
    private static decimal? ReadAmount(FormErrors errors, string? value)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        if (!AmountPattern().IsMatch(text))
        {
            errors.Add("amount", "El importe es una cifra sin separador de miles, con hasta dos decimales (por ejemplo, 1234,56). Si la fuente no lo da, déjalo vacío.");
            return null;
        }

        return decimal.Parse(text.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
    }

    /// <summary>Una fecha de la vigencia. Puede ser futura: una norma puede regir desde una fecha por llegar.</summary>
    private static DateOnly? ReadPeriodDate(FormErrors errors, string field, string? value, string label) =>
        DirectoryEditing.ReadDate(errors, field, value, label, null, DateOnly.MaxValue);

    /// <summary>
    /// Un 409 si el formulario leyó otra versión, y un 400 si no la trae: sin ella no se puede
    /// saber si otra persona ha cambiado el concepto mientras tanto.
    /// </summary>
    private static IResult? CheckVersion(int? version, EconomicConcept concept)
    {
        if (version is null)
        {
            var errors = new FormErrors();
            errors.Add("version", "Falta la versión que leyó el formulario. Vuelve a abrirlo.");
            return errors.ToResult();
        }

        return version == concept.Version ? null : DirectoryEditing.Conflict(Record);
    }

    private static async Task<IResult?> TrySaveAsync(MuninDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            return DirectoryEditing.Conflict(Record);
        }
    }

    private static IQueryable<EconomicConcept> Query(IQueryable<EconomicConcept> concepts) => concepts
        .Include(c => c.Institution)
        .Include(c => c.Position!).ThenInclude(p => p.Person)
        .Include(c => c.Position!).ThenInclude(p => p.Legislature).ThenInclude(l => l.Institution)
        .Include(c => c.Source);

    private static Task<EconomicConcept?> FindAsync(IQueryable<EconomicConcept> concepts, int id, CancellationToken cancellationToken) =>
        Query(concepts).SingleOrDefaultAsync(c => c.Id == id, cancellationToken);

    private static PanelConceptScope ScopeOf(EconomicConcept c) => c.Position is { } p
        ? new PanelConceptScope(null, p.Legislature.Institution.Name, null, p.Id, $"{p.Title} · {p.Legislature.Name}",
            p.Person.Slug, p.Person.FullName, DirectoryEditing.StatusName(p.Person.Status))
        : new PanelConceptScope(c.InstitutionId, c.Institution!.Name, c.Role, null, null, null, null, null);

    private static async Task<PanelEconomicConcept> ToPanelAsync(EconomicConcept c, MuninDbContext db, CancellationToken cancellationToken) => new(
        c.Id,
        c.Name,
        EconomicConceptText.NatureName(c.Nature),
        ScopeOf(c),
        c.Amount,
        c.Currency,
        EconomicConceptText.UnitName(c.Unit),
        c.StartsOn,
        c.EndsOn,
        PanelSource.From(c.Source)!,
        c.Reference,
        DirectoryEditing.StatusName(c.Status),
        c.IsDemo,
        c.Version,
        await Revisions.LoadAsync(db.Revisions.Where(r => r.EconomicConceptId == c.Id), cancellationToken));

    private static IResult RetiredConflict(int id) => Results.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "El concepto está retirado",
        detail: $"El concepto {id} está retirado: no se edita ni se vuelve a publicar. Si hace falta, crea otro.");

    private static IResult NotFound(int id) => Results.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "No encontrado",
        detail: $"No hay ningún concepto económico con el id {id}.");
}

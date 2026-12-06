using System.Security.Claims;
using ArchivoMunin.Api.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Panel;

/// <summary>
/// Lo que envía el formulario de una cita. Los campos vacíos se guardan vacíos. <c>reason</c>
/// explica la corrección de una cita publicada; <c>updatedAt</c> es la versión que leyó el
/// formulario (D-25).
/// </summary>
public sealed record StatementInput(
    int? PersonId,
    string? Text,
    string? StatedOn,
    SourceInput? Source,
    string? Reference,
    string? Reason,
    string? UpdatedAt);

/// <summary>Lo que envía «Retirar»: el motivo, obligatorio, y la versión que leyó el formulario.</summary>
public sealed record RetireInput(string? Reason, string? UpdatedAt);

/// <summary>La persona que dijo una cita, con su estado: la cita de alguien en borrador no se ve en la web.</summary>
public sealed record PanelStatementPerson(int Id, string Slug, string FullName, string Status, bool IsDemo);

/// <summary>Una cita en la lista del panel, en cualquier estado.</summary>
public sealed record PanelStatementSummary(
    int Id,
    PanelStatementPerson Person,
    string Text,
    DateOnly StatedOn,
    string Status,
    bool IsDemo,
    DateTime UpdatedAt);

/// <summary>Una cita en su página del panel: sus datos, su fuente, sus temas y su historial.</summary>
public sealed record PanelStatement(
    int Id,
    PanelStatementPerson Person,
    string Text,
    DateOnly StatedOn,
    string Status,
    bool IsDemo,
    PanelSource? Source,
    string? Reference,
    IReadOnlyList<string> Topics,
    DateTime UpdatedAt,
    IReadOnlyList<PanelRevision> Revisions);

/// <summary>
/// Las rutas del panel para las citas (D-25): crear un borrador, guardarlo, publicarlo, corregir
/// lo publicado con un motivo y retirarlo. Cada cambio queda en el historial con su cuenta. Como
/// todo lo que no es público, exigen una sesión (D-23).
/// </summary>
public static class StatementsPanelEndpoints
{
    /// <summary>
    /// Largo máximo de una cita. Las citas son breves (docs/fuentes-y-evidencias.md): lo que
    /// sobra se recorta y el corte se marca con […].
    /// </summary>
    public const int MaxTextLength = 2000;

    public static void MapPanelStatements(this IEndpointRouteBuilder app)
    {
        var statements = app.MapGroup("/panel/statements")
            .WithMetadata(new RequestSizeLimitAttribute(DirectoryEditing.MaxBodyBytes));
        statements.MapGet("", List);
        statements.MapGet("/{id:int}", Get);
        statements.MapPost("", Create);
        statements.MapPut("/{id:int}", Update);
        statements.MapPost("/{id:int}/publish", Publish);
        statements.MapPost("/{id:int}/retire", Retire);
    }

    /// <summary>Todas las citas, en cualquier estado, de la más reciente a la más antigua.</summary>
    private static async Task<IResult> List(MuninDbContext db, CancellationToken cancellationToken)
    {
        var rows = await db.Statements
            .AsNoTracking()
            .OrderByDescending(s => s.StatedOn)
            .ThenByDescending(s => s.Id)
            .Select(s => new
            {
                s.Id,
                PersonId = s.Person.Id,
                PersonSlug = s.Person.Slug,
                PersonName = s.Person.FullName,
                PersonStatus = s.Person.Status,
                PersonIsDemo = s.Person.IsDemo,
                s.Text,
                s.StatedOn,
                s.Status,
                s.IsDemo,
                s.UpdatedAt,
            })
            .ToListAsync(cancellationToken);
        return Results.Ok(rows.Select(r => new PanelStatementSummary(
            r.Id,
            new PanelStatementPerson(r.PersonId, r.PersonSlug, r.PersonName, DirectoryEditing.StatusName(r.PersonStatus), r.PersonIsDemo),
            r.Text,
            r.StatedOn,
            DirectoryEditing.StatusName(r.Status),
            r.IsDemo,
            SessionAuthentication.AsUtc(r.UpdatedAt))));
    }

    private static async Task<IResult> Get(int id, MuninDbContext db, CancellationToken cancellationToken)
    {
        var statement = await FindAsync(db.Statements.AsNoTracking(), id, cancellationToken);
        return statement is null ? NotFound(id) : Results.Ok(await ToPanelAsync(statement, db, cancellationToken));
    }

    /// <summary>Crea una cita en borrador.</summary>
    private static Task<IResult> Create(
        StatementInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken) =>
        SaveAsync(new Statement { Text = "" }, input, db, user, loggerFactory, cancellationToken);

    /// <summary>
    /// Guarda la cita. Si ya está publicada, es una corrección: se ve en la web al guardarla,
    /// exige un motivo y la persona no cambia.
    /// </summary>
    private static async Task<IResult> Update(
        int id, StatementInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var statement = await FindAsync(db.Statements, id, cancellationToken);
        return statement is null ? NotFound(id) : await SaveAsync(statement, input, db, user, loggerFactory, cancellationToken);
    }

    /// <summary>Publica la cita. Sin fuente no se publica; sobre una publicada, no cambia nada.</summary>
    private static async Task<IResult> Publish(
        int id, PublishInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var statement = await FindAsync(db.Statements, id, cancellationToken);
        if (statement is null)
        {
            return NotFound(id);
        }

        if (statement.Status == StatementStatus.Retired)
        {
            return RetiredConflict(id);
        }

        if (DirectoryEditing.CheckVersion(input?.UpdatedAt, statement.UpdatedAt, "esta cita") is { } stale)
        {
            return stale;
        }

        if (statement.SourceId is null)
        {
            var errors = new FormErrors();
            errors.Add("source", "Para publicar una cita hace falta su fuente, con la URL, el título y la fecha de consulta.");
            return errors.ToResult();
        }

        if (statement.Status != StatementStatus.Published)
        {
            var before = Revisions.Of(statement);
            statement.Status = StatementStatus.Published;
            Revisions.Add(db, user, statement, RevisionAction.Published, Revisions.Changes(before, Revisions.Of(statement))!, null);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return DirectoryEditing.Conflict("esta cita");
            }

            loggerFactory.CreateLogger("Panel.Citas").LogInformation(
                "Cita {Cita} publicada por la cuenta {Cuenta}.", statement.Id, DirectoryEditing.AccountId(user));
        }

        return Results.Ok(await ToPanelAsync(statement, db, cancellationToken));
    }

    /// <summary>
    /// Retira la cita: deja de verse en la ficha, los listados y la búsqueda, y se queda en el
    /// panel con su historial. Hace falta el motivo. No tiene vuelta atrás; sobre una retirada,
    /// no cambia nada.
    /// </summary>
    private static async Task<IResult> Retire(
        int id, RetireInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var statement = await FindAsync(db.Statements, id, cancellationToken);
        if (statement is null)
        {
            return NotFound(id);
        }

        if (statement.Status == StatementStatus.Retired)
        {
            return Results.Ok(await ToPanelAsync(statement, db, cancellationToken));
        }

        if (DirectoryEditing.CheckVersion(input?.UpdatedAt, statement.UpdatedAt, "esta cita") is { } stale)
        {
            return stale;
        }

        var errors = new FormErrors();
        var reason = Revisions.ReadReason(errors, input?.Reason);
        if (!errors.HasAny && reason is null)
        {
            errors.Add("reason", "Para retirar una cita hace falta el motivo: queda en el historial.");
        }

        if (errors.HasAny)
        {
            return errors.ToResult();
        }

        var before = Revisions.Of(statement);
        statement.Status = StatementStatus.Retired;
        Revisions.Add(db, user, statement, RevisionAction.Retired, Revisions.Changes(before, Revisions.Of(statement))!, reason);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return DirectoryEditing.Conflict("esta cita");
        }

        loggerFactory.CreateLogger("Panel.Citas").LogInformation(
            "Cita {Cita} retirada por la cuenta {Cuenta}.", statement.Id, DirectoryEditing.AccountId(user));
        return Results.Ok(await ToPanelAsync(statement, db, cancellationToken));
    }

    private static async Task<IResult> SaveAsync(
        Statement statement, StatementInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var isNew = statement.Id == 0;
        if (statement.Status == StatementStatus.Retired)
        {
            return RetiredConflict(statement.Id);
        }

        if (!isNew && DirectoryEditing.CheckVersion(input?.UpdatedAt, statement.UpdatedAt, "esta cita") is { } stale)
        {
            return stale;
        }

        var published = statement.Status == StatementStatus.Published;
        var errors = new FormErrors();

        var person = await ReadPersonAsync(errors, input?.PersonId, statement, published, db, cancellationToken);
        var text = DirectoryEditing.ReadParagraph(
            errors, "text", input?.Text, MaxTextLength, "La cita", "Falta el texto de la cita.");
        var statedOn = DirectoryEditing.ReadDate(
            errors, "statedOn", input?.StatedOn, "La fecha de la cita", "Falta la fecha en que se dijo la cita.", Dates.MadridToday());
        var source = DirectoryEditing.ReadSource(errors, input?.Source);
        DirectoryEditing.CheckReplacement(errors, statement.Source, source);
        var reference = DirectoryEditing.ReadText(
            errors, "reference", input?.Reference, DirectoryEditing.MaxReferenceLength, "La referencia", null);
        var reason = Revisions.ReadReason(errors, input?.Reason);

        // Una fuente no puede recoger lo que aún no se había dicho.
        if (statedOn is { } said && source is not null)
        {
            if (source.PublishedOn is { } documented && said > documented)
            {
                errors.Add("statedOn", "La fecha de la cita no puede ser posterior a la del documento de su fuente.");
            }
            else if (said > source.AccessedOn)
            {
                errors.Add("statedOn", "La fecha de la cita no puede ser posterior a la consulta de su fuente.");
            }
        }

        if (!errors.HasAny && published && source is null)
        {
            errors.Add("source", "Una cita publicada necesita su fuente: no se puede quitar.");
        }

        if (errors.HasAny)
        {
            return errors.ToResult();
        }

        var before = isNew ? null : Revisions.Of(statement);

        // IsDemo no cambia: una cita nueva nunca es de demostración, porque esas solo las carga
        // cargar-demo, y una de la demo no cambia de persona (ReadPersonAsync).
        statement.Person = person!;
        statement.Text = text!;
        statement.StatedOn = statedOn!.Value;
        statement.Source = DirectoryEditing.Resolve(statement.Source, source, statement.IsDemo);
        statement.Reference = statement.Source is null ? null : reference;

        var changes = Revisions.Changes(before, Revisions.Of(statement));
        if (changes is null)
        {
            // Nada que guardar ni que anotar en el historial.
            return Results.Ok(await ToPanelAsync(statement, db, cancellationToken));
        }

        if (published && reason is null)
        {
            var missing = new FormErrors();
            missing.Add("reason", "Para corregir una cita publicada hace falta el motivo: queda en el historial, y la cita dirá en la web que se ha corregido.");
            return missing.ToResult();
        }

        if (isNew)
        {
            db.Statements.Add(statement);
        }

        var action = isNew ? RevisionAction.Created : published ? RevisionAction.Corrected : RevisionAction.Edited;
        Revisions.Add(db, user, statement, action, changes, reason);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otra petición la ha cambiado (o publicado, o retirado) después de leerla esta.
            return DirectoryEditing.Conflict("esta cita");
        }

        loggerFactory.CreateLogger("Panel.Citas").LogInformation(
            "Cita {Cita} {Accion} por la cuenta {Cuenta}.",
            statement.Id, isNew ? "creada" : published ? "corregida" : "guardada", DirectoryEditing.AccountId(user));

        var saved = await ToPanelAsync(statement, db, cancellationToken);
        return isNew ? Results.Created($"/panel/statements/{statement.Id}", saved) : Results.Ok(saved);
    }

    /// <summary>
    /// La persona que dijo la cita. Puede estar en borrador: entonces la cita no se ve hasta que
    /// se publique (D-24). En una cita publicada no cambia: si se le atribuyó por error, se crea
    /// otra con quien la dijo y se retira esta, y el motivo lo explica. Las citas de demostración
    /// son solo las que carga <c>cargar-demo</c> (docs/fuentes-y-evidencias.md): el panel no da
    /// citas a una persona de la demo ni cambia la persona de una cita de la demo (D-25).
    /// </summary>
    private static async Task<Person?> ReadPersonAsync(
        FormErrors errors, int? personId, Statement statement, bool published, MuninDbContext db, CancellationToken cancellationToken)
    {
        if (personId is not { } id)
        {
            errors.Add("personId", "Falta la persona que dijo la cita.");
            return null;
        }

        if (id == statement.PersonId && statement.Person is not null)
        {
            return statement.Person;
        }

        if (published)
        {
            errors.Add("personId", "La persona de una cita publicada no cambia: si se le atribuyó por error, crea otra cita con quien la dijo y retira esta.");
            return null;
        }

        if (statement.IsDemo)
        {
            errors.Add("personId", "Una cita de demostración no cambia de persona: la carga de la demo la deja como estaba.");
            return null;
        }

        var person = await db.People.SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (person is null)
        {
            errors.Add("personId", "No hay ninguna persona con ese número.");
            return null;
        }

        if (person.IsDemo)
        {
            errors.Add("personId", "Las personas de demostración solo tienen las citas que carga la demo: elige otra persona.");
            return null;
        }

        return person;
    }

    private static Task<Statement?> FindAsync(IQueryable<Statement> statements, int id, CancellationToken cancellationToken) =>
        statements
            .Include(s => s.Person)
            .Include(s => s.Source)
            .Include(s => s.Topics)
            .SingleOrDefaultAsync(s => s.Id == id, cancellationToken);

    private static async Task<PanelStatement> ToPanelAsync(Statement statement, MuninDbContext db, CancellationToken cancellationToken) => new(
        statement.Id,
        new PanelStatementPerson(
            statement.Person.Id,
            statement.Person.Slug,
            statement.Person.FullName,
            DirectoryEditing.StatusName(statement.Person.Status),
            statement.Person.IsDemo),
        statement.Text,
        statement.StatedOn,
        DirectoryEditing.StatusName(statement.Status),
        statement.IsDemo,
        PanelSource.From(statement.Source),
        statement.Reference,
        statement.Topics.Select(t => t.Name).Order(StringComparer.OrdinalIgnoreCase).ToList(),
        SessionAuthentication.AsUtc(statement.UpdatedAt),
        await Revisions.LoadAsync(db.Revisions.Where(r => r.StatementId == statement.Id), cancellationToken));

    /// <summary>Una cita retirada no se edita ni se vuelve a publicar (D-25).</summary>
    private static IResult RetiredConflict(int id) => Results.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "La cita está retirada",
        detail: $"La cita {id} está retirada: no se edita ni se vuelve a publicar. Si hace falta, crea otra.");

    private static IResult NotFound(int id) => Results.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "No encontrado",
        detail: $"No hay ninguna cita con el id {id}.");
}

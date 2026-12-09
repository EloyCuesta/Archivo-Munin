using System.Security.Claims;
using ArchivoMunin.Api.Model;
using ArchivoMunin.Api.Public;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Panel;

/// <summary>
/// Lo que envía el formulario de una persona. Los campos vacíos se guardan vacíos. <c>reason</c>
/// explica la corrección de una persona publicada; <c>updatedAt</c> es la versión que leyó el
/// formulario (D-25).
/// </summary>
public sealed record PersonInput(
    string? FullName,
    string? Slug,
    SourceInput? Source,
    string? Reference,
    string? Reason = null,
    string? UpdatedAt = null);

/// <summary>Una persona en la lista del panel, publicada o en borrador.</summary>
public sealed record PanelPersonSummary(int Id, string Slug, string FullName, string Status, bool IsDemo, DateTime UpdatedAt);

/// <summary>Una persona en su formulario del panel, con la fuente de su nombre y su historial.</summary>
public sealed record PanelPerson(
    int Id,
    string Slug,
    string FullName,
    string Status,
    bool IsDemo,
    PanelSource? Source,
    string? Reference,
    DateTime UpdatedAt,
    IReadOnlyList<PanelRevision> Revisions);

/// <summary>
/// Las rutas del panel para las personas (D-24). Como todo lo que no es público, exigen una
/// sesión (D-23). Dos personas pueden llamarse igual: su enlace las distingue.
/// </summary>
public static class PeoplePanelEndpoints
{
    public const int MaxFullNameLength = 200;

    /// <summary>El índice único de la tabla, con su campo y su mensaje.</summary>
    private static readonly Dictionary<string, (string Field, string Message)> UniqueIndexes = new()
    {
        ["IX_people_Slug"] = ("slug", "Ese enlace lo acaba de ocupar otra persona. Vuelve a guardar."),
    };

    public static void MapPanelPeople(this IEndpointRouteBuilder app)
    {
        var people = app.MapGroup("/panel/people")
            .WithMetadata(new RequestSizeLimitAttribute(DirectoryEditing.MaxBodyBytes));
        people.MapGet("", List);
        people.MapGet("/{id:int}", Get);
        people.MapPost("", Create);
        people.MapPut("/{id:int}", Update);
        people.MapPost("/{id:int}/publish", Publish);
    }

    /// <summary>Todas las personas, publicadas o no, por orden alfabético.</summary>
    private static async Task<IResult> List(MuninDbContext db, CancellationToken cancellationToken)
    {
        var people = await db.People
            .AsNoTracking()
            .OrderBy(p => EF.Functions.Collate(p.FullName, Ordering.Spanish))
            .ThenBy(p => p.Id)
            .Select(p => new { p.Id, p.Slug, p.FullName, p.Status, p.IsDemo, p.UpdatedAt })
            .ToListAsync(cancellationToken);
        return Results.Ok(people.Select(p => new PanelPersonSummary(
            p.Id, p.Slug, p.FullName, DirectoryEditing.StatusName(p.Status), p.IsDemo,
            SessionAuthentication.AsUtc(p.UpdatedAt))));
    }

    private static async Task<IResult> Get(int id, MuninDbContext db, CancellationToken cancellationToken)
    {
        var person = await db.People.AsNoTracking().Include(p => p.Source).SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        return person is null ? NotFound(id) : Results.Ok(await ToPanelAsync(person, db, cancellationToken));
    }

    /// <summary>Crea una persona en borrador. Sin slug, lo genera a partir del nombre.</summary>
    private static Task<IResult> Create(
        PersonInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken) =>
        SaveAsync(new Person { Slug = "", FullName = "" }, input, db, user, loggerFactory, cancellationToken);

    /// <summary>
    /// Guarda la persona. Si ya está publicada, es una corrección: se ve en la web al guardarla,
    /// con las mismas comprobaciones, exige un motivo y su enlace no cambia (D-24 y D-25).
    /// </summary>
    private static async Task<IResult> Update(
        int id, PersonInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var person = await db.People.Include(p => p.Source).SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        return person is null ? NotFound(id) : await SaveAsync(person, input, db, user, loggerFactory, cancellationToken);
    }

    /// <summary>
    /// Publica la persona. Hace falta la fuente de su nombre y, si tiene un cargo importado, que
    /// alguien haya comprobado su ficha (D-27).
    /// </summary>
    private static async Task<IResult> Publish(
        int id, PublishInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var person = await db.People.Include(p => p.Source).SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (person is null)
        {
            return NotFound(id);
        }

        if (DirectoryEditing.CheckVersion(input?.UpdatedAt, person.UpdatedAt, "esta persona") is { } stale)
        {
            return stale;
        }

        if (person.SourceId is null)
        {
            var errors = new FormErrors();
            errors.Add("source", "Para publicar una persona hace falta la fuente de su nombre.");
            return errors.ToResult();
        }

        // Un cargo importado se ve en la web con la persona: antes, alguien tiene que haber abierto
        // su ficha y haberla comparado con lo importado (importar-diputados comprobar).
        if (person.Status != PublicationStatus.Published
            && await db.Positions.AnyAsync(p => p.PersonId == person.Id && p.ExternalId != null && p.CheckedOn == null, cancellationToken))
        {
            var errors = new FormErrors();
            errors.Add(
                "positions",
                "Tiene un cargo importado (del Congreso o de un parlamento autonómico) y aún no consta que alguien haya comparado su ficha oficial con lo importado: lo registra quien gestiona la importación, con «importar-diputados comprobar» (docs/importacion.md).");
            return errors.ToResult();
        }

        if (person.Status != PublicationStatus.Published)
        {
            var before = Revisions.Of(person);
            person.Status = PublicationStatus.Published;
            Revisions.Add(db, user, person, RevisionAction.Published, Revisions.Changes(before, Revisions.Of(person))!, null);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return DirectoryEditing.Conflict("esta persona");
            }

            loggerFactory.CreateLogger("Panel.Personas").LogInformation(
                "Persona {Persona} publicada por la cuenta {Cuenta}.", person.Id, DirectoryEditing.AccountId(user));
        }

        return Results.Ok(await ToPanelAsync(person, db, cancellationToken));
    }

    private static async Task<IResult> SaveAsync(
        Person person, PersonInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var isNew = person.Id == 0;
        if (!isNew && DirectoryEditing.CheckVersion(input?.UpdatedAt, person.UpdatedAt, "esta persona") is { } stale)
        {
            return stale;
        }

        var published = person.Status == PublicationStatus.Published;
        var errors = new FormErrors();

        var fullName = DirectoryEditing.ReadText(
            errors, "fullName", input?.FullName, MaxFullNameLength, "El nombre", "Falta el nombre de la persona.");
        var slug = await DirectoryEditing.ReadSlugAsync(
            errors, input?.Slug, person.Slug, published, db.People.Where(p => p.Id != person.Id).Select(p => p.Slug),
            "El enlace de una persona publicada no cambia: así siguen funcionando los enlaces que ya circulan.",
            "Ese enlace ya lo usa otra persona.",
            cancellationToken);

        var source = DirectoryEditing.ReadSource(errors, input?.Source);
        DirectoryEditing.CheckReplacement(errors, person.Source, source);
        var reference = DirectoryEditing.ReadText(
            errors, "reference", input?.Reference, DirectoryEditing.MaxReferenceLength, "La referencia", null);
        var reason = Revisions.ReadReason(errors, input?.Reason);
        if (!errors.HasAny && published && source is null)
        {
            errors.Add("source", "Una persona publicada necesita la fuente de su nombre: no se puede quitar.");
        }

        if (errors.HasAny)
        {
            return errors.ToResult();
        }

        var before = isNew ? null : Revisions.Of(person);
        person.FullName = fullName!;
        person.Slug = slug.Length > 0
            ? slug
            : await DirectoryEditing.FreeSlugAsync(db.People.Select(p => p.Slug), person.FullName, "persona", cancellationToken);
        person.Source = DirectoryEditing.Resolve(person.Source, source, person.IsDemo);
        person.Reference = person.Source is null ? null : reference;

        var changes = Revisions.Changes(before, Revisions.Of(person));
        if (changes is null)
        {
            // Nada que guardar ni que anotar en el historial.
            return Results.Ok(await ToPanelAsync(person, db, cancellationToken));
        }

        if (published && reason is null)
        {
            var missing = new FormErrors();
            missing.Add("reason", "Para corregir una persona publicada hace falta el motivo: queda en el historial.");
            return missing.ToResult();
        }

        if (isNew)
        {
            db.People.Add(person);
        }

        Revisions.Add(
            db, user, person,
            isNew ? RevisionAction.Created : published ? RevisionAction.Corrected : RevisionAction.Edited,
            changes, reason);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otra petición la ha cambiado (o publicado) después de leerla esta.
            return DirectoryEditing.Conflict("esta persona");
        }
        catch (DbUpdateException exception) when (DirectoryEditing.Duplicate(exception, UniqueIndexes) is { } duplicate)
        {
            // Otra petición ha ocupado a la vez el enlace.
            var taken = new FormErrors();
            taken.Add(duplicate.Field, duplicate.Message);
            return taken.ToResult();
        }

        loggerFactory.CreateLogger("Panel.Personas").LogInformation(
            "Persona {Persona} {Accion} por la cuenta {Cuenta}.",
            person.Id, isNew ? "creada" : published ? "corregida" : "guardada", DirectoryEditing.AccountId(user));

        var saved = await ToPanelAsync(person, db, cancellationToken);
        return isNew ? Results.Created($"/panel/people/{person.Id}", saved) : Results.Ok(saved);
    }

    private static async Task<PanelPerson> ToPanelAsync(Person person, MuninDbContext db, CancellationToken cancellationToken) => new(
        person.Id,
        person.Slug,
        person.FullName,
        DirectoryEditing.StatusName(person.Status),
        person.IsDemo,
        PanelSource.From(person.Source),
        person.Reference,
        SessionAuthentication.AsUtc(person.UpdatedAt),
        await Revisions.LoadAsync(db.Revisions.Where(r => r.PersonId == person.Id), cancellationToken));

    private static IResult NotFound(int id) => Results.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "No encontrado",
        detail: $"No hay ninguna persona con el id {id}.");
}

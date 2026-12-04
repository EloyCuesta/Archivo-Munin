using System.Security.Claims;
using ArchivoMunin.Api.Model;
using ArchivoMunin.Api.Public;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Panel;

/// <summary>Lo que envía el formulario de un partido. Los campos vacíos se guardan vacíos.</summary>
public sealed record PartyInput(string? Name, string? ShortName, string? Slug, SourceInput? Source, string? Reference);

/// <summary>Un partido en la lista del panel, publicado o en borrador.</summary>
public sealed record PanelPartySummary(
    int Id, string Slug, string Name, string? ShortName, string Status, bool IsDemo, DateTime UpdatedAt);

/// <summary>Un partido en su formulario del panel, con la fuente de su nombre y sus siglas.</summary>
public sealed record PanelParty(
    int Id,
    string Slug,
    string Name,
    string? ShortName,
    string Status,
    bool IsDemo,
    PanelSource? Source,
    string? Reference,
    DateTime UpdatedAt);

/// <summary>
/// Las rutas del panel para los partidos (D-24). Como todo lo que no es público, exigen una
/// sesión (D-23).
/// </summary>
public static class PartiesPanelEndpoints
{
    public const int MaxNameLength = 200;
    public const int MaxShortNameLength = 40;

    /// <summary>Los índices únicos de la tabla, con el campo y el mensaje de cada uno.</summary>
    private static readonly Dictionary<string, (string Field, string Message)> UniqueIndexes = new()
    {
        ["IX_parties_Slug"] = ("slug", "Ese enlace lo acaba de ocupar otro partido. Vuelve a guardar."),
        ["IX_parties_Name"] = ("name", "Ya hay un partido con ese nombre."),
        ["IX_parties_ShortName"] = ("shortName", "Ya hay un partido con esas siglas."),
    };

    public static void MapPanelParties(this IEndpointRouteBuilder app)
    {
        var parties = app.MapGroup("/panel/parties")
            .WithMetadata(new RequestSizeLimitAttribute(DirectoryEditing.MaxBodyBytes));
        parties.MapGet("", List);
        parties.MapGet("/{id:int}", Get);
        parties.MapPost("", Create);
        parties.MapPut("/{id:int}", Update);
        parties.MapPost("/{id:int}/publish", Publish);
    }

    /// <summary>Todos los partidos, publicados o no, por orden alfabético.</summary>
    private static async Task<IResult> List(MuninDbContext db, CancellationToken cancellationToken)
    {
        var parties = await db.Parties
            .AsNoTracking()
            .OrderBy(p => EF.Functions.Collate(p.Name, Ordering.Spanish))
            .ThenBy(p => p.Id)
            .Select(p => new { p.Id, p.Slug, p.Name, p.ShortName, p.Status, p.IsDemo, p.UpdatedAt })
            .ToListAsync(cancellationToken);
        return Results.Ok(parties.Select(p => new PanelPartySummary(
            p.Id, p.Slug, p.Name, p.ShortName, DirectoryEditing.StatusName(p.Status), p.IsDemo,
            SessionAuthentication.AsUtc(p.UpdatedAt))));
    }

    private static async Task<IResult> Get(int id, MuninDbContext db, CancellationToken cancellationToken)
    {
        var party = await db.Parties.AsNoTracking().Include(p => p.Source).SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        return party is null ? NotFound(id) : Results.Ok(ToPanel(party));
    }

    /// <summary>Crea un partido en borrador. Sin slug, lo genera a partir del nombre.</summary>
    private static Task<IResult> Create(
        PartyInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken) =>
        SaveAsync(new Party { Slug = "", Name = "" }, input, db, user, loggerFactory, cancellationToken);

    /// <summary>
    /// Guarda el partido. Si ya está publicado, el cambio se ve en la web al guardarlo, con las
    /// mismas comprobaciones, y su enlace no cambia (D-24).
    /// </summary>
    private static async Task<IResult> Update(
        int id, PartyInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var party = await db.Parties.Include(p => p.Source).SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        return party is null ? NotFound(id) : await SaveAsync(party, input, db, user, loggerFactory, cancellationToken);
    }

    /// <summary>Publica el partido. Hace falta la fuente de su nombre y sus siglas.</summary>
    private static async Task<IResult> Publish(
        int id, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var party = await db.Parties.Include(p => p.Source).SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (party is null)
        {
            return NotFound(id);
        }

        if (party.SourceId is null)
        {
            var errors = new FormErrors();
            errors.Add("source", "Para publicar un partido hace falta la fuente de su nombre y sus siglas.");
            return errors.ToResult();
        }

        if (party.Status != PublicationStatus.Published)
        {
            party.Status = PublicationStatus.Published;
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return DirectoryEditing.Conflict("este partido");
            }

            loggerFactory.CreateLogger("Panel.Partidos").LogInformation(
                "Partido {Partido} publicado por la cuenta {Cuenta}.", party.Id, DirectoryEditing.AccountId(user));
        }

        return Results.Ok(ToPanel(party));
    }

    private static async Task<IResult> SaveAsync(
        Party party, PartyInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var isNew = party.Id == 0;
        var published = party.Status == PublicationStatus.Published;
        var others = db.Parties.Where(p => p.Id != party.Id);
        var errors = new FormErrors();

        var name = DirectoryEditing.ReadText(errors, "name", input?.Name, MaxNameLength, "El nombre", "Falta el nombre del partido.");
        var shortName = DirectoryEditing.ReadText(errors, "shortName", input?.ShortName, MaxShortNameLength, "Las siglas", null);

        // Sin distinguir tildes ni mayúsculas, con la intercalación de la columna, la misma que
        // usan sus índices únicos: así la comprobación y la base dicen lo mismo.
        if (name is not null && await others.AnyAsync(p => p.Name == name, cancellationToken))
        {
            errors.Add("name", UniqueIndexes["IX_parties_Name"].Message);
        }

        if (shortName is not null && await others.AnyAsync(p => p.ShortName == shortName, cancellationToken))
        {
            errors.Add("shortName", UniqueIndexes["IX_parties_ShortName"].Message);
        }

        var slug = await DirectoryEditing.ReadSlugAsync(
            errors, input?.Slug, party.Slug, published, others.Select(p => p.Slug),
            "El enlace de un partido publicado no cambia: así siguen funcionando los enlaces que ya circulan.",
            "Ese enlace ya lo usa otro partido.",
            cancellationToken);

        var source = DirectoryEditing.ReadSource(errors, input?.Source);
        DirectoryEditing.CheckReplacement(errors, party.Source, source);
        var reference = DirectoryEditing.ReadText(
            errors, "reference", input?.Reference, DirectoryEditing.MaxReferenceLength, "La referencia", null);
        if (!errors.HasAny && published && source is null)
        {
            errors.Add("source", "Un partido publicado necesita la fuente de su nombre y sus siglas: no se puede quitar.");
        }

        if (errors.HasAny)
        {
            return errors.ToResult();
        }

        party.Name = name!;
        party.ShortName = shortName;
        party.Slug = slug.Length > 0
            ? slug
            : await DirectoryEditing.FreeSlugAsync(db.Parties.Select(p => p.Slug), party.Name, "partido", cancellationToken);
        party.Source = DirectoryEditing.Resolve(party.Source, source, party.IsDemo);
        party.Reference = party.Source is null ? null : reference;
        if (isNew)
        {
            db.Parties.Add(party);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otra petición lo ha cambiado (o publicado) después de leerlo esta.
            return DirectoryEditing.Conflict("este partido");
        }
        catch (DbUpdateException exception) when (DirectoryEditing.Duplicate(exception, UniqueIndexes) is { } duplicate)
        {
            // Otra petición ha ocupado a la vez el enlace, el nombre o las siglas.
            var taken = new FormErrors();
            taken.Add(duplicate.Field, duplicate.Message);
            return taken.ToResult();
        }

        loggerFactory.CreateLogger("Panel.Partidos").LogInformation(
            "Partido {Partido} {Accion} por la cuenta {Cuenta}.",
            party.Id, isNew ? "creado" : "guardado", DirectoryEditing.AccountId(user));

        return isNew
            ? Results.Created($"/panel/parties/{party.Id}", ToPanel(party))
            : Results.Ok(ToPanel(party));
    }

    private static PanelParty ToPanel(Party party) => new(
        party.Id,
        party.Slug,
        party.Name,
        party.ShortName,
        DirectoryEditing.StatusName(party.Status),
        party.IsDemo,
        PanelSource.From(party.Source),
        party.Reference,
        SessionAuthentication.AsUtc(party.UpdatedAt));

    private static IResult NotFound(int id) => Results.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "No encontrado",
        detail: $"No hay ningún partido con el id {id}.");
}

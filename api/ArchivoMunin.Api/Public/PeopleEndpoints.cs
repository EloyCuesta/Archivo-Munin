using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Public;

/// <summary>
/// La fuente de un dato publicado (una declaración, un cargo, una pertenencia). <c>LastUpdatedOn</c>
/// es la última actualización de los datos según la institución, si la da (D-28).
/// </summary>
public sealed record PublicSource(
    string Url,
    string Title,
    string? Publisher,
    DateOnly? PublishedOn,
    DateOnly AccessedOn,
    DateOnly? LastUpdatedOn,
    bool IsDemo);

/// <summary>Un partido, tal como se nombra junto a una persona o una cita.</summary>
public sealed record PublicParty(
    string Slug,
    string Name,
    string? ShortName,
    bool IsDemo);

/// <summary>Un grupo parlamentario, con la institución y la legislatura a las que pertenece.</summary>
public sealed record PublicParliamentaryGroup(
    string Name,
    string? ShortName,
    string Institution,
    string Legislature,
    bool IsDemo);

/// <summary>
/// El grupo o el partido de una persona en la fecha de un acto. <c>status</c> es «documented»
/// (llega la pertenencia que lo acredita, con su periodo y su fuente), «missing» (no consta
/// ninguna) o «conflict» (constan varias a la vez y hay que revisarlas).
/// </summary>
public sealed record PublicAffiliation(
    string Status,
    PublicMembership? Membership);

/// <summary>
/// Una declaración publicada, con el grupo y el partido que tenía la persona ese día y sus
/// temas, por orden alfabético (puede no tener ninguno). <c>correctedOn</c> es el día (en la
/// España peninsular) de su última corrección desde que se publicó, o null si no se ha
/// corregido (D-25).
/// </summary>
public sealed record PublicStatement(
    int Id,
    string Text,
    DateOnly StatedOn,
    string? Reference,
    bool IsDemo,
    PublicSource Source,
    PublicAffiliation ParliamentaryGroup,
    PublicAffiliation Party,
    IReadOnlyList<PublicTopic> Topics,
    DateOnly? CorrectedOn);

/// <summary>Un cargo, con su institución, su legislatura, su periodo y su fuente.</summary>
public sealed record PublicPosition(
    string Title,
    string Institution,
    string Legislature,
    DateOnly? StartsOn,
    DateOnly? EndsOn,
    string? Reference,
    bool IsDemo,
    PublicSource Source);

/// <summary>
/// La pertenencia a un partido (<c>kind</c> «party») o a un grupo parlamentario
/// (<c>kind</c> «group»): uno de los dos objetos llega y el otro es null.
/// </summary>
public sealed record PublicMembership(
    string Kind,
    PublicParty? Party,
    PublicParliamentaryGroup? ParliamentaryGroup,
    DateOnly? StartsOn,
    DateOnly? EndsOn,
    string? Reference,
    bool IsDemo,
    PublicSource Source);

/// <summary>Una persona en un listado, con lo justo para enlazar su ficha.</summary>
public sealed record PublicPersonSummary(
    string Slug,
    string FullName,
    bool IsDemo);

/// <summary>
/// La ficha pública de una persona. Solo incluye lo publicado. <c>source</c> y
/// <c>reference</c> acreditan su nombre (D-24).
/// </summary>
public sealed record PublicPerson(
    string Slug,
    string FullName,
    bool IsDemo,
    PublicSource? Source,
    string? Reference,
    IReadOnlyList<PublicPosition> Positions,
    IReadOnlyList<PublicMembership> Memberships,
    IReadOnlyList<PublicStatement> Statements);

/// <summary>Rutas públicas de personas. Solo las publicadas: nunca borradores ni datos internos.</summary>
public static class PeopleEndpoints
{
    public static void MapPublicPeople(this IEndpointRouteBuilder app)
    {
        app.MapGet("/people", ListPeople);
        app.MapGet("/people/{slug}", GetPerson);
    }

    /// <summary>Todas las personas publicadas, por orden alfabético: el mismo criterio para todas.</summary>
    private static async Task<IResult> ListPeople(MuninDbContext db, CancellationToken cancellationToken)
    {
        var people = await db.People
            .AsNoTracking()
            .Where(p => p.Status == PublicationStatus.Published)
            .OrderBy(p => EF.Functions.Collate(p.FullName, Ordering.Spanish))
            .ThenBy(p => p.Slug)
            .Select(p => new PublicPersonSummary(p.Slug, p.FullName, p.IsDemo))
            .ToListAsync(cancellationToken);
        return Results.Ok(people);
    }

    private static async Task<IResult> GetPerson(string slug, MuninDbContext db, CancellationToken cancellationToken)
    {
        if (!Slugs.IsValid(slug))
        {
            return NotFound(slug);
        }

        var person = await db.People
            .AsNoTracking()
            .Where(p => p.Slug == slug && p.Status == PublicationStatus.Published)
            .Select(p => new
            {
                p.Id,
                p.Slug,
                p.FullName,
                p.IsDemo,
                Source = p.Source == null
                    ? null
                    : new PublicSource(
                        p.Source.Url, p.Source.Title, p.Source.Publisher,
                        p.Source.PublishedOn, p.Source.AccessedOn, p.Source.LastUpdatedOn, p.Source.IsDemo),
                p.Reference,
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (person is null)
        {
            return NotFound(slug);
        }

        var positions = await db.Positions
            .AsNoTracking()
            .Where(p => p.PersonId == person.Id)
            .OrderByDescending(p => p.StartsOn)
            .ThenBy(p => p.Id)
            .Select(p => new PublicPosition(
                p.Title,
                p.Legislature.Institution.Name,
                p.Legislature.Name,
                p.StartsOn,
                p.EndsOn,
                p.Reference,
                p.IsDemo,
                new PublicSource(
                    p.Source.Url, p.Source.Title, p.Source.Publisher,
                    p.Source.PublishedOn, p.Source.AccessedOn, p.Source.LastUpdatedOn, p.Source.IsDemo)))
            .ToListAsync(cancellationToken);

        var periods = await Affiliations.LoadAsync(
            db.Memberships.Where(m => m.PersonId == person.Id), cancellationToken);
        var memberships = periods.Select(p => p.Membership).ToList();

        // El grupo y el partido de cada cita se calculan con los periodos de las pertenencias:
        // si después cambia de grupo, la cita conserva el que tenía ese día.
        var statements = await PublishedStatements.LoadAsync(
            PublishedStatements.Query(db.Statements)
                .Where(s => s.PersonId == person.Id)
                .OrderByDescending(s => s.StatedOn)
                .ThenBy(s => s.Id),
            cancellationToken);
        var publicStatements = statements.Select(s => s.ToPublic(periods)).ToList();

        return Results.Ok(new PublicPerson(
            person.Slug, person.FullName, person.IsDemo, person.Source, person.Reference,
            positions, memberships, publicStatements));
    }

    private static IResult NotFound(string slug) => Results.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "No encontrado",
        detail: $"No hay ninguna persona con el identificador «{slug}».");
}

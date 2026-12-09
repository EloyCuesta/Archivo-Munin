using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Public;

/// <summary>Un periodo de pertenencia a un partido, con su fuente.</summary>
public sealed record PublicMembershipPeriod(
    DateOnly? StartsOn,
    DateOnly? EndsOn,
    string? Reference,
    bool IsDemo,
    PublicSource Source);

/// <summary>
/// Una persona cuya pertenencia al partido consta en la fuente oficial de su cargo, con cada
/// uno de sus periodos. No es una afiliación (D-18).
/// </summary>
public sealed record PublicPartyPerson(
    PublicPersonSummary Person,
    IReadOnlyList<PublicMembershipPeriod> Periods);

/// <summary>
/// La ficha pública de un partido: las personas publicadas cuya pertenencia a él consta en la
/// fuente oficial de su cargo (D-18). <c>source</c> y <c>reference</c> acreditan su nombre y
/// sus siglas (D-24).
/// </summary>
public sealed record PublicPartyDetail(
    string Slug,
    string Name,
    string? ShortName,
    bool IsDemo,
    PublicSource? Source,
    string? Reference,
    IReadOnlyList<PublicPartyPerson> People);

/// <summary>Rutas públicas de partidos. Solo los publicados: nunca borradores ni datos internos.</summary>
public static class PartiesEndpoints
{
    public static void MapPublicParties(this IEndpointRouteBuilder app)
    {
        app.MapGet("/parties", ListParties);
        app.MapGet("/parties/{slug}", GetParty);
    }

    /// <summary>Todos los partidos publicados, por orden alfabético: el mismo criterio para todos.</summary>
    private static async Task<IResult> ListParties(MuninDbContext db, CancellationToken cancellationToken)
    {
        var parties = await db.Parties
            .AsNoTracking()
            .Where(p => p.Status == PublicationStatus.Published)
            .OrderBy(p => EF.Functions.Collate(p.Name, Ordering.Spanish))
            .ThenBy(p => p.Slug)
            .Select(p => new PublicParty(p.Slug, p.Name, p.ShortName, p.IsDemo))
            .ToListAsync(cancellationToken);
        return Results.Ok(parties);
    }

    private static async Task<IResult> GetParty(string slug, MuninDbContext db, CancellationToken cancellationToken)
    {
        if (!Slugs.IsValid(slug))
        {
            return NotFound(slug);
        }

        var party = await db.Parties
            .AsNoTracking()
            .Where(p => p.Slug == slug && p.Status == PublicationStatus.Published)
            .Select(p => new
            {
                p.Id,
                p.Slug,
                p.Name,
                p.ShortName,
                p.IsDemo,
                Source = p.Source == null
                    ? null
                    : new PublicSource(
                        p.Source.Url, p.Source.Title, p.Source.Publisher,
                        p.Source.PublishedOn, p.Source.AccessedOn, p.Source.LastUpdatedOn, p.Source.IsDemo),
                p.Reference,
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (party is null)
        {
            return NotFound(slug);
        }

        // Personas por orden alfabético; los periodos de cada una, del inicio más reciente al
        // más antiguo, y los que no tienen fecha de inicio al final (como en la ficha de persona).
        var rows = await db.Memberships
            .AsNoTracking()
            .Where(m => m.PartyId == party.Id && m.Person.Status == PublicationStatus.Published)
            .OrderBy(m => EF.Functions.Collate(m.Person.FullName, Ordering.Spanish))
            .ThenBy(m => m.Person.Slug)
            .ThenByDescending(m => m.StartsOn)
            .ThenBy(m => m.Id)
            .Select(m => new
            {
                Person = new PublicPersonSummary(m.Person.Slug, m.Person.FullName, m.Person.IsDemo),
                Period = new PublicMembershipPeriod(
                    m.StartsOn,
                    m.EndsOn,
                    m.Reference,
                    m.IsDemo,
                    new PublicSource(
                        m.Source.Url, m.Source.Title, m.Source.Publisher,
                        m.Source.PublishedOn, m.Source.AccessedOn, m.Source.LastUpdatedOn, m.Source.IsDemo)),
            })
            .ToListAsync(cancellationToken);

        // GroupBy conserva el orden de llegada, de las personas y de sus periodos.
        var people = rows
            .GroupBy(r => r.Person)
            .Select(g => new PublicPartyPerson(g.Key, g.Select(r => r.Period).ToList()))
            .ToList();

        return Results.Ok(new PublicPartyDetail(
            party.Slug, party.Name, party.ShortName, party.IsDemo, party.Source, party.Reference, people));
    }

    private static IResult NotFound(string slug) => Results.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "No encontrado",
        detail: $"No hay ningún partido con el identificador «{slug}».");
}

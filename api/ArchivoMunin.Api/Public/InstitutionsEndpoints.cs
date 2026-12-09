using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Public;

/// <summary>Una institución en un listado: con su ámbito («state» o «regional») y su territorio.</summary>
public sealed record PublicInstitutionSummary(
    string Slug,
    string Name,
    string? ShortName,
    string Scope,
    string? Territory,
    bool IsDemo);

/// <summary>
/// El partido de la lista de un grupo, según su fuente (D-32). No es una afiliación. Solo sale si
/// el partido está publicado.
/// </summary>
public sealed record PublicGroupParty(
    PublicParty Party,
    string? Reference,
    bool IsDemo,
    PublicSource Source);

/// <summary>
/// Un grupo parlamentario de una legislatura, con su periodo y su fuente (CAN02).
/// <c>UnpublishedParties</c> cuenta los vínculos cuyo partido sigue en borrador: no se muestran.
/// </summary>
public sealed record PublicInstitutionGroup(
    string Name,
    string? ShortName,
    DateOnly? StartsOn,
    DateOnly? EndsOn,
    string? Reference,
    bool IsDemo,
    PublicSource? Source,
    IReadOnlyList<PublicGroupParty> Parties,
    int UnpublishedParties);

/// <summary>Una legislatura de la institución, con su periodo, su fuente y sus grupos.</summary>
public sealed record PublicInstitutionLegislature(
    string Name,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    string? Reference,
    bool IsDemo,
    PublicSource? Source,
    IReadOnlyList<PublicInstitutionGroup> Groups);

/// <summary>Un cargo de una persona en la institución, con su periodo y su fuente.</summary>
public sealed record PublicInstitutionPosition(
    string Title,
    string Legislature,
    DateOnly? StartsOn,
    DateOnly? EndsOn,
    string? Reference,
    bool IsDemo,
    PublicSource Source);

/// <summary>Una persona publicada con sus cargos en la institución.</summary>
public sealed record PublicInstitutionPerson(
    PublicPersonSummary Person,
    IReadOnlyList<PublicInstitutionPosition> Positions);

/// <summary>
/// La ficha pública de una institución (CAN03): sus legislaturas con sus grupos, y las personas
/// publicadas con un cargo en ella. Nada de otra institución.
/// </summary>
public sealed record PublicInstitutionDetail(
    string Slug,
    string Name,
    string? ShortName,
    string Scope,
    string? Territory,
    bool IsDemo,
    PublicSource? Source,
    string? Reference,
    IReadOnlyList<PublicInstitutionLegislature> Legislatures,
    IReadOnlyList<PublicInstitutionPerson> People);

/// <summary>Rutas públicas de instituciones (CAN03).</summary>
public static class InstitutionsEndpoints
{
    public static void MapPublicInstitutions(this IEndpointRouteBuilder app)
    {
        app.MapGet("/institutions", ListInstitutions);
        app.MapGet("/institutions/{slug}", GetInstitution);
    }

    /// <summary>Las instituciones por nombre. Con <c>scope</c> («state» o «regional»), solo las de ese ámbito.</summary>
    private static async Task<IResult> ListInstitutions(string? scope, MuninDbContext db, CancellationToken cancellationToken)
    {
        scope = StatementsEndpoints.Blank(scope);
        InstitutionScope? wanted = null;
        if (scope is not null)
        {
            wanted = scope switch
            {
                "state" => InstitutionScope.State,
                "regional" => InstitutionScope.Regional,
                _ => null,
            };
            if (wanted is null)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Filtro no válido",
                    detail: "«scope» admite «state» o «regional».");
            }
        }

        var query = db.Institutions.AsNoTracking();
        if (wanted is { } value)
        {
            query = query.Where(i => i.Scope == value);
        }

        var rows = await query
            .OrderBy(i => EF.Functions.Collate(i.Name, Ordering.Spanish))
            .ThenBy(i => i.Slug)
            .Select(i => new { i.Slug, i.Name, i.ShortName, i.Scope, i.Territory, i.IsDemo })
            .ToListAsync(cancellationToken);
        return Results.Ok(rows
            .Select(i => new PublicInstitutionSummary(i.Slug, i.Name, i.ShortName, ScopeName(i.Scope), i.Territory, i.IsDemo))
            .ToList());
    }

    private static async Task<IResult> GetInstitution(string slug, MuninDbContext db, CancellationToken cancellationToken)
    {
        if (!Slugs.IsValid(slug))
        {
            return NotFound(slug);
        }

        var institution = await db.Institutions
            .AsNoTracking()
            .Where(i => i.Slug == slug)
            .Select(i => new
            {
                i.Id,
                i.Slug,
                i.Name,
                i.ShortName,
                i.Scope,
                i.Territory,
                i.IsDemo,
                Source = i.Source == null
                    ? null
                    : new PublicSource(
                        i.Source.Url, i.Source.Title, i.Source.Publisher,
                        i.Source.PublishedOn, i.Source.AccessedOn, i.Source.LastUpdatedOn, i.Source.IsDemo),
                i.Reference,
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (institution is null)
        {
            return NotFound(slug);
        }

        // Legislaturas de la más reciente a la más antigua.
        var legislatures = await db.Legislatures
            .AsNoTracking()
            .Where(l => l.InstitutionId == institution.Id)
            .OrderByDescending(l => l.StartsOn)
            .ThenBy(l => l.Id)
            .Select(l => new
            {
                l.Id,
                l.Name,
                l.StartsOn,
                l.EndsOn,
                l.Reference,
                l.IsDemo,
                Source = l.Source == null
                    ? null
                    : new PublicSource(
                        l.Source.Url, l.Source.Title, l.Source.Publisher,
                        l.Source.PublishedOn, l.Source.AccessedOn, l.Source.LastUpdatedOn, l.Source.IsDemo),
            })
            .ToListAsync(cancellationToken);

        // Grupos por nombre. El partido de su lista solo si está publicado (D-24, D-32).
        var groups = await db.ParliamentaryGroups
            .AsNoTracking()
            .Where(g => g.Legislature.InstitutionId == institution.Id)
            .OrderBy(g => EF.Functions.Collate(g.Name, Ordering.Spanish))
            .ThenBy(g => g.Id)
            .Select(g => new
            {
                g.LegislatureId,
                Group = new PublicInstitutionGroup(
                    g.Name,
                    g.ShortName,
                    g.StartsOn,
                    g.EndsOn,
                    g.Reference,
                    g.IsDemo,
                    g.Source == null
                        ? null
                        : new PublicSource(
                            g.Source.Url, g.Source.Title, g.Source.Publisher,
                            g.Source.PublishedOn, g.Source.AccessedOn, g.Source.LastUpdatedOn, g.Source.IsDemo),
                    g.Parties
                        .Where(l => l.Party.Status == PublicationStatus.Published)
                        .OrderBy(l => EF.Functions.Collate(l.Party.Name, Ordering.Spanish))
                        .Select(l => new PublicGroupParty(
                            new PublicParty(l.Party.Slug, l.Party.Name, l.Party.ShortName, l.Party.IsDemo),
                            l.Reference,
                            l.IsDemo,
                            new PublicSource(
                                l.Source.Url, l.Source.Title, l.Source.Publisher,
                                l.Source.PublishedOn, l.Source.AccessedOn, l.Source.LastUpdatedOn, l.Source.IsDemo)))
                        .ToList(),
                    g.Parties.Count(l => l.Party.Status != PublicationStatus.Published)),
            })
            .ToListAsync(cancellationToken);

        // Personas publicadas con un cargo en la institución, por nombre; sus cargos, del inicio
        // más reciente al más antiguo.
        var positions = await db.Positions
            .AsNoTracking()
            .Where(p => p.Legislature.InstitutionId == institution.Id
                        && p.Person.Status == PublicationStatus.Published)
            .OrderBy(p => EF.Functions.Collate(p.Person.FullName, Ordering.Spanish))
            .ThenBy(p => p.Person.Slug)
            .ThenByDescending(p => p.StartsOn)
            .ThenBy(p => p.Id)
            .Select(p => new
            {
                Person = new PublicPersonSummary(p.Person.Slug, p.Person.FullName, p.Person.IsDemo),
                Position = new PublicInstitutionPosition(
                    p.Title,
                    p.Legislature.Name,
                    p.StartsOn,
                    p.EndsOn,
                    p.Reference,
                    p.IsDemo,
                    new PublicSource(
                        p.Source.Url, p.Source.Title, p.Source.Publisher,
                        p.Source.PublishedOn, p.Source.AccessedOn, p.Source.LastUpdatedOn, p.Source.IsDemo)),
            })
            .ToListAsync(cancellationToken);

        var people = positions
            .GroupBy(r => r.Person)
            .Select(g => new PublicInstitutionPerson(g.Key, g.Select(r => r.Position).ToList()))
            .ToList();

        return Results.Ok(new PublicInstitutionDetail(
            institution.Slug,
            institution.Name,
            institution.ShortName,
            ScopeName(institution.Scope),
            institution.Territory,
            institution.IsDemo,
            institution.Source,
            institution.Reference,
            legislatures
                .Select(l => new PublicInstitutionLegislature(
                    l.Name, l.StartsOn, l.EndsOn, l.Reference, l.IsDemo, l.Source,
                    groups.Where(g => g.LegislatureId == l.Id).Select(g => g.Group).ToList()))
                .ToList(),
            people));
    }

    private static string ScopeName(InstitutionScope scope) => scope switch
    {
        InstitutionScope.Regional => "regional",
        _ => "state",
    };

    private static IResult NotFound(string slug) => Results.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "No encontrado",
        detail: $"No hay ninguna institución con el identificador «{slug}».");
}

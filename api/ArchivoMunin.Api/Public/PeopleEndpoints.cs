using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Public;

/// <summary>La fuente de un dato publicado (una declaración, un cargo, una pertenencia).</summary>
public sealed record PublicSource(
    string Url,
    string Title,
    string? Publisher,
    DateOnly? PublishedOn,
    DateOnly AccessedOn,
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

/// <summary>Una declaración publicada, con el grupo y el partido que tenía la persona ese día.</summary>
public sealed record PublicStatement(
    int Id,
    string Text,
    DateOnly StatedOn,
    string? Reference,
    bool IsDemo,
    PublicSource Source,
    PublicAffiliation ParliamentaryGroup,
    PublicAffiliation Party);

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

/// <summary>La ficha pública de una persona. Solo incluye lo publicado.</summary>
public sealed record PublicPerson(
    string Slug,
    string FullName,
    bool IsDemo,
    IReadOnlyList<PublicPosition> Positions,
    IReadOnlyList<PublicMembership> Memberships,
    IReadOnlyList<PublicStatement> Statements);

/// <summary>Rutas públicas de personas. No devuelven borradores ni datos internos.</summary>
public static class PeopleEndpoints
{
    private const string PartyKind = "party";
    private const string GroupKind = "group";

    public static void MapPublicPeople(this IEndpointRouteBuilder app)
    {
        app.MapGet("/people", ListPeople);
        app.MapGet("/people/{slug}", GetPerson);
    }

    /// <summary>Todas las personas con ficha, por orden alfabético: el mismo criterio para todas.</summary>
    private static async Task<IResult> ListPeople(MuninDbContext db, CancellationToken cancellationToken)
    {
        var people = await db.People
            .AsNoTracking()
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
            .Where(p => p.Slug == slug)
            .Select(p => new { p.Id, p.Slug, p.FullName, p.IsDemo })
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
                    p.Source.PublishedOn, p.Source.AccessedOn, p.Source.IsDemo)))
            .ToListAsync(cancellationToken);

        var membershipRows = await db.Memberships
            .AsNoTracking()
            .Where(m => m.PersonId == person.Id)
            .OrderByDescending(m => m.StartsOn)
            .ThenBy(m => m.Id)
            .Select(m => new
            {
                Public = new PublicMembership(
                    m.PartyId != null ? PartyKind : GroupKind,
                    m.Party == null
                        ? null
                        : new PublicParty(m.Party.Slug, m.Party.Name, m.Party.ShortName, m.Party.IsDemo),
                    m.ParliamentaryGroup == null
                        ? null
                        : new PublicParliamentaryGroup(
                            m.ParliamentaryGroup.Name, m.ParliamentaryGroup.ShortName,
                            m.ParliamentaryGroup.Legislature.Institution.Name,
                            m.ParliamentaryGroup.Legislature.Name, m.ParliamentaryGroup.IsDemo),
                    m.StartsOn,
                    m.EndsOn,
                    m.Reference,
                    m.IsDemo,
                    new PublicSource(
                        m.Source.Url, m.Source.Title, m.Source.Publisher,
                        m.Source.PublishedOn, m.Source.AccessedOn, m.Source.IsDemo)),
                // Las fechas de la legislatura del grupo: un grupo no existe fuera de ellas.
                LegislatureStartsOn = m.ParliamentaryGroup == null
                    ? (DateOnly?)null
                    : m.ParliamentaryGroup.Legislature.StartsOn,
                LegislatureEndsOn = m.ParliamentaryGroup == null
                    ? null
                    : m.ParliamentaryGroup.Legislature.EndsOn,
            })
            .ToListAsync(cancellationToken);

        var memberships = membershipRows.Select(m => m.Public).ToList();
        var periods = membershipRows
            .Select(m => new CoveredPeriod(m.Public, m.LegislatureStartsOn, m.LegislatureEndsOn))
            .ToList();

        var statements = await db.Statements
            .AsNoTracking()
            .Where(s => s.PersonId == person.Id && s.Status == StatementStatus.Published && s.Source != null)
            .OrderByDescending(s => s.StatedOn)
            .ThenBy(s => s.Id)
            .Select(s => new
            {
                s.Id,
                s.Text,
                s.StatedOn,
                s.Reference,
                s.IsDemo,
                Source = new PublicSource(
                    s.Source!.Url, s.Source.Title, s.Source.Publisher,
                    s.Source.PublishedOn, s.Source.AccessedOn, s.Source.IsDemo),
            })
            .ToListAsync(cancellationToken);

        // El grupo y el partido de cada cita se calculan con los periodos de las pertenencias:
        // si después cambia de grupo, la cita conserva el que tenía ese día.
        var publicStatements = statements
            .Select(s => new PublicStatement(
                s.Id,
                s.Text,
                s.StatedOn,
                s.Reference,
                s.IsDemo,
                s.Source,
                AffiliationOn(periods, GroupKind, s.StatedOn),
                AffiliationOn(periods, PartyKind, s.StatedOn)))
            .ToList();

        return Results.Ok(new PublicPerson(
            person.Slug, person.FullName, person.IsDemo, positions, memberships, publicStatements));
    }

    /// <summary>Una pertenencia con las fechas de la legislatura de su grupo, si es a un grupo.</summary>
    private sealed record CoveredPeriod(PublicMembership Membership, DateOnly? LegislatureStartsOn, DateOnly? LegislatureEndsOn)
    {
        /// <summary>
        /// Si la pertenencia acredita una fecha. Hace falta su inicio: sin él no se sabe si la
        /// cubría. Sin fin, solo cubre hasta la fecha en que se consultó su fuente, porque no
        /// se sabe qué pasó después. Un grupo, además, solo dentro de su legislatura.
        /// </summary>
        public bool Covers(DateOnly date)
        {
            var membership = Membership;
            if (membership.StartsOn is not { } startsOn || date < startsOn)
            {
                return false;
            }
            if (date > (membership.EndsOn ?? membership.Source.AccessedOn))
            {
                return false;
            }
            return (LegislatureStartsOn is null || date >= LegislatureStartsOn)
                && (LegislatureEndsOn is null || date <= LegislatureEndsOn);
        }
    }

    /// <summary>
    /// El grupo o el partido en una fecha. Si varias pertenencias la acreditan y coinciden
    /// (el mismo grupo o partido en dos fuentes), vale la que empezó más tarde. Si no coinciden
    /// (dos cámaras, o un error en los datos), no se elige una: queda en conflicto para revisar.
    /// </summary>
    private static PublicAffiliation AffiliationOn(IEnumerable<CoveredPeriod> periods, string kind, DateOnly date)
    {
        // Llegan ordenadas por inicio, de la más reciente a la más antigua.
        var covering = periods
            .Where(p => p.Membership.Kind == kind && p.Covers(date))
            .Select(p => p.Membership)
            .ToList();
        if (covering.Count == 0)
        {
            return new PublicAffiliation("missing", null);
        }

        // Los record se comparan por valor: el mismo partido (slug) o el mismo grupo (nombre, institución y legislatura).
        var distinct = covering.Select(m => (object?)m.Party ?? m.ParliamentaryGroup).Distinct().Count();
        return distinct == 1
            ? new PublicAffiliation("documented", covering[0])
            : new PublicAffiliation("conflict", null);
    }

    private static IResult NotFound(string slug) => Results.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "No encontrado",
        detail: $"No hay ninguna persona con el identificador «{slug}».");
}

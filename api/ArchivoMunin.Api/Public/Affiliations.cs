using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Public;

/// <summary>
/// Una pertenencia de una persona y, si es a un grupo, el periodo en que el grupo existe: el
/// suyo (CAN02) dentro del de su legislatura.
/// </summary>
internal sealed record CoveredPeriod(
    int PersonId,
    PublicMembership Membership,
    DateOnly? GroupStartsOn,
    DateOnly? GroupEndsOn)
{
    /// <summary>
    /// Si la pertenencia acredita una fecha. Hace falta su inicio: sin él no se sabe si la
    /// cubría. Sin fin, solo cubre hasta la fecha en que se consultó su fuente, porque no
    /// se sabe qué pasó después. Un grupo, además, solo dentro de su periodo.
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
        return (GroupStartsOn is null || date >= GroupStartsOn)
            && (GroupEndsOn is null || date <= GroupEndsOn);
    }
}

/// <summary>
/// El grupo y el partido de una persona en una fecha, calculados con los periodos de sus
/// pertenencias (D-18). Los usan la ficha de persona y la búsqueda de declaraciones.
/// </summary>
internal static class Affiliations
{
    public const string PartyKind = "party";
    public const string GroupKind = "group";
    public const string Documented = "documented";

    /// <summary>
    /// Las pertenencias de la consulta, con su partido o su grupo, su periodo y su fuente,
    /// del inicio más reciente al más antiguo. Una pertenencia a un partido sin publicar no se
    /// muestra ni acredita ninguna fecha (D-24).
    /// </summary>
    public static async Task<List<CoveredPeriod>> LoadAsync(IQueryable<Membership> memberships, CancellationToken cancellationToken)
    {
        var rows = await memberships
            .AsNoTracking()
            .Where(m => m.PartyId == null || m.Party!.Status == PublicationStatus.Published)
            .OrderByDescending(m => m.StartsOn)
            .ThenBy(m => m.Id)
            .Select(m => new
            {
                m.PersonId,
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
                        m.Source.PublishedOn, m.Source.AccessedOn, m.Source.LastUpdatedOn, m.Source.IsDemo)),
                // Las fechas del grupo (CAN02) y las de su legislatura: un grupo no existe fuera de
                // ninguna de las dos.
                GroupStartsOn = m.ParliamentaryGroup == null ? null : m.ParliamentaryGroup.StartsOn,
                GroupEndsOn = m.ParliamentaryGroup == null ? null : m.ParliamentaryGroup.EndsOn,
                LegislatureStartsOn = m.ParliamentaryGroup == null
                    ? (DateOnly?)null
                    : m.ParliamentaryGroup.Legislature.StartsOn,
                LegislatureEndsOn = m.ParliamentaryGroup == null
                    ? null
                    : m.ParliamentaryGroup.Legislature.EndsOn,
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new CoveredPeriod(
                r.PersonId, r.Public,
                Later(r.GroupStartsOn, r.LegislatureStartsOn),
                Earlier(r.GroupEndsOn, r.LegislatureEndsOn)))
            .ToList();
    }

    /// <summary>La más tardía de dos fechas que pueden faltar.</summary>
    private static DateOnly? Later(DateOnly? a, DateOnly? b) => a is null ? b : b is null ? a : a > b ? a : b;

    /// <summary>La más temprana de dos fechas que pueden faltar.</summary>
    private static DateOnly? Earlier(DateOnly? a, DateOnly? b) => a is null ? b : b is null ? a : a < b ? a : b;

    /// <summary>
    /// El grupo o el partido en una fecha. Si varias pertenencias la acreditan y coinciden
    /// (el mismo grupo o partido en dos fuentes), vale la que empezó más tarde. Si no coinciden
    /// (dos cámaras, o un error en los datos), no se elige una: queda en conflicto para revisar.
    /// </summary>
    public static PublicAffiliation On(IEnumerable<CoveredPeriod> periods, string kind, DateOnly date)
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
            ? new PublicAffiliation(Documented, covering[0])
            : new PublicAffiliation("conflict", null);
    }
}

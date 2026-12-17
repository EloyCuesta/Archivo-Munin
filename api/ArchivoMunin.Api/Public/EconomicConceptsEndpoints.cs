using System.Globalization;
using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Public;

/// <summary>La institución a la que se refiere un concepto económico.</summary>
public sealed record PublicConceptInstitution(string Slug, string Name, string? ShortName, bool IsDemo);

/// <summary>
/// El cargo de una persona al que se refiere una cifra declarada o un pago documentado, con su
/// legislatura y su periodo. Un baremo no lleva cargo de persona: lleva el cargo de la norma (<c>role</c>).
/// </summary>
public sealed record PublicConceptPosition(
    string Title,
    string Legislature,
    DateOnly? StartsOn,
    DateOnly? EndsOn,
    PublicPersonSummary Person);

/// <summary>
/// Un concepto económico publicado (T17, D-38). <c>nature</c> es «scale» (baremo: lo que
/// corresponde al cargo según la norma), «declared» (cifra declarada por la persona) o «paid»
/// (pago documentado). <c>amount</c> es null si la fuente no da la cuantía: nunca 0. Con
/// importe llegan la moneda (ISO 4217) y la unidad; sin él, la unidad solo si la fuente la da.
/// </summary>
public sealed record PublicEconomicConcept(
    int Id,
    string Name,
    string Nature,
    PublicConceptInstitution Institution,
    string? Role,
    PublicConceptPosition? Position,
    decimal? Amount,
    string? Currency,
    string? Unit,
    DateOnly? StartsOn,
    DateOnly? EndsOn,
    PublicSource Source,
    string? Reference,
    bool IsDemo);

/// <summary>Los nombres de la naturaleza y la unidad tal como los dan la API y el panel.</summary>
public static class EconomicConceptText
{
    public static string NatureName(AmountNature nature) => nature switch
    {
        AmountNature.Scale => "scale",
        AmountNature.Declared => "declared",
        AmountNature.Paid => "paid",
        _ => throw new ArgumentOutOfRangeException(nameof(nature), nature, "Naturaleza desconocida."),
    };

    public static AmountNature? ParseNature(string? name) => name?.Trim() switch
    {
        "scale" => AmountNature.Scale,
        "declared" => AmountNature.Declared,
        "paid" => AmountNature.Paid,
        _ => null,
    };

    public static string? UnitName(AmountUnit? unit) => unit switch
    {
        null => null,
        AmountUnit.Monthly => "monthly",
        AmountUnit.Yearly => "yearly",
        AmountUnit.Daily => "daily",
        AmountUnit.PerSession => "perSession",
        AmountUnit.PerKilometre => "perKilometre",
        AmountUnit.OneOff => "oneOff",
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Unidad desconocida."),
    };

    public static AmountUnit? ParseUnit(string? name) => name?.Trim() switch
    {
        "monthly" => AmountUnit.Monthly,
        "yearly" => AmountUnit.Yearly,
        "daily" => AmountUnit.Daily,
        "perSession" => AmountUnit.PerSession,
        "perKilometre" => AmountUnit.PerKilometre,
        "oneOff" => AmountUnit.OneOff,
        _ => null,
    };
}

/// <summary>
/// La lectura pública de los conceptos económicos (T17): los baremos de una institución, o lo
/// declarado y lo pagado a una persona por sus cargos. Solo lo publicado, y nada de una persona
/// en borrador (D-24). No suma ni calcula totales: cada fila es la cifra que da su fuente.
/// </summary>
public static class EconomicConceptsEndpoints
{
    private static readonly StringComparer Spanish = StringComparer.Create(CultureInfo.GetCultureInfo("es-ES"), true);

    public static void MapPublicEconomicConcepts(this IEndpointRouteBuilder app) =>
        app.MapGet("/economic-concepts", List);

    private static async Task<IResult> List(string? institution, string? person, MuninDbContext db, CancellationToken cancellationToken)
    {
        institution = StatementsEndpoints.Blank(institution);
        person = StatementsEndpoints.Blank(person);
        if ((institution is null) == (person is null))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Filtro no válido",
                detail: "Indica «institution» (los baremos de una institución) o «person» (lo declarado y lo pagado a una persona), uno de los dos.");
        }

        var slug = (institution ?? person)!;
        if (!Slugs.IsValid(slug))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Filtro no válido",
                detail: $"«{(institution is null ? "person" : "institution")}» no es un enlace válido.");
        }

        var published = db.EconomicConcepts.AsNoTracking().Where(c => c.Status == StatementStatus.Published);
        var query = institution is not null
            ? published.Where(c => c.Nature == AmountNature.Scale && c.Institution!.Slug == slug)
            : published.Where(c => c.Nature != AmountNature.Scale
                && c.Position!.Person.Slug == slug
                && c.Position.Person.Status == PublicationStatus.Published);

        var rows = await query
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.Nature,
                Institution = c.Institution != null
                    ? new PublicConceptInstitution(c.Institution.Slug, c.Institution.Name, c.Institution.ShortName, c.Institution.IsDemo)
                    : new PublicConceptInstitution(
                        c.Position!.Legislature.Institution.Slug,
                        c.Position.Legislature.Institution.Name,
                        c.Position.Legislature.Institution.ShortName,
                        c.Position.Legislature.Institution.IsDemo),
                c.Role,
                Position = c.Position == null
                    ? null
                    : new PublicConceptPosition(
                        c.Position.Title,
                        c.Position.Legislature.Name,
                        c.Position.StartsOn,
                        c.Position.EndsOn,
                        new PublicPersonSummary(c.Position.Person.Slug, c.Position.Person.FullName, c.Position.Person.IsDemo)),
                c.Amount,
                c.Currency,
                c.Unit,
                c.StartsOn,
                c.EndsOn,
                Source = new PublicSource(
                    c.Source.Url, c.Source.Title, c.Source.Publisher, c.Source.PublishedOn,
                    c.Source.AccessedOn, c.Source.LastUpdatedOn, c.Source.IsDemo),
                c.Reference,
                c.IsDemo,
            })
            .ToListAsync(cancellationToken);

        // Por cargo y por naturaleza, y dentro de cada uno, lo más reciente primero.
        return Results.Ok(rows
            .OrderBy(r => r.Role ?? r.Position!.Title, Spanish)
            .ThenBy(r => r.Nature)
            .ThenByDescending(r => r.StartsOn ?? DateOnly.MinValue)
            .ThenBy(r => r.Name, Spanish)
            .ThenBy(r => r.Id)
            .Select(r => new PublicEconomicConcept(
                r.Id, r.Name, EconomicConceptText.NatureName(r.Nature), r.Institution, r.Role, r.Position,
                r.Amount, r.Currency, EconomicConceptText.UnitName(r.Unit), r.StartsOn, r.EndsOn,
                r.Source, r.Reference, r.IsDemo)));
    }
}

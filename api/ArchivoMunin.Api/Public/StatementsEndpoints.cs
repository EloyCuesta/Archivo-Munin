using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Public;

/// <summary>Una declaración en una búsqueda, con la persona que la dijo.</summary>
public sealed record PublicStatementResult(
    PublicPersonSummary Person,
    PublicStatement Statement);

/// <summary>
/// El resultado de una búsqueda: cuántas declaraciones coinciden (<c>total</c>) y las más
/// recientes de ellas, como mucho <c>limit</c>.
/// </summary>
public sealed record PublicStatementSearch(
    int Total,
    int Limit,
    IReadOnlyList<PublicStatementResult> Statements);

/// <summary>Lo justo de una declaración para ordenarla, contarla y calcular su partido.</summary>
internal sealed record Candidate(int Id, int PersonId, DateOnly StatedOn);

/// <summary>Una declaración publicada tal como sale de la base, antes de calcular su grupo y su partido.</summary>
internal sealed record StatementRow(
    int Id,
    int PersonId,
    PublicPersonSummary Person,
    string Text,
    DateOnly StatedOn,
    string? Reference,
    bool IsDemo,
    PublicSource Source,
    IReadOnlyList<PublicTopic> Topics,
    DateTime? CorrectedAt)
{
    /// <summary>La declaración pública, con el grupo y el partido de su fecha según las pertenencias de su persona.</summary>
    public PublicStatement ToPublic(IEnumerable<CoveredPeriod> periods) => new(
        Id,
        Text,
        StatedOn,
        Reference,
        IsDemo,
        Source,
        Affiliations.On(periods, Affiliations.GroupKind, StatedOn),
        Affiliations.On(periods, Affiliations.PartyKind, StatedOn),
        Topics,
        CorrectedAt is { } corrected ? Dates.MadridDate(corrected) : null);
}

/// <summary>Las declaraciones que se pueden mostrar y cómo se leen, para la ficha de persona y la búsqueda.</summary>
internal static class PublishedStatements
{
    /// <summary>
    /// Solo las publicadas, que siempre tienen fuente, de personas publicadas. Los borradores
    /// no salen nunca, ni las citas de una persona en borrador (D-24).
    /// </summary>
    public static IQueryable<Statement> Query(IQueryable<Statement> statements) => statements
        .AsNoTracking()
        .Where(s => s.Status == StatementStatus.Published
            && s.Source != null
            && s.Person.Status == PublicationStatus.Published);

    /// <summary>Cada declaración de la consulta con su persona, su fuente y sus temas, en el orden de la consulta.</summary>
    public static async Task<List<StatementRow>> LoadAsync(IQueryable<Statement> statements, CancellationToken cancellationToken)
    {
        var rows = await statements
            .Select(s => new
            {
                s.Id,
                s.PersonId,
                Person = new PublicPersonSummary(s.Person.Slug, s.Person.FullName, s.Person.IsDemo),
                s.Text,
                s.StatedOn,
                s.Reference,
                s.IsDemo,
                Source = new PublicSource(
                    s.Source!.Url, s.Source.Title, s.Source.Publisher,
                    s.Source.PublishedOn, s.Source.AccessedOn, s.Source.LastUpdatedOn, s.Source.IsDemo),
                Topics = s.Topics
                    .OrderBy(t => EF.Functions.Collate(t.Name, Ordering.Spanish))
                    .ThenBy(t => t.Slug)
                    .Select(t => new PublicTopic(t.Slug, t.Name))
                    .ToList(),
                // La última corrección desde el panel, si la hubo (D-25). Ni el motivo ni la
                // cuenta salen de él.
                CorrectedAt = s.Revisions
                    .Where(r => r.Action == RevisionAction.Corrected)
                    .Max(r => (DateTime?)r.CreatedAt),
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new StatementRow(
                r.Id, r.PersonId, r.Person, r.Text, r.StatedOn, r.Reference, r.IsDemo, r.Source, r.Topics, r.CorrectedAt))
            .ToList();
    }
}

/// <summary>
/// La búsqueda pública de declaraciones: por texto, persona, partido, tema y fechas (D-20).
/// Solo devuelve declaraciones publicadas.
/// </summary>
public static partial class StatementsEndpoints
{
    /// <summary>Cuántas declaraciones devuelve como mucho una búsqueda: las más recientes.</summary>
    public const int Limit = 100;

    /// <summary>Largo máximo del texto buscado, en caracteres.</summary>
    private const int MaxQueryLength = 200;

    /// <summary>
    /// Las palabras más cortas no se buscan: el índice de texto completo de InnoDB no las
    /// guarda (innodb_ft_min_token_size vale 3 por defecto).
    /// </summary>
    private const int MinWordLength = 3;

    /// <summary>
    /// Una palabra: letras, cifras y guiones bajos seguidos, como las corta el índice de InnoDB.
    /// Todo lo demás (también los operadores de MySQL) separa.
    /// </summary>
    [GeneratedRegex(@"[\p{L}\p{N}_]+")]
    private static partial Regex Word();

    /// <summary>
    /// Palabras muy comunes (artículos, preposiciones, conjunciones, pronombres) que no se
    /// exigen si hay otras: como todas las palabras son obligatorias, «subida de los impuestos»
    /// no encontraría «subida de impuestos». Si el texto solo tiene palabras de esta lista, se
    /// buscan ellas. No incluye verbos ni palabras que cambian el sentido («sin», «muy»). Van
    /// sin tildes; se comparan sin ellas. La lista de InnoDB es la inglesa.
    /// </summary>
    private static readonly HashSet<string> CommonWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "los", "las", "del", "que", "por", "con", "una", "uno", "unos", "unas", "para", "como", "mas",
        "pero", "sus", "este", "esta", "esto", "estos", "estas", "ese", "esa", "eso", "esos", "esas", "sobre",
        "entre", "ante", "desde", "hasta", "hacia", "tras", "segun", "cuando", "donde", "porque", "tambien",
        "les", "nos", "ella", "ellas", "ellos",
    };

    public static void MapPublicStatements(this IEndpointRouteBuilder app)
    {
        app.MapGet("/statements", Search);
    }

    private static async Task<IResult> Search(
        string? q,
        string? person,
        string? party,
        string? topic,
        string? from,
        string? to,
        MuninDbContext db,
        CancellationToken cancellationToken)
    {
        // Los filtros vacíos (?tema=) cuentan como ausentes, igual que en el formulario de la web.
        q = Blank(q);
        person = Blank(person);
        party = Blank(party);
        topic = Blank(topic);

        if (!TryParseDate(Blank(from), out var fromDate))
        {
            return BadRequest("«from» no es una fecha válida. Escríbela como año-mes-día, por ejemplo 2026-01-15.");
        }
        if (!TryParseDate(Blank(to), out var toDate))
        {
            return BadRequest("«to» no es una fecha válida. Escríbela como año-mes-día, por ejemplo 2026-01-15.");
        }
        if (fromDate > toDate)
        {
            return BadRequest("«from» es posterior a «to»: no hay ningún día entre las dos fechas.");
        }

        string? pattern = null;
        if (q is not null)
        {
            if (q.Length > MaxQueryLength)
            {
                return BadRequest($"El texto buscado es demasiado largo: como mucho, {MaxQueryLength} caracteres.");
            }
            pattern = BooleanPattern(q);
            if (pattern is null)
            {
                return BadRequest(
                    "No queda ninguna palabra que buscar: no se buscan las de menos de tres letras, tampoco las siglas de dos. Prueba con otras palabras o usa los filtros.");
            }
        }

        // Un identificador con un formato imposible no puede coincidir con nada.
        if ((person is not null && !Slugs.IsValid(person))
            || (party is not null && !Slugs.IsValid(party))
            || (topic is not null && !Slugs.IsValid(topic)))
        {
            return Results.Ok(new PublicStatementSearch(0, Limit, []));
        }

        // El texto se busca con MATCH … AGAINST sobre el índice de texto completo. Se escribe en
        // SQL (con el patrón como parámetro) porque EF.Functions.Match del proveedor no se
        // traduce con EF Core 10; el resto de filtros se añade encima con LINQ.
        var source = pattern is null
            ? db.Statements
            : db.Statements.FromSql(
                $"SELECT * FROM `statements` WHERE MATCH(`Text`) AGAINST ({pattern} IN BOOLEAN MODE)");
        var query = PublishedStatements.Query(source);
        if (person is not null)
        {
            query = query.Where(s => s.Person.Slug == person);
        }
        if (topic is not null)
        {
            query = query.Where(s => s.Topics.Any(t => t.Slug == topic));
        }
        if (fromDate is { } fromValue)
        {
            query = query.Where(s => s.StatedOn >= fromValue);
        }
        if (toDate is { } toValue)
        {
            query = query.Where(s => s.StatedOn <= toValue);
        }
        if (party is not null)
        {
            // Primero descarta en la base a quien nunca tuvo ese partido; el de la fecha se
            // calcula después, con la misma regla que la ficha (D-18).
            query = query.Where(s => s.Person.Memberships.Any(m => m.Party != null && m.Party.Slug == party));
        }

        var ordered = query
            .OrderByDescending(s => s.StatedOn)
            .ThenBy(s => s.Id)
            .Select(s => new Candidate(s.Id, s.PersonId, s.StatedOn));

        int total;
        List<Candidate> page;
        Dictionary<int, List<CoveredPeriod>> periodsByPerson = [];
        if (party is null)
        {
            // Sin partido, todo se resuelve en la base: el recuento y las más recientes.
            total = await query.CountAsync(cancellationToken);
            page = await ordered.Take(Limit).ToListAsync(cancellationToken);
        }
        else
        {
            var candidates = await ordered.ToListAsync(cancellationToken);
            periodsByPerson = await LoadPeriodsAsync(db, candidates.Select(c => c.PersonId), cancellationToken);
            // Cuenta el partido de la fecha de la cita, no el actual. Una cita cuyo partido no
            // consta, o está en conflicto, no es de ningún partido.
            candidates = candidates
                .Where(c => Affiliations.On(PeriodsOf(periodsByPerson, c.PersonId), Affiliations.PartyKind, c.StatedOn)
                    is { Status: Affiliations.Documented, Membership.Party.Slug: var slug } && slug == party)
                .ToList();
            total = candidates.Count;
            page = candidates.Take(Limit).ToList();
        }

        var pageIds = page.Select(c => c.Id).ToList();
        var rows = (await PublishedStatements.LoadAsync(
                PublishedStatements.Query(db.Statements).Where(s => pageIds.Contains(s.Id)), cancellationToken))
            .ToDictionary(r => r.Id);

        var missingPeople = page.Select(c => c.PersonId).Where(id => !periodsByPerson.ContainsKey(id)).ToList();
        if (missingPeople.Count > 0)
        {
            foreach (var (personId, periods) in await LoadPeriodsAsync(db, missingPeople, cancellationToken))
            {
                periodsByPerson[personId] = periods;
            }
        }

        // En el orden de la búsqueda. Si una cita deja de estar publicada entre las dos
        // consultas, no se muestra ni se cuenta.
        var results = page
            .Where(c => rows.ContainsKey(c.Id))
            .Select(c => rows[c.Id])
            .Select(r => new PublicStatementResult(r.Person, r.ToPublic(PeriodsOf(periodsByPerson, r.PersonId))))
            .ToList();
        total -= page.Count - results.Count;

        return Results.Ok(new PublicStatementSearch(total, Limit, results));
    }

    /// <summary>
    /// El texto buscado en el modo booleano de MySQL: cada palabra de tres letras o más es
    /// obligatoria y vale también como principio de otra («vivienda» encuentra «viviendas»).
    /// Las muy comunes se dejan fuera, salvo que no haya otras. Null si no queda ninguna
    /// palabra que buscar.
    /// </summary>
    private static string? BooleanPattern(string text)
    {
        var words = Word()
            .Matches(text.Normalize(NormalizationForm.FormC))
            .Select(m => m.Value)
            .Where(w => w.Length >= MinWordLength)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var specific = words.Where(w => !CommonWords.Contains(Texts.WithoutAccents(w))).ToList();
        if (specific.Count > 0)
        {
            words = specific;
        }
        return words.Count == 0 ? null : string.Join(' ', words.Select(w => $"+{w}*"));
    }

    private static async Task<Dictionary<int, List<CoveredPeriod>>> LoadPeriodsAsync(
        MuninDbContext db, IEnumerable<int> personIds, CancellationToken cancellationToken)
    {
        var ids = personIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }
        var periods = await Affiliations.LoadAsync(
            db.Memberships.Where(m => ids.Contains(m.PersonId)), cancellationToken);
        // GroupBy conserva el orden de llegada: del inicio más reciente al más antiguo.
        return periods.GroupBy(p => p.PersonId).ToDictionary(g => g.Key, g => g.ToList());
    }

    private static IEnumerable<CoveredPeriod> PeriodsOf(Dictionary<int, List<CoveredPeriod>> periodsByPerson, int personId) =>
        periodsByPerson.TryGetValue(personId, out var periods) ? periods : [];

    internal static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Una fecha AAAA-MM-DD, o ninguna. False si llega pero no es una fecha válida.</summary>
    internal static bool TryParseDate(string? value, out DateOnly? date)
    {
        date = null;
        if (value is null)
        {
            return true;
        }
        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            date = parsed;
            return true;
        }
        return false;
    }

    private static IResult BadRequest(string detail) => Results.Problem(
        statusCode: StatusCodes.Status400BadRequest,
        title: "Búsqueda no válida",
        detail: detail);
}

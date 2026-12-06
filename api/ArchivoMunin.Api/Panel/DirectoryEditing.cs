using System.Buffers;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using ArchivoMunin.Api.Model;
using ArchivoMunin.Api.Public;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace ArchivoMunin.Api.Panel;

/// <summary>
/// La fuente que acredita un dato, tal como la envía un formulario del panel. Las fechas, en
/// AAAA-MM-DD. Si no llega ningún campo, el dato queda sin fuente.
/// </summary>
public sealed record SourceInput(string? Url, string? Title, string? Publisher, string? PublishedOn, string? AccessedOn);

/// <summary>
/// Lo que envía un botón que cambia el estado sin tocar los datos («Publicar»): la versión que
/// leyó el formulario (<c>updatedAt</c>), para no publicar lo que otra persona haya cambiado
/// mientras tanto. Sin ella, no se comprueba.
/// </summary>
public sealed record PublishInput(string? UpdatedAt);

/// <summary>La fuente de un partido o de una persona, tal como la ve el panel.</summary>
public sealed record PanelSource(string Url, string Title, string? Publisher, DateOnly? PublishedOn, DateOnly AccessedOn, bool IsDemo)
{
    public static PanelSource? From(Source? source) => source is null
        ? null
        : new PanelSource(source.Url, source.Title, source.Publisher, source.PublishedOn, source.AccessedOn, source.IsDemo);
}

/// <summary>Los errores de un formulario, por campo, para responder con un ValidationProblem.</summary>
internal sealed class FormErrors
{
    private readonly Dictionary<string, string[]> errors = new(StringComparer.Ordinal);

    public bool HasAny => errors.Count > 0;

    /// <summary>Anota el primer problema de cada campo; los siguientes del mismo campo no se añaden.</summary>
    public void Add(string field, string message) => errors.TryAdd(field, [message]);

    public IResult ToResult() => Results.ValidationProblem(
        errors,
        title: "Hay datos que corregir",
        detail: "No se ha guardado nada. El problema de cada campo está en «errors».");
}

/// <summary>Una fuente leída del formulario y ya comprobada.</summary>
internal sealed record SourceData(string Url, string Title, string? Publisher, DateOnly? PublishedOn, DateOnly AccessedOn);

/// <summary>
/// Las reglas comunes de los formularios del panel: las de partidos y personas (D-24), que
/// usan también las citas (D-25).
/// </summary>
internal static partial class DirectoryEditing
{
    public const int MaxReferenceLength = 200;
    public const int MaxUrlLength = 2048;
    public const int MaxTitleLength = 300;
    public const int MaxPublisherLength = 200;

    /// <summary>Uno o más espacios, tabuladores o saltos de línea seguidos.</summary>
    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    /// <summary>El estado tal como lo ve el panel: «draft» o «published».</summary>
    public static string StatusName(PublicationStatus status) =>
        status == PublicationStatus.Published ? "published" : "draft";

    /// <summary>El estado de una cita tal como lo ve el panel: «draft», «published» o «retired».</summary>
    public static string StatusName(StatementStatus status) => status switch
    {
        StatementStatus.Published => "published",
        StatementStatus.Retired => "retired",
        _ => "draft",
    };

    /// <summary>
    /// El límite del cuerpo de las rutas que escriben en el panel. Un formulario entero ocupa unos
    /// pocos KB; sin límite propio, la API leería hasta 30 MB.
    /// </summary>
    public const long MaxBodyBytes = 64 * 1024;

    /// <summary>
    /// La respuesta cuando otra petición ha cambiado el registro desde que se abrió el formulario
    /// o mientras se guardaba (por ejemplo, lo ha publicado): no se guarda nada (D-24 y D-25).
    /// </summary>
    public static IResult Conflict(string record) => Results.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "El registro ha cambiado",
        detail: $"Alguien ha cambiado {record} desde que se abrió el formulario o mientras se guardaba, así que no se ha guardado nada. Vuelve a abrirlo y repite los cambios.");

    /// <summary>
    /// Si el formulario trae la versión que leyó (<c>updatedAt</c>, en ISO 8601) y el registro ha
    /// cambiado desde entonces, la respuesta 409: una edición no pisa otra hecha mientras el
    /// formulario estaba abierto (D-25). Un 400 si la versión no es una fecha y hora. Null si se
    /// puede seguir, también si no la trae.
    /// </summary>
    public static IResult? CheckVersion(string? readVersion, DateTime current, string record)
    {
        if (string.IsNullOrWhiteSpace(readVersion))
        {
            return null;
        }

        if (!DateTime.TryParse(
                readVersion.Trim(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                out var read))
        {
            var errors = new FormErrors();
            errors.Add("updatedAt", "La versión del formulario no es una fecha y hora en ISO 8601. Vuelve a abrirlo.");
            return errors.ToResult();
        }

        return read.Ticks == current.Ticks ? null : Conflict(record);
    }

    /// <summary>
    /// Si el guardado ha chocado con un índice único (error 1062 de MySQL), el campo y el mensaje
    /// que le corresponden según el nombre del índice. Null si el error es otro.
    /// </summary>
    public static (string Field, string Message)? Duplicate(
        DbUpdateException exception, IReadOnlyDictionary<string, (string Field, string Message)> byIndex)
    {
        if (exception.InnerException is not MySqlException { Number: 1062 } duplicate)
        {
            return null;
        }

        foreach (var (index, error) in byIndex)
        {
            if (duplicate.Message.Contains($"{index}'", StringComparison.Ordinal))
            {
                return error;
            }
        }

        return null;
    }

    /// <summary>El id de la cuenta que hace el cambio, para el registro.</summary>
    public static string? AccountId(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier);

    /// <summary>
    /// Un texto de una línea, sin espacios a los lados. Null si está vacío: si es obligatorio,
    /// <paramref name="missing"/> es el mensaje que se anota.
    /// </summary>
    public static string? ReadText(FormErrors errors, string field, string? value, int maxLength, string label, string? missing)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            if (missing is not null)
            {
                errors.Add(field, missing);
            }

            return null;
        }

        if (HasHiddenCharacters(text))
        {
            errors.Add(field, $"{label} no puede llevar saltos de línea, tabuladores ni caracteres invisibles o que cambien el orden del texto.");
            return null;
        }

        // La misma forma Unicode para todo lo guardado: «ñ» siempre como un solo carácter, para que
        // se compare y se cuente igual.
        text = text.Normalize(NormalizationForm.FormC);

        if (text.Length > maxLength)
        {
            errors.Add(field, $"{label} no puede pasar de {maxLength} caracteres.");
            return null;
        }

        return text;
    }

    /// <summary>
    /// Un texto de un párrafo, como una cita o un motivo: los saltos de línea, tabuladores y
    /// espacios seguidos se guardan como un solo espacio, porque al copiar de un PDF el texto llega
    /// cortado en líneas. Lo demás, como <see cref="ReadText"/>.
    /// </summary>
    public static string? ReadParagraph(FormErrors errors, string field, string? value, int maxLength, string label, string? missing) =>
        ReadText(errors, field, value is null ? null : Whitespace().Replace(value, " "), maxLength, label, missing);

    /// <summary>
    /// La fuente del formulario. Null si no llega ninguno de sus campos, o si alguno no vale:
    /// entonces el problema queda en <paramref name="errors"/>.
    /// </summary>
    public static SourceData? ReadSource(FormErrors errors, SourceInput? input)
    {
        if (input is null
            || new[] { input.Url, input.Title, input.Publisher, input.PublishedOn, input.AccessedOn }.All(string.IsNullOrWhiteSpace))
        {
            return null;
        }

        var url = ReadText(errors, "source.url", input.Url, MaxUrlLength, "La URL de la fuente", "Falta la URL de la fuente.");
        if (url is not null && !IsWebAddress(url))
        {
            errors.Add("source.url", "La URL de la fuente tiene que ser una dirección completa que empiece por https:// o http://, sin espacios y sin usuario delante del servidor.");
            url = null;
        }

        var title = ReadText(errors, "source.title", input.Title, MaxTitleLength, "El título de la fuente", "Falta el título de la fuente.");
        var publisher = ReadText(errors, "source.publisher", input.Publisher, MaxPublisherLength, "Quién publica la fuente", null);
        var today = Dates.MadridToday();
        var publishedOn = ReadDate(errors, "source.publishedOn", input.PublishedOn, "La fecha del documento", null, today);
        var accessedOn = ReadDate(errors, "source.accessedOn", input.AccessedOn, "La fecha de consulta", "Falta la fecha de consulta de la fuente.", today);
        if (publishedOn is { } published && accessedOn is { } accessed && accessed < published)
        {
            errors.Add("source.accessedOn", "La fecha de consulta no puede ser anterior a la del documento.");
        }

        return errors.HasAny || url is null || title is null || accessedOn is null
            ? null
            : new SourceData(url, title, publisher, publishedOn, accessedOn.Value);
    }

    /// <summary>
    /// Si el formulario trae una fuente distinta de la actual, su fecha de consulta no puede ser
    /// anterior a la de la actual: lo que se consultó antes no puede sustituir a lo comprobado
    /// después, y el formulario trae rellena la fecha de la fuente actual (D-24).
    /// </summary>
    public static void CheckReplacement(FormErrors errors, Source? current, SourceData? data)
    {
        if (current is not null && data is not null && !IsSame(current, data) && data.AccessedOn < current.AccessedOn)
        {
            errors.Add(
                "source.accessedOn",
                $"Una fuente nueva no puede tener una fecha de consulta anterior a la de la actual ({current.AccessedOn:yyyy-MM-dd}): pon el día en que la consultaste.");
        }
    }

    /// <summary>
    /// La fuente que queda guardada: la misma si no ha cambiado ningún dato; si no, una nueva,
    /// que es de demostración si lo es el registro. Una fuente que ya existe nunca se edita desde
    /// aquí, porque pueden citarla otras filas, y cambiar su fecha de consulta daría por
    /// comprobado todo lo que la cita (D-18).
    /// </summary>
    public static Source? Resolve(Source? current, SourceData? data, bool isDemo)
    {
        if (data is null)
        {
            return null;
        }

        if (current is not null && IsSame(current, data))
        {
            return current;
        }

        return new Source
        {
            Url = data.Url,
            Title = data.Title,
            Publisher = data.Publisher,
            PublishedOn = data.PublishedOn,
            AccessedOn = data.AccessedOn,
            IsDemo = isDemo,
        };
    }

    private static bool IsSame(Source current, SourceData data) =>
        current.Url == data.Url
        && current.Title == data.Title
        && current.Publisher == data.Publisher
        && current.PublishedOn == data.PublishedOn
        && current.AccessedOn == data.AccessedOn;

    /// <summary>
    /// El slug que pide el formulario. Si llega vacío o igual al actual, se queda el actual
    /// (vacío en un alta: entonces se genera con <see cref="FreeSlugAsync"/>). Desde que se
    /// publica, no cambia: es el enlace público.
    /// </summary>
    public static async Task<string> ReadSlugAsync(
        FormErrors errors,
        string? requested,
        string current,
        bool published,
        IQueryable<string> otherSlugs,
        string lockedMessage,
        string takenMessage,
        CancellationToken cancellationToken)
    {
        var slug = requested?.Trim();
        if (string.IsNullOrEmpty(slug) || slug == current)
        {
            return current;
        }

        if (published)
        {
            errors.Add("slug", lockedMessage);
        }
        else if (!Slugs.IsValid(slug))
        {
            errors.Add("slug", $"El enlace solo puede llevar minúsculas sin tildes, cifras y guiones entre ellas, hasta {Slugs.MaxLength} caracteres.");
        }
        else if (await otherSlugs.AnyAsync(s => s == slug, cancellationToken))
        {
            errors.Add("slug", takenMessage);
        }
        else
        {
            return slug;
        }

        return current;
    }

    /// <summary>Un slug libre a partir del nombre: el nombre convertido y, si ya existe, con «-2», «-3»…</summary>
    public static async Task<string> FreeSlugAsync(
        IQueryable<string> slugs, string name, string fallback, CancellationToken cancellationToken)
    {
        var baseSlug = Slugs.FromName(name);
        if (baseSlug.Length == 0)
        {
            baseSlug = fallback;
        }

        var taken = (await slugs.Where(s => s.StartsWith(baseSlug)).ToListAsync(cancellationToken)).ToHashSet();
        var slug = baseSlug;
        for (var n = 2; taken.Contains(slug); n++)
        {
            slug = $"{baseSlug}-{n}";
        }

        return slug;
    }

    /// <summary>
    /// Una fecha AAAA-MM-DD, desde 1900 y no posterior a <paramref name="today"/> (el día de la
    /// España peninsular, que es el que ve quien edita). Null si está vacía: si es obligatoria,
    /// <paramref name="missing"/> es el mensaje que se anota.
    /// </summary>
    public static DateOnly? ReadDate(FormErrors errors, string field, string? value, string label, string? missing, DateOnly today)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            if (missing is not null)
            {
                errors.Add(field, missing);
            }

            return null;
        }

        if (!DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            || date.Year < 1900)
        {
            errors.Add(field, $"{label} no es una fecha válida (AAAA-MM-DD).");
            return null;
        }

        if (date > today)
        {
            errors.Add(field, $"{label} no puede ser posterior a hoy.");
            return null;
        }

        return date;
    }

    /// <summary>
    /// Una dirección web completa: http o https, con servidor y sin usuario («https://boe.es@otro.example»
    /// llevaría a otro.example aunque parezca del BOE).
    /// </summary>
    private static bool IsWebAddress(string url) =>
        !url.Any(char.IsWhiteSpace)
        && Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
        && uri.Host.Length > 0
        && uri.UserInfo.Length == 0;

    /// <summary>
    /// Si el texto lleva algo que no se ve o que cambia cómo se lee: controles (saltos de línea,
    /// tabuladores), formato (marcas de dirección como U+202E, espacios de ancho cero),
    /// separadores de línea y de párrafo, uso privado, caracteres sin asignar o la mitad suelta
    /// de un par sustituto. Se mira cada carácter Unicode entero, no cada mitad.
    /// </summary>
    private static bool HasHiddenCharacters(string text)
    {
        for (var i = 0; i < text.Length;)
        {
            if (Rune.DecodeFromUtf16(text.AsSpan(i), out var rune, out var used) != OperationStatus.Done)
            {
                return true;
            }

            if (Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format
                or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator
                or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned)
            {
                return true;
            }

            i += used;
        }

        return false;
    }
}

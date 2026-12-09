using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ArchivoMunin.Api.Import;

/// <summary>
/// Un diputado o una diputada del lote, ya comprobado: lo que se importa de una fila. En el
/// Congreso, de los ficheros abiertos, con el <c>codParlamentario</c> que le da el buscador (D-26);
/// en el Parlamento de Cantabria, del directorio de la legislatura, con el enlace de su ficha
/// (D-34). <paramref name="Title"/> es el cargo como lo nombra la fuente («Diputada por Madrid»,
/// «Diputada»); <paramref name="ProfileUrl"/> y <paramref name="ProfileTitle"/>, la ficha que se
/// cita como fuente; <paramref name="SourceUpdatedOn"/>, la última actualización de lo que se
/// reutiliza, si la fuente la da (D-28); <paramref name="Reference"/>, dónde dice la ficha lo
/// importado, si el lote lo anota.
/// </summary>
internal sealed record BatchDeputy(
    string Origin,
    string ExternalId,
    string FullName,
    string Title,
    string? ElectoralList,
    DateOnly? StartsOn,
    DateOnly? LeftOn,
    string? Group,
    DateOnly? GroupStartsOn,
    DateOnly? GroupEndsOn,
    string ProfileUrl,
    string ProfileTitle,
    DateOnly? SourceUpdatedOn,
    string? Reference);

/// <summary>Una fila que no se importa: dónde está, su nombre si se pudo leer y cada problema.</summary>
internal sealed record RejectedRow(string Origin, string? Name, IReadOnlyList<string> Problems);

/// <summary>
/// Un fichero del lote: su tipo, su nombre en la carpeta, su URL oficial, cuántas filas trae y el
/// día de su última actualización, si consta.
/// </summary>
internal sealed record BatchFile(string Kind, string Path, string Url, int Rows, DateOnly? UpdatedOn);

/// <summary>
/// La institución de un lote. <paramref name="MustBeRegistered"/>: si tiene que estar ya en la base,
/// con su legislatura, registradas con su fuente (D-31), o el importador las da de alta.
/// <paramref name="IdName"/> es cómo llama la fuente al identificador de cada fila.
/// </summary>
internal sealed record BatchInstitution(
    string Slug, string Name, string? ShortName, Model.InstitutionScope Scope, bool MustBeRegistered, string IdName)
{
    public static readonly BatchInstitution Congress = new(
        "congreso-de-los-diputados", DeputyBatch.InstitutionName, "Congreso", Model.InstitutionScope.State, false, "codParlamentario");

    public static readonly BatchInstitution Cantabria = new(
        "parlamento-de-cantabria", "Parlamento de Cantabria", null, Model.InstitutionScope.Regional, true, "ficha");

    /// <summary>Las instituciones que sabe leer el importador, por su enlace.</summary>
    public static readonly IReadOnlyList<BatchInstitution> Known = [Congress, Cantabria];
}

/// <summary>
/// Un lote de diputados (D-26): <c>lote.json</c>, que dice de dónde sale cada fichero, y los
/// ficheros que nombra. Del Congreso, los tres ficheros oficiales; del Parlamento de Cantabria, la
/// relación del directorio de la legislatura (D-34). Se lee y se comprueba entero antes de tocar
/// la base: una fila con algún problema no se importa, y un lote que no se puede leer no importa
/// nada.
/// </summary>
internal sealed partial class DeputyBatch
{
    public const string ManifestName = "lote.json";
    public const string InstitutionName = "Congreso de los Diputados";

    /// <summary>Los tres ficheros de un lote: diputados en activo, de baja y el listado del buscador.</summary>
    public const string ActiveKind = "active";
    public const string LeftKind = "left";
    public const string SearchKind = "search";

    /// <summary>Mucho más que el mayor fichero de una legislatura (el de bajas de la XV ocupa 185 KB).</summary>
    private const long MaxFileBytes = 20 * 1024 * 1024;

    // Las longitudes de las columnas donde acaba cada dato: el nombre completo (200), el cargo
    // «Diputada por …» (120), la formación (150) y el grupo (200).
    private const int MaxNameLength = 200;

    // Un nombre de fichero cabe en el origen de cada fila del registro («…, fila N»: 200).
    private const int MaxFileNameLength = 150;
    private const int MaxConstituencyLength = 100;
    private const int MaxElectoralListLength = 150;
    private const int MaxGroupLength = 200;

    private static readonly JsonSerializerOptions ManifestOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,

        // Un campo mal escrito en lote.json (por ejemplo «acessedOn») para el lote en lugar de
        // quedarse sin leer.
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    private static readonly JsonSerializerOptions OfficialOptions = new();

    public required BatchInstitution Institution { get; init; }

    public required int LegislatureNumber { get; init; }

    public required DateOnly LegislatureStartsOn { get; init; }

    /// <summary>El día en que se descargaron los ficheros: la fecha de consulta de cada fuente.</summary>
    public required DateOnly AccessedOn { get; init; }

    public required IReadOnlyList<BatchFile> Files { get; init; }

    public required IReadOnlyList<BatchDeputy> Deputies { get; init; }

    public required IReadOnlyList<RejectedRow> Rejected { get; init; }

    /// <summary>Filas del buscador del Congreso que no casan con ninguna de los ficheros.</summary>
    public int UnmatchedSearchRows { get; init; }

    /// <summary>
    /// SHA-256 de <c>lote.json</c> y de los ficheros, en ese orden y en hexadecimal: el mismo lote
    /// da siempre el mismo, y cualquier cambio en un fichero da otro (D-27).
    /// </summary>
    public required string Hash { get; init; }

    /// <summary>Su nombre en la base: «XV legislatura».</summary>
    public string LegislatureName => LegislatureNameOf(LegislatureNumber);

    /// <summary>El nombre en la base de la legislatura con ese número: 15, «XV legislatura».</summary>
    public static string LegislatureNameOf(int number) => $"{Roman(number)} legislatura";

    /// <summary>La ficha del diputado en la web del Congreso: la fuente que se cita de cada uno.</summary>
    private static string CongressProfileUrl(string externalId, int legislatureNumber) =>
        "https://www.congreso.es/es/busqueda-de-diputados?p_p_id=diputadomodule&p_p_lifecycle=0&p_p_state=normal"
        + $"&p_p_mode=view&_diputadomodule_mostrarFicha=true&codParlamentario={externalId}&idLegislatura={Roman(legislatureNumber)}";

    /// <summary>Un título con la forma del de esa ficha en el navegador (comprobado en tres fichas).</summary>
    private static string CongressProfileTitle(string fullName, int legislatureNumber) =>
        $"{fullName} - {Roman(legislatureNumber)} Legislatura - {InstitutionName}";

    /// <summary>
    /// Lee el lote de la carpeta, con el lector de su institución: la que dice «institution» en
    /// <c>lote.json</c>. Devuelve el lote, con sus filas válidas y las rechazadas, o null y los
    /// motivos por los que no se puede leer.
    /// </summary>
    public static async Task<(DeputyBatch? Batch, IReadOnlyList<string> Errors)> ReadAsync(string requestedFolder, DateOnly today)
    {
        if (FindFolder(requestedFolder) is { } folder
            && await ManifestInstitutionAsync(Path.Combine(folder, ManifestName)) == BatchInstitution.Cantabria.Slug)
        {
            return await ReadCantabriaAsync(folder, today);
        }

        return await ReadCongressAsync(requestedFolder, today);
    }

    /// <summary>El texto de «institution» en <c>lote.json</c>, si se puede leer; si no, null.</summary>
    private static async Task<string?> ManifestInstitutionAsync(string path)
    {
        try
        {
            await using var stream = File.OpenRead(path);
            using var document = await JsonDocument.ParseAsync(stream);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("institution", out var value)
                && value.ValueKind == JsonValueKind.String
                    ? value.GetString()
                    : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    /// <summary>Lee un lote del Congreso: <c>lote.json</c> y sus tres ficheros oficiales.</summary>
    private static async Task<(DeputyBatch? Batch, IReadOnlyList<string> Errors)> ReadCongressAsync(string requestedFolder, DateOnly today)
    {
        // La huella se calcula con los mismos bytes que se leen, no volviendo a abrir los ficheros:
        // así describe exactamente lo que se ha clasificado (D-27).
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        if (FindFolder(requestedFolder) is not { } folder)
        {
            return (null, [$"No existe la carpeta «{requestedFolder}», ni desde la carpeta actual ni desde la raíz del repositorio."]);
        }

        var manifestPath = Path.Combine(folder, ManifestName);
        if (!File.Exists(manifestPath))
        {
            return (null, [$"Falta {ManifestName}, que dice de dónde sale cada fichero."]);
        }

        var (manifest, manifestError) = await ReadJsonAsync<BatchManifest>(manifestPath, ManifestName, ManifestOptions, hash);
        if (manifest is null)
        {
            return (null, [manifestError ?? $"{ManifestName} está vacío."]);
        }

        var errors = new List<string>();
        if (manifest.Institution != InstitutionName)
        {
            errors.Add($"{ManifestName}: «institution» tiene que ser «{InstitutionName}», para un lote de ficheros del Congreso, o «{BatchInstitution.Cantabria.Slug}», para uno del directorio del Parlamento de Cantabria.");
        }

        var number = manifest.Legislature?.Number;
        if (number is not (>= 1 and <= 99))
        {
            errors.Add($"{ManifestName}: «legislature.number» tiene que ser el número de la legislatura, de 1 a 99.");
        }

        var startsOn = IsoDate(manifest.Legislature?.StartsOn);
        if (startsOn is null)
        {
            errors.Add($"{ManifestName}: «legislature.startsOn» tiene que ser la fecha de inicio de la legislatura (AAAA-MM-DD).");
        }

        if (!IsCongressUrl(manifest.Legislature?.Source?.Url))
        {
            errors.Add($"{ManifestName}: «legislature.source.url» tiene que ser la dirección https://www.congreso.es/… de donde sale la fecha de inicio.");
        }

        var accessedOn = IsoDate(manifest.AccessedOn);
        if (accessedOn is null || accessedOn > today || accessedOn < startsOn)
        {
            errors.Add($"{ManifestName}: «accessedOn» tiene que ser el día en que se descargaron los ficheros (AAAA-MM-DD), no posterior a hoy ni anterior al inicio de la legislatura.");
        }

        var files = new Dictionary<string, ManifestFile>(StringComparer.Ordinal);
        foreach (var file in manifest.Files ?? [])
        {
            if (file?.Kind is not (ActiveKind or LeftKind or SearchKind))
            {
                errors.Add($"{ManifestName}: cada fichero lleva «kind» «{ActiveKind}», «{LeftKind}» o «{SearchKind}».");
            }
            else if (!files.TryAdd(file.Kind, file))
            {
                errors.Add($"{ManifestName}: hay dos ficheros «{file.Kind}».");
            }
            else if (!IsPlainFileName(file.Path) || !File.Exists(Path.Combine(folder, file.Path)))
            {
                errors.Add($"{ManifestName}: el fichero «{file.Kind}» tiene que estar en la misma carpeta y «path» ser solo su nombre, de hasta {MaxFileNameLength} caracteres.");
            }
            else if (new FileInfo(Path.Combine(folder, file.Path)).Length > MaxFileBytes)
            {
                errors.Add($"{file.Path} pasa de {MaxFileBytes / (1024 * 1024)} MB: no parece un fichero de diputados.");
            }
            else if (!IsCongressUrl(file.Url))
            {
                errors.Add($"{ManifestName}: el fichero «{file.Kind}» necesita su «url» oficial, https://www.congreso.es/….");
            }
            else if (!IsTimestamp(file.LastModified) || !IsTimestamp(file.RetrievedAt))
            {
                errors.Add($"{ManifestName}: «lastModified» y «retrievedAt» del fichero «{file.Kind}», si están, van en ISO 8601 (2026-12-08T04:00:06Z).");
            }
            else if (file.Kind is ActiveKind or LeftKind && file.LastModified is null)
            {
                // El aviso legal del Congreso pide mencionar la fecha de la última actualización
                // de lo que se reutiliza: la web la muestra junto a la fuente de cada dato (D-28).
                errors.Add($"{ManifestName}: el fichero «{file.Kind}» necesita «lastModified», su última actualización (la cabecera Last-Modified de la descarga): la web la muestra junto a lo importado, como pide el aviso legal del Congreso.");
            }
            else if (UpdatedOn(file) > accessedOn)
            {
                errors.Add($"{ManifestName}: «lastModified» del fichero «{file.Kind}» es posterior a «accessedOn», el día en que se descargó.");
            }
        }

        foreach (var kind in new[] { ActiveKind, LeftKind, SearchKind })
        {
            if (!files.ContainsKey(kind))
            {
                errors.Add($"{ManifestName}: falta el fichero «{kind}».");
            }
        }

        if (errors.Count > 0 || number is not { } legislatureNumber || startsOn is not { } legislatureStartsOn
            || accessedOn is not { } accessed)
        {
            return (null, errors);
        }

        var activeFile = files[ActiveKind];
        var leftFile = files[LeftKind];
        var searchFile = files[SearchKind];
        var activeUpdatedOn = UpdatedOn(activeFile)!.Value;
        var leftUpdatedOn = UpdatedOn(leftFile)!.Value;
        var (activeRows, activeError) = await ReadJsonAsync<List<OfficialRow?>>(Path.Combine(folder, activeFile.Path!), activeFile.Path!, OfficialOptions, hash);
        var (leftRows, leftError) = await ReadJsonAsync<List<OfficialRow?>>(Path.Combine(folder, leftFile.Path!), leftFile.Path!, OfficialOptions, hash);
        var (search, searchError) = await ReadJsonAsync<SearchResponse>(Path.Combine(folder, searchFile.Path!), searchFile.Path!, OfficialOptions, hash);
        errors.AddRange(new[] { activeError, leftError, searchError }.OfType<string>());
        if (search is not null && search.Data is null)
        {
            errors.Add($"{searchFile.Path}: no trae la lista «data» del buscador.");
        }

        if (errors.Count > 0 || activeRows is null || leftRows is null || search?.Data is null)
        {
            return (null, errors.Count > 0 ? errors : ["Algún fichero del lote está vacío."]);
        }

        // El buscador, por la clave que comparte con los ficheros: nombre, circunscripción y fecha de alta.
        var searchKeys = new List<(SearchKey Key, SearchRow Row)>();
        var unkeyed = 0;
        foreach (var row in search.Data)
        {
            if (row is not null && Clean(row.Name) is { } name && Clean(row.Constituency) is { } constituency
                && CongressDate(row.RegisteredOn) is { } registeredOn)
            {
                searchKeys.Add((new SearchKey(name, constituency, registeredOn), row));
            }
            else
            {
                unkeyed++;
            }
        }

        var checker = new RowChecker(legislatureNumber, legislatureStartsOn, accessed, searchKeys.ToLookup(k => k.Key, k => k.Row));
        var deputies = new List<BatchDeputy>();
        var rejected = new List<RejectedRow>();
        foreach (var (file, rows, isLeftFile, updatedOn) in new[]
                 {
                     (activeFile, activeRows, false, activeUpdatedOn),
                     (leftFile, leftRows, true, leftUpdatedOn),
                 })
        {
            for (var i = 0; i < rows.Count; i++)
            {
                var origin = $"{file.Path}, fila {i + 1}";
                var problems = new List<string>();
                var deputy = checker.Check(rows[i], origin, isLeftFile, updatedOn, problems, out var shownName);
                if (deputy is null)
                {
                    rejected.Add(new RejectedRow(origin, shownName, problems));
                }
                else
                {
                    deputies.Add(deputy);
                }
            }
        }

        // Dos filas con el mismo codParlamentario serían dos cargos con el mismo identificador, y
        // la base guarda uno por legislatura: no entra ninguna. Con el mismo nombre, lo más
        // probable es una persona que se fue y volvió, con una fila por etapa.
        var repeated = new HashSet<BatchDeputy>();
        foreach (var sameId in deputies.GroupBy(d => d.ExternalId).Where(g => g.Count() > 1))
        {
            var sameName = sameId.Select(d => d.FullName).Distinct(StringComparer.Ordinal).Count() == 1;
            var problem = sameName
                ? $"codParlamentario {sameId.Key}: está en {sameId.Count()} filas con el mismo nombre, como si fueran etapas distintas de la legislatura. El importador guarda un solo cargo por codParlamentario, así que se deja para revisar a mano."
                : $"codParlamentario {sameId.Key}: lo tienen filas del lote con nombres distintos, así que no se sabe cuál es cuál.";
            foreach (var deputy in sameId)
            {
                repeated.Add(deputy);
                rejected.Add(new RejectedRow(deputy.Origin, deputy.FullName, [problem]));
            }
        }

        deputies.RemoveAll(repeated.Contains);

        var batch = new DeputyBatch
        {
            Institution = BatchInstitution.Congress,
            LegislatureNumber = legislatureNumber,
            LegislatureStartsOn = legislatureStartsOn,
            AccessedOn = accessed,
            Files =
            [
                new BatchFile(ActiveKind, activeFile.Path!, activeFile.Url!, activeRows.Count, activeUpdatedOn),
                new BatchFile(LeftKind, leftFile.Path!, leftFile.Url!, leftRows.Count, leftUpdatedOn),
                new BatchFile(SearchKind, searchFile.Path!, searchFile.Url!, search.Data.Count, UpdatedOn(searchFile)),
            ],
            Deputies = deputies,
            Rejected = rejected,
            UnmatchedSearchRows = unkeyed + searchKeys.Count(k => !checker.MatchedKeys.Contains(k.Key)),
            Hash = Convert.ToHexStringLower(hash.GetHashAndReset()),
        };

        return (batch, []);
    }

    /// <summary>
    /// La carpeta del lote. Una ruta relativa se busca desde la carpeta actual y, si no está, desde
    /// la raíz del repositorio (la primera carpeta hacia arriba con <c>.git</c>, que en un worktree
    /// es un archivo): <c>dotnet run --project</c> arranca la API en la carpeta del proyecto, y
    /// quien lo lanza desde la raíz escribe la ruta desde ahí.
    /// </summary>
    internal static string? FindFolder(string folder)
    {
        if (Directory.Exists(folder))
        {
            return folder;
        }

        if (Path.IsPathRooted(folder))
        {
            return null;
        }

        for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
        {
            var git = Path.Combine(dir.FullName, ".git");
            if (Directory.Exists(git) || File.Exists(git))
            {
                var candidate = Path.Combine(dir.FullName, folder);
                return Directory.Exists(candidate) ? candidate : null;
            }
        }

        return null;
    }

    /// <summary>Una fecha como las escribe el Congreso: «17/08/2023». Null si no lo es.</summary>
    private static DateOnly? CongressDate(string? text) =>
        DateOnly.TryParseExact(text?.Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    private static DateOnly? IsoDate(string? text) =>
        DateOnly.TryParseExact(text?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    /// <summary>Un instante ISO 8601 con zona («2026-12-08T04:00:06Z»), o nada.</summary>
    private static bool IsTimestamp(string? text) => text is null || Timestamp(text) is not null;

    private static DateTimeOffset? Timestamp(string? text) =>
        DateTimeOffset.TryParseExact(
            text, ["yyyy-MM-dd'T'HH:mm:ssK", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK"], CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var instant)
            ? instant
            : null;

    /// <summary>
    /// El día de la España peninsular en que se actualizó el fichero por última vez (su
    /// «lastModified»), o null si no consta o no es un instante.
    /// </summary>
    private static DateOnly? UpdatedOn(ManifestFile file) =>
        Timestamp(file.LastModified) is { } instant ? Dates.MadridDate(instant.UtcDateTime) : null;

    /// <summary>Una fecha en los mensajes, como la escribe el Congreso.</summary>
    internal static string Show(DateOnly date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>Un texto sin espacios a los lados y en la forma Unicode de lo guardado. Null si está vacío.</summary>
    private static string? Clean(string? text) =>
        text?.Trim() is { Length: > 0 } trimmed ? trimmed.Normalize(NormalizationForm.FormC) : null;

    private static bool IsPlainFileName([NotNullWhen(true)] string? path) =>
        !string.IsNullOrWhiteSpace(path)
        && path.Length <= MaxFileNameLength
        && path == Path.GetFileName(path)
        && path is not ("." or "..")
        && path.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;

    private static bool IsCongressUrl([NotNullWhen(true)] string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.Host == "www.congreso.es"
        && uri.UserInfo.Length == 0;

    private static string Roman(int number)
    {
        string[] tens = ["", "X", "XX", "XXX", "XL", "L", "LX", "LXX", "LXXX", "XC"];
        string[] units = ["", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX"];
        return tens[number / 10] + units[number % 10];
    }

    /// <summary>
    /// Lee un fichero JSON una sola vez y añade sus bytes a <paramref name="hash"/>, la huella del
    /// lote, en el orden en que se leen: <c>lote.json</c> y los tres ficheros.
    /// </summary>
    private static async Task<(T? Value, string? Error)> ReadJsonAsync<T>(
        string path, string name, JsonSerializerOptions options, IncrementalHash hash)
        where T : class
    {
        try
        {
            var bytes = await File.ReadAllBytesAsync(path);
            hash.AppendData(bytes);
            using var stream = new MemoryStream(bytes, writable: false);
            var value = await JsonSerializer.DeserializeAsync<T>(stream, options);
            return value is null ? (null, $"{name} está vacío.") : (value, null);
        }
        catch (JsonException exception)
        {
            return (null, $"{name} no tiene el formato esperado: {exception.Message}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return (null, $"{name} no se puede abrir: {exception.Message}");
        }
    }

    /// <summary>Lo que comparten una fila de los ficheros y una del buscador.</summary>
    private readonly record struct SearchKey(string Name, string Constituency, DateOnly RegisteredOn);

    /// <summary>Comprueba las filas de los ficheros, una a una, contra el buscador.</summary>
    private sealed class RowChecker(
        int legislatureNumber, DateOnly legislatureStartsOn, DateOnly accessedOn, ILookup<SearchKey, SearchRow> search)
    {
        /// <summary>Las claves del buscador que ha usado alguna fila.</summary>
        public HashSet<SearchKey> MatchedKeys { get; } = [];

        /// <summary>
        /// El diputado de la fila, o null si tiene algún problema: entonces quedan todos en
        /// <paramref name="problems"/>. <paramref name="shownName"/> es su NOMBRE, si se pudo leer.
        /// <paramref name="fileUpdatedOn"/> es la última actualización de su fichero.
        /// </summary>
        public BatchDeputy? Check(
            OfficialRow? row, string origin, bool isLeftFile, DateOnly fileUpdatedOn, List<string> problems, out string? shownName)
        {
            shownName = null;
            if (row is null)
            {
                problems.Add("la fila está vacía.");
                return null;
            }

            var name = Text(problems, "NOMBRE", row.Name, MaxNameLength, required: true);
            shownName = name;
            string? fullName = null;
            if (name?.Split(',') is [var surnames, var givenName]
                && surnames.Trim().Length > 0
                && givenName.Trim().Length > 0)
            {
                fullName = $"{givenName.Trim()} {surnames.Trim()}";
            }
            else if (name is not null)
            {
                problems.Add("NOMBRE: no tiene la forma «Apellidos, Nombre».");
            }

            var constituency = Text(problems, "CIRCUNSCRIPCION", row.Constituency, MaxConstituencyLength, required: true);
            var electoralList = Text(problems, "FORMACIONELECTORAL", row.ElectoralList, MaxElectoralListLength, required: false);
            var fullStatusOn = Date(problems, "FECHACONDICIONPLENA", row.FullStatusOn, required: true);
            var registeredOn = Date(problems, "FECHAALTA", row.RegisteredOn, required: true);

            // Quien está en activo no tiene baja, y su grupo es el de ahora; quien causó baja tiene
            // las dos fechas, o su cargo y su grupo quedarían abiertos.
            DateOnly? leftOn = null;
            if (isLeftFile)
            {
                leftOn = Date(problems, "FECHABAJA", row.LeftOn, required: true);
            }
            else if (!string.IsNullOrWhiteSpace(row.LeftOn))
            {
                problems.Add("FECHABAJA: el fichero de diputados en activo no puede traer fecha de baja.");
            }

            var group = Text(problems, "GRUPOPARLAMENTARIO", row.Group, MaxGroupLength, required: false);
            var groupStartsOn = Date(problems, "FECHAALTAENGRUPOPARLAMENTARIO", row.GroupStartsOn, required: group is not null);
            DateOnly? groupEndsOn = null;
            if (isLeftFile)
            {
                groupEndsOn = Date(problems, "FECHABAJAENGRUPOPARLAMENTARIO", row.GroupEndsOn, required: group is not null);
            }
            else if (!string.IsNullOrWhiteSpace(row.GroupEndsOn))
            {
                problems.Add("FECHABAJAENGRUPOPARLAMENTARIO: el fichero de diputados en activo no puede traer fecha de baja en el grupo.");
            }

            if (string.IsNullOrWhiteSpace(row.Group)
                && (!string.IsNullOrWhiteSpace(row.GroupStartsOn) || !string.IsNullOrWhiteSpace(row.GroupEndsOn)))
            {
                problems.Add("GRUPOPARLAMENTARIO: falta, y la fila trae fechas de grupo.");
            }

            CheckOrder(problems, fullStatusOn, registeredOn, leftOn, groupStartsOn, groupEndsOn);

            // Sin el buscador no hay identificador, y no se empareja solo por el nombre (D-26). La
            // fila del buscador cuenta como usada aunque esta tenga otros problemas: así el aviso de
            // filas del buscador sin pareja no la incluye.
            SearchRow? match = null;
            if (name is not null && constituency is not null && registeredOn is { } registered)
            {
                var key = new SearchKey(name, constituency, registered);
                MatchedKeys.Add(key);
                var matches = search[key].ToList();
                if (matches.Count == 1)
                {
                    match = matches[0];
                }
                else
                {
                    problems.Add(matches.Count == 0
                        ? "no está en el listado del buscador con el mismo NOMBRE, CIRCUNSCRIPCION y FECHAALTA, así que no tiene codParlamentario."
                        : $"casa con {matches.Count} filas del buscador, así que no se sabe cuál es su codParlamentario.");
                }
            }

            if (problems.Count > 0 || match is null || fullName is null || constituency is null || fullStatusOn is not { } startsOn)
            {
                return null;
            }

            if (match.LegislatureNumber != legislatureNumber)
            {
                problems.Add($"el buscador la da en la legislatura {match.LegislatureNumber}, no en la {legislatureNumber}.");
            }

            if (match.Id is not > 0)
            {
                problems.Add("el buscador no le da codParlamentario.");
            }

            if (match.Gender is not (1 or 2))
            {
                problems.Add("el buscador no dice si es diputado o diputada (genero 1 o 2), que hace falta para nombrar el cargo.");
            }

            // Los ficheros y el buscador tienen que decir lo mismo: si no, alguno es de otro día.
            if (Clean(match.Group) != group)
            {
                problems.Add($"GRUPOPARLAMENTARIO: el buscador dice «{Clean(match.Group)}».");
            }

            if (Clean(match.ElectoralList) != electoralList)
            {
                problems.Add($"FORMACIONELECTORAL: el buscador dice «{Clean(match.ElectoralList)}».");
            }

            if (CongressDate(match.LeftOn) != leftOn)
            {
                problems.Add($"FECHABAJA: el buscador dice «{Clean(match.LeftOn)}».");
            }

            if (problems.Count > 0 || match.Id is not { } id)
            {
                return null;
            }

            var externalId = id.ToString(CultureInfo.InvariantCulture);
            return new BatchDeputy(
                origin,
                externalId,
                fullName,
                $"{(match.Gender == 2 ? "Diputada" : "Diputado")} por {constituency}",
                electoralList,
                startsOn,
                leftOn,
                group,
                groupStartsOn,
                groupEndsOn,
                CongressProfileUrl(externalId, legislatureNumber),
                CongressProfileTitle(fullName, legislatureNumber),
                fileUpdatedOn,
                null);
        }

        private void CheckOrder(
            List<string> problems, DateOnly? fullStatusOn, DateOnly? registeredOn, DateOnly? leftOn,
            DateOnly? groupStartsOn, DateOnly? groupEndsOn)
        {
            var dates = new[]
            {
                ("FECHACONDICIONPLENA", fullStatusOn),
                ("FECHAALTA", registeredOn),
                ("FECHABAJA", leftOn),
                ("FECHAALTAENGRUPOPARLAMENTARIO", groupStartsOn),
                ("FECHABAJAENGRUPOPARLAMENTARIO", groupEndsOn),
            };
            foreach (var (column, date) in dates)
            {
                if (date is { } value && value > accessedOn)
                {
                    problems.Add($"{column}: el {Show(value)} es posterior a la consulta del lote ({Show(accessedOn)}).");
                }
            }

            if (fullStatusOn < legislatureStartsOn)
            {
                problems.Add($"FECHACONDICIONPLENA: es anterior al inicio de la legislatura ({Show(legislatureStartsOn)}).");
            }

            if (leftOn < fullStatusOn)
            {
                problems.Add("FECHABAJA: es anterior a FECHACONDICIONPLENA.");
            }

            if (groupStartsOn < fullStatusOn)
            {
                problems.Add("FECHAALTAENGRUPOPARLAMENTARIO: es anterior a FECHACONDICIONPLENA.");
            }

            if (groupEndsOn < groupStartsOn)
            {
                problems.Add("FECHABAJAENGRUPOPARLAMENTARIO: es anterior a FECHAALTAENGRUPOPARLAMENTARIO.");
            }

            if (groupEndsOn > leftOn)
            {
                problems.Add("FECHABAJAENGRUPOPARLAMENTARIO: es posterior a FECHABAJA.");
            }
        }

        /// <summary>
        /// Un texto de una línea, sin espacios a los lados. Null si está vacío (con un problema si es
        /// obligatorio) o si no vale.
        /// </summary>
        private static string? Text(List<string> problems, string column, string? value, int maxLength, bool required)
        {
            var text = value?.Trim();
            if (string.IsNullOrEmpty(text))
            {
                if (required)
                {
                    problems.Add($"{column}: falta.");
                }

                return null;
            }

            if (Texts.HasHiddenCharacters(text))
            {
                problems.Add($"{column}: lleva saltos de línea, tabuladores o caracteres invisibles.");
                return null;
            }

            text = text.Normalize(NormalizationForm.FormC);
            if (text.Length > maxLength)
            {
                problems.Add($"{column}: pasa de {maxLength} caracteres.");
                return null;
            }

            return text;
        }

        private static DateOnly? Date(List<string> problems, string column, string? value, bool required)
        {
            var text = Text(problems, column, value, maxLength: 10, required);
            if (text is null)
            {
                return null;
            }

            if (CongressDate(text) is not { } date || date.Year < 1900)
            {
                problems.Add($"{column}: «{text}» no es una fecha DD/MM/AAAA.");
                return null;
            }

            return date;
        }
    }

    /// <summary>Lo que dice <c>lote.json</c>. Lo escribe quien prepara el lote, no el Congreso.</summary>
    private sealed class BatchManifest
    {
        public string? Institution { get; init; }

        public ManifestLegislature? Legislature { get; init; }

        public string? AccessedOn { get; init; }

        public List<ManifestFile?>? Files { get; init; }

        /// <summary>Lo que haga falta saber del lote: por ejemplo, cómo se sacó una muestra.</summary>
        public string? Note { get; init; }
    }

    private sealed class ManifestLegislature
    {
        public int? Number { get; init; }

        public string? StartsOn { get; init; }

        public ManifestReference? Source { get; init; }
    }

    private sealed class ManifestReference
    {
        public string? Url { get; init; }

        public string? Note { get; init; }
    }

    private sealed class ManifestFile
    {
        public string? Kind { get; init; }

        public string? Path { get; init; }

        public string? Url { get; init; }

        /// <summary>Para el buscador, que se consulta con un formulario: el método y el cuerpo.</summary>
        public string? Method { get; init; }

        public string? Body { get; init; }

        /// <summary>
        /// La fecha de la última actualización del fichero (Last-Modified). Obligatoria en los de
        /// diputados: pasa a la fuente de cada ficha (D-28).
        /// </summary>
        public string? LastModified { get; init; }

        /// <summary>Cuándo se descargó (la cabecera Date de la respuesta).</summary>
        public string? RetrievedAt { get; init; }

        public string? Note { get; init; }
    }

    /// <summary>Una fila de DiputadosActivos o DiputadosDeBaja. Se ignoran las demás columnas, como BIOGRAFIA.</summary>
    private sealed class OfficialRow
    {
        [JsonPropertyName("NOMBRE")]
        public string? Name { get; init; }

        [JsonPropertyName("CIRCUNSCRIPCION")]
        public string? Constituency { get; init; }

        [JsonPropertyName("FORMACIONELECTORAL")]
        public string? ElectoralList { get; init; }

        [JsonPropertyName("FECHACONDICIONPLENA")]
        public string? FullStatusOn { get; init; }

        [JsonPropertyName("FECHAALTA")]
        public string? RegisteredOn { get; init; }

        [JsonPropertyName("FECHABAJA")]
        public string? LeftOn { get; init; }

        [JsonPropertyName("GRUPOPARLAMENTARIO")]
        public string? Group { get; init; }

        [JsonPropertyName("FECHAALTAENGRUPOPARLAMENTARIO")]
        public string? GroupStartsOn { get; init; }

        [JsonPropertyName("FECHABAJAENGRUPOPARLAMENTARIO")]
        public string? GroupEndsOn { get; init; }
    }

    /// <summary>La respuesta del buscador de diputados: <c>{"data": [...]}</c>.</summary>
    private sealed class SearchResponse
    {
        [JsonPropertyName("data")]
        public List<SearchRow?>? Data { get; init; }
    }

    /// <summary>Una fila del buscador. Se ignoran las demás columnas.</summary>
    private sealed class SearchRow
    {
        [JsonPropertyName("apellidosNombre")]
        public string? Name { get; init; }

        [JsonPropertyName("nombreCircunscripcion")]
        public string? Constituency { get; init; }

        [JsonPropertyName("fchAlta")]
        public string? RegisteredOn { get; init; }

        [JsonPropertyName("fchBaja")]
        public string? LeftOn { get; init; }

        [JsonPropertyName("grupo")]
        public string? Group { get; init; }

        [JsonPropertyName("formacion")]
        public string? ElectoralList { get; init; }

        /// <summary>1, hombre; 2, mujer.</summary>
        [JsonPropertyName("genero")]
        public int? Gender { get; init; }

        [JsonPropertyName("idLegislatura")]
        public int? LegislatureNumber { get; init; }

        /// <summary>El identificador del diputado en la legislatura (codParlamentario).</summary>
        [JsonPropertyName("codParlamentario")]
        public int? Id { get; init; }
    }
}

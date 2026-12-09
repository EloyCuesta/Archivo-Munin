using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using ArchivoMunin.Api.Public;

namespace ArchivoMunin.Api.Import;

/// <summary>Un municipio leído de la relación del INE, ya comprobado.</summary>
internal sealed record IneMunicipality(int Row, string IneCode, string Name, string Slug);

/// <summary>Una fila de la provincia que no se puede importar, con sus problemas.</summary>
internal sealed record RejectedMunicipalityRow(int Row, string? IneCode, string? Name, IReadOnlyList<string> Problems);

/// <summary>
/// Un lote del catálogo de municipios (MUN01, D-29): la relación oficial del INE, sin alterar, y
/// <c>lote.json</c>, que dice de dónde sale, de qué fecha es, qué provincia se lee y cuántos
/// municipios debe tener. Se lee el <c>.xlsx</c> con la biblioteca estándar (es un zip con XML),
/// sin dependencias. Una sola fila mal formada para el lote entero: el catálogo entra completo o no
/// entra.
/// </summary>
internal sealed partial class IneMunicipalityBatch
{
    public const string ManifestName = "lote.json";

    private const string OfficialHost = "https://www.ine.es/";
    private const long MaxFileBytes = 20 * 1024 * 1024;
    public const int MaxNameLength = 200;

    // La cabecera de la relación, en las columnas A a E.
    private static readonly string[] Header = ["CODAUTO", "CPRO", "CMUN", "DC", "NOMBRE"];

    private static readonly JsonSerializerOptions ManifestOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,

        // Un campo mal escrito para el lote en lugar de quedarse sin leer, como en el del Congreso.
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace Relationships = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PackageRelationships = "http://schemas.openxmlformats.org/package/2006/relationships";

    [GeneratedRegex("^[0-9]{2}$")]
    private static partial Regex TwoDigits();

    [GeneratedRegex("^[0-9]{3}$")]
    private static partial Regex ThreeDigits();

    [GeneratedRegex("^[0-9]$")]
    private static partial Regex OneDigit();

    [GeneratedRegex("^[A-Z]+")]
    private static partial Regex ColumnLetters();

    // El artículo que el INE pospone: «Astillero, El», «Corrales de Buelna, Los».
    [GeneratedRegex("^(?<name>.+), (?<article>El|La|Los|Las)$")]
    private static partial Regex PostponedArticle();

    public required string Title { get; init; }
    public required string Publisher { get; init; }
    public required string FileUrl { get; init; }
    public required string FileName { get; init; }
    public required int ReferenceYear { get; init; }
    public required DateOnly PublishedOn { get; init; }
    public required DateOnly AccessedOn { get; init; }
    public required DateOnly LastUpdatedOn { get; init; }
    public required string Province { get; init; }
    public required int ExpectedCount { get; init; }

    /// <summary>SHA-256 del fichero del INE, en hexadecimal, comprobado contra <c>lote.json</c>.</summary>
    public required string FileHash { get; init; }

    public required IReadOnlyList<IneMunicipality> Municipalities { get; init; }

    /// <summary>
    /// Lee y comprueba el lote de la carpeta. Devuelve el lote, o null, los motivos generales y las
    /// filas rechazadas.
    /// </summary>
    public static async Task<(IneMunicipalityBatch? Batch, IReadOnlyList<string> Errors, IReadOnlyList<RejectedMunicipalityRow> Rejected)>
        ReadAsync(string requestedFolder, DateOnly today)
    {
        var errors = new List<string>();
        var folder = CongressBatch.FindFolder(requestedFolder);
        if (folder is null)
        {
            return (null, [$"No existe la carpeta «{requestedFolder}»."], []);
        }

        Manifest? manifest;
        try
        {
            await using var stream = File.OpenRead(Path.Combine(folder, ManifestName));
            manifest = await JsonSerializer.DeserializeAsync<Manifest>(stream, ManifestOptions);
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            return (null, [$"{ManifestName}: no se puede leer ({exception.Message})."], []);
        }

        if (manifest?.File is not { } file)
        {
            return (null, [$"{ManifestName}: falta «file»."], []);
        }

        // Lo que tiene que decir lote.json, antes de abrir el fichero.
        Require(errors, manifest.Publisher, "publisher");
        Require(errors, manifest.Title, "title");
        Require(errors, file.Path, "file.path");
        Require(errors, file.Sha256, "file.sha256");
        var referenceDate = Date(errors, manifest.ReferenceDate, "referenceDate");
        var publishedOn = Date(errors, manifest.PublishedOn, "publishedOn");
        var accessedOn = Date(errors, manifest.AccessedOn, "accessedOn");
        DateTimeOffset? lastModified = DateTimeOffset.TryParse(file.LastModified, out var instant) && file.LastModified!.EndsWith('Z')
            ? instant
            : null;
        if (lastModified is null)
        {
            errors.Add($"{ManifestName}: «file.lastModified» es la cabecera Last-Modified de la descarga, en ISO 8601 y UTC (2026-03-13T06:35:43Z).");
        }

        if (file.Url is null || !file.Url.StartsWith(OfficialHost, StringComparison.Ordinal))
        {
            errors.Add($"{ManifestName}: «file.url» tiene que ser la del fichero en {OfficialHost}.");
        }

        if (manifest.Province is null || !TwoDigits().IsMatch(manifest.Province))
        {
            errors.Add($"{ManifestName}: «province» es el código de dos cifras de la provincia, como texto («39»).");
        }

        if (manifest.AutonomousCommunity is null || !TwoDigits().IsMatch(manifest.AutonomousCommunity))
        {
            errors.Add($"{ManifestName}: «autonomousCommunity» es el código de dos cifras de la comunidad, como texto («06»).");
        }

        if (manifest.ExpectedCount is not > 0)
        {
            errors.Add($"{ManifestName}: «expectedCount» es el número de municipios que da el INE para la provincia.");
        }

        if (referenceDate is { } reference && (reference.Month, reference.Day) != (1, 1))
        {
            errors.Add($"{ManifestName}: «referenceDate» es el 1 de enero del año de la relación.");
        }

        if (accessedOn is { } accessed)
        {
            if (accessed > today)
            {
                errors.Add($"{ManifestName}: «accessedOn» es posterior a hoy.");
            }

            if (publishedOn > accessed || referenceDate > publishedOn)
            {
                errors.Add($"{ManifestName}: las fechas no cuadran: la referencia, la publicación y la consulta van en ese orden.");
            }

            if (lastModified is { } modified && Dates.MadridDate(modified.UtcDateTime) > accessed)
            {
                errors.Add($"{ManifestName}: «file.lastModified» es posterior a «accessedOn», el día en que se descargó.");
            }
        }

        if (errors.Count > 0)
        {
            return (null, errors, []);
        }

        // El fichero: el mismo que describe lote.json, byte a byte.
        var path = Path.Combine(folder, Path.GetFileName(file.Path!));
        byte[] bytes;
        try
        {
            if (new FileInfo(path).Length > MaxFileBytes)
            {
                return (null, [$"{file.Path}: pasa de {MaxFileBytes / 1024 / 1024} MB."], []);
            }

            bytes = await File.ReadAllBytesAsync(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return (null, [$"{file.Path}: no se puede leer ({exception.Message})."], []);
        }

        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        if (!string.Equals(hash, file.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            return (null, [$"{file.Path}: su SHA-256 es {hash}, no el de {ManifestName}. No es el fichero que se describe."], []);
        }

        List<SheetRow> rows;
        try
        {
            rows = ReadFirstSheet(bytes);
        }
        catch (Exception exception) when (exception is InvalidDataException or XmlException or FormatException or KeyNotFoundException)
        {
            return (null, [$"{file.Path}: no es una hoja de cálculo que se pueda leer ({exception.Message})."], []);
        }

        var year = referenceDate!.Value.Year;
        var title = rows.Count > 0 ? rows[0].Text("A") : null;
        if (title is null || !title.EndsWith($"a 1 de enero de {year}", StringComparison.Ordinal))
        {
            errors.Add($"{file.Path}: el título de la hoja («{title}») no es el de la relación a 1 de enero de {year}.");
        }

        var headerIndex = rows.FindIndex(r => Header.Select((h, i) => r.Text(((char)('A' + i)).ToString()) == h).All(x => x));
        if (headerIndex < 0)
        {
            errors.Add($"{file.Path}: no está la cabecera {string.Join(", ", Header)} en las columnas A a E.");
        }

        if (errors.Count > 0)
        {
            return (null, errors, []);
        }

        var (municipalities, rejected) = CheckRows(rows.Skip(headerIndex + 1), manifest.Province!, manifest.AutonomousCommunity!);

        if (rejected.Count > 0)
        {
            errors.Add($"{file.Path}: {rejected.Count} fila(s) de la provincia {manifest.Province} mal formada(s). No se importa nada.");
        }
        else if (municipalities.Count != manifest.ExpectedCount)
        {
            errors.Add($"{file.Path}: hay {municipalities.Count} municipios de la provincia {manifest.Province}, y {ManifestName} espera {manifest.ExpectedCount}.");
        }

        foreach (var clash in municipalities.GroupBy(m => m.Slug).Where(g => g.Count() > 1))
        {
            errors.Add($"Dos municipios darían el mismo enlace «{clash.Key}»: {string.Join(", ", clash.Select(m => m.IneCode))}.");
        }

        if (errors.Count > 0)
        {
            return (null, errors, rejected);
        }

        return (new IneMunicipalityBatch
        {
            Title = manifest.Title!,
            Publisher = manifest.Publisher!,
            FileUrl = file.Url!,
            FileName = file.Path!,
            ReferenceYear = year,
            PublishedOn = publishedOn!.Value,
            AccessedOn = accessedOn!.Value,
            LastUpdatedOn = Dates.MadridDate(lastModified!.Value.UtcDateTime),
            Province = manifest.Province!,
            ExpectedCount = manifest.ExpectedCount!.Value,
            FileHash = hash,
            Municipalities = municipalities,
        }, [], []);
    }

    /// <summary>Comprueba las filas de la provincia; las demás se saltan.</summary>
    private static (List<IneMunicipality> Valid, List<RejectedMunicipalityRow> Rejected) CheckRows(
        IEnumerable<SheetRow> rows, string province, string community)
    {
        var valid = new List<IneMunicipality>();
        var rejected = new List<RejectedMunicipalityRow>();
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var row in rows)
        {
            // La provincia se reconoce por CPRO, también si se guardó como número: así esa fila se
            // rechaza en lugar de desaparecer.
            if (row.Cell("B")?.Value != province)
            {
                continue;
            }

            var problems = new List<string>();
            var codauto = TextCell(row, "A", "CODAUTO", problems);
            var cpro = TextCell(row, "B", "CPRO", problems);
            var cmun = TextCell(row, "C", "CMUN", problems);
            var dc = TextCell(row, "D", "DC", problems);
            var name = TextCell(row, "E", "NOMBRE", problems);

            if (codauto is not null && codauto != community)
            {
                problems.Add($"CODAUTO es «{codauto}», no la comunidad de la provincia ({community}).");
            }

            if (cmun is not null && !ThreeDigits().IsMatch(cmun))
            {
                problems.Add($"CMUN «{cmun}» no son tres cifras.");
                cmun = null;
            }

            if (dc is not null && !OneDigit().IsMatch(dc))
            {
                problems.Add($"DC «{dc}» no es una cifra.");
                dc = null;
            }

            var code = cpro is not null && cmun is not null ? cpro + cmun : null;
            if (code is not null && dc is not null && CheckDigit(code) != dc[0])
            {
                problems.Add($"DC «{dc}» no es el dígito de control de {code} ({CheckDigit(code)}).");
            }

            if (name is not null)
            {
                if (name.Length == 0 || name != name.Trim())
                {
                    problems.Add("NOMBRE está vacío o tiene espacios al principio o al final.");
                }
                else if (name.Length > MaxNameLength)
                {
                    problems.Add($"NOMBRE pasa de {MaxNameLength} caracteres.");
                }
                else if (Texts.HasHiddenCharacters(name))
                {
                    problems.Add("NOMBRE lleva saltos de línea, tabuladores o caracteres invisibles.");
                }
                else if (Slugs.FromName(SlugBase(name)).Length == 0)
                {
                    problems.Add("NOMBRE no tiene letras ni cifras para el enlace.");
                }
            }

            if (code is not null && seen.TryGetValue(code, out var first))
            {
                problems.Add($"El código {code} ya está en la fila {first}.");
            }

            if (problems.Count > 0)
            {
                rejected.Add(new RejectedMunicipalityRow(row.Number, code, name, problems));
                continue;
            }

            seen[code!] = row.Number;
            valid.Add(new IneMunicipality(row.Number, code!, name!, Slugs.FromName(SlugBase(name!))));
        }

        return (valid, rejected);
    }

    /// <summary>
    /// El texto de una celda que tiene que estar guardada como texto: un código guardado como
    /// número pierde los ceros a la izquierda («001» pasa a 1).
    /// </summary>
    private static string? TextCell(SheetRow row, string column, string header, List<string> problems)
    {
        var cell = row.Cell(column);
        if (cell?.Value is null)
        {
            problems.Add($"Falta {header}.");
            return null;
        }

        if (!cell.IsText)
        {
            problems.Add($"{header} se guardó como número («{cell.Value}»), no como texto.");
            return null;
        }

        return cell.Value;
    }

    /// <summary>
    /// El dígito de control del INE para un código de cinco cifras. Pesos por posición tomados de
    /// la tabla del INE y comprobados con las 8.132 filas de la relación a 1 de enero de 2026.
    /// </summary>
    public static char CheckDigit(string code)
    {
        int[][] table =
        [
            [0, 1, 2, 3, 4, 5, 6, 7, 8, 9],
            [0, 3, 8, 2, 7, 4, 1, 5, 9, 6],
            [0, 2, 4, 6, 8, 1, 3, 5, 7, 9],
        ];
        var sum = 0;
        for (var i = 0; i < code.Length; i++)
        {
            sum += table[2 - (i % 3)][code[i] - '0'];
        }

        return (char)('0' + ((10 - (sum % 10)) % 10));
    }

    /// <summary>
    /// El nombre del que sale el enlace: con el artículo delante, como se dice y se busca
    /// («Astillero, El» da «el-astillero»). La denominación oficial se guarda tal cual (D-29).
    /// </summary>
    public static string SlugBase(string name) =>
        PostponedArticle().Match(name) is { Success: true } match
            ? $"{match.Groups["article"].Value} {match.Groups["name"].Value}"
            : name;

    // ---- Lectura del .xlsx -------------------------------------------------------------------

    private sealed record SheetCell(string? Value, bool IsText);

    private sealed record SheetRow(int Number, IReadOnlyDictionary<string, SheetCell> Cells)
    {
        public SheetCell? Cell(string column) => Cells.GetValueOrDefault(column);

        public string? Text(string column) => Cell(column) is { IsText: true, Value: var value } ? value : null;
    }

    /// <summary>Las filas de la primera hoja del libro, con el número de fila de Excel.</summary>
    private static List<SheetRow> ReadFirstSheet(byte[] bytes)
    {
        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);

        var workbook = Load(zip, "xl/workbook.xml");
        var sheetId = (string?)workbook.Descendants(Main + "sheet").First().Attribute(Relationships + "id")
            ?? throw new FormatException("el libro no tiene hojas");
        var target = (string?)Load(zip, "xl/_rels/workbook.xml.rels")
            .Descendants(PackageRelationships + "Relationship")
            .First(r => (string?)r.Attribute("Id") == sheetId)
            .Attribute("Target") ?? throw new FormatException("la hoja no tiene destino");
        var sheetPath = target.StartsWith('/') ? target.TrimStart('/') : "xl/" + target;

        var shared = zip.GetEntry("xl/sharedStrings.xml") is null
            ? []
            : Load(zip, "xl/sharedStrings.xml").Root!.Elements(Main + "si")
                .Select(si => string.Concat(si.Descendants(Main + "t").Select(t => t.Value)))
                .ToList();

        var rows = new List<SheetRow>();
        foreach (var row in Load(zip, sheetPath).Descendants(Main + "row"))
        {
            var cells = new Dictionary<string, SheetCell>(StringComparer.Ordinal);
            foreach (var cell in row.Elements(Main + "c"))
            {
                var column = ColumnLetters().Match((string?)cell.Attribute("r") ?? "").Value;
                var type = (string?)cell.Attribute("t");
                var raw = (string?)cell.Element(Main + "v");
                cells[column] = type switch
                {
                    "s" when raw is not null => new SheetCell(shared[int.Parse(raw)], true),
                    "inlineStr" => new SheetCell(string.Concat(cell.Descendants(Main + "t").Select(t => t.Value)), true),
                    "str" => new SheetCell(raw, true),
                    _ => new SheetCell(raw, false),
                };
            }

            rows.Add(new SheetRow((int?)row.Attribute("r") ?? rows.Count + 1, cells));
        }

        return rows;
    }

    private static XDocument Load(ZipArchive zip, string path)
    {
        var entry = zip.GetEntry(path) ?? throw new FormatException($"falta {path}");
        using var stream = entry.Open();
        return XDocument.Load(stream);
    }

    // ---- lote.json ---------------------------------------------------------------------------

    private static void Require(List<string> errors, string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"{ManifestName}: falta «{field}».");
        }
    }

    private static DateOnly? Date(List<string> errors, string? value, string field)
    {
        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", out var date))
        {
            return date;
        }

        errors.Add($"{ManifestName}: «{field}» es una fecha AAAA-MM-DD.");
        return null;
    }

    private sealed class Manifest
    {
        public string? Publisher { get; init; }
        public string? Title { get; init; }
        public string? ReferenceDate { get; init; }
        public string? PublishedOn { get; init; }
        public string? AccessedOn { get; init; }
        public string? Province { get; init; }
        public string? AutonomousCommunity { get; init; }
        public int? ExpectedCount { get; init; }
        public CountSource? CountSource { get; init; }
        public ManifestFile? File { get; init; }
        public string? Note { get; init; }
    }

    private sealed class CountSource
    {
        public string? Url { get; init; }
        public string? Note { get; init; }
    }

    private sealed class ManifestFile
    {
        public string? Path { get; init; }
        public string? Url { get; init; }
        public string? ListedAt { get; init; }
        public string? LastModified { get; init; }
        public string? Sha256 { get; init; }
    }
}

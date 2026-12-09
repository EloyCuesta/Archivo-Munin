using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace ArchivoMunin.Api.Import;

/// <summary>
/// El lote del directorio de una legislatura del Parlamento de Cantabria (D-34). La web solo da
/// HTML, así que el lote es una relación revisable: <c>lote.json</c>, con la dirección del
/// directorio, cuántas páginas y filas tiene, el día de la consulta y el de las elecciones, y un
/// fichero de texto separado por tabuladores con una fila por entrada del directorio: el enlace de
/// su ficha, la página, el nombre como lo escribe, el cargo, el alta en el Pleno si la ficha la da
/// y dónde lo dice. Cómo se saca y qué cubre está en el <c>LEEME.md</c> de cada lote.
/// </summary>
internal sealed partial class DeputyBatch
{
    /// <summary>El tipo del fichero de un lote de Cantabria en la lista de ficheros.</summary>
    public const string DirectoryKind = "directorio";

    /// <summary>Las fichas de las personas: el enlace de cada una sigue a esta dirección.</summary>
    private const string CantabriaProfileBase = "https://parlamento-cantabria.es/informacion-general/composicion/";

    private const string CantabriaHost = "parlamento-cantabria.es";

    private static readonly string[] CantabriaColumns = ["perfil", "pagina", "nombre_directorio", "cargo", "alta_pleno", "referencia"];

    // Las longitudes de las columnas donde acaba cada dato: el identificador del cargo (40) y su
    // referencia (200).
    private const int MaxProfileLength = 40;
    private const int MaxReferenceLength = 200;

    /// <summary>Lee un lote de Cantabria de una carpeta que existe.</summary>
    private static async Task<(DeputyBatch? Batch, IReadOnlyList<string> Errors)> ReadCantabriaAsync(string folder, DateOnly today)
    {
        // Como en el Congreso, la huella sale de los mismos bytes que se leen (D-27).
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var (manifest, manifestError) = await ReadJsonAsync<CantabriaManifest>(Path.Combine(folder, ManifestName), ManifestName, ManifestOptions, hash);
        if (manifest is null)
        {
            return (null, [manifestError ?? $"{ManifestName} está vacío."]);
        }

        var errors = new List<string>();
        var number = manifest.Legislature?.Number;
        if (number is not (>= 1 and <= 99))
        {
            errors.Add($"{ManifestName}: «legislature.number» tiene que ser el número de la legislatura, de 1 a 99.");
        }

        var startsOn = IsoDate(manifest.Legislature?.StartsOn);
        if (startsOn is null)
        {
            errors.Add($"{ManifestName}: «legislature.startsOn» tiene que ser la fecha de inicio de la legislatura (AAAA-MM-DD), la registrada con su fuente.");
        }

        var electionOn = IsoDate(manifest.Legislature?.ElectionOn);
        if (electionOn is null || electionOn > startsOn)
        {
            errors.Add($"{ManifestName}: «legislature.electionOn» tiene que ser el día de las elecciones (AAAA-MM-DD), no posterior al inicio.");
        }

        var accessedOn = IsoDate(manifest.AccessedOn);
        if (accessedOn is null || accessedOn > today || accessedOn < startsOn)
        {
            errors.Add($"{ManifestName}: «accessedOn» tiene que ser el día de la consulta (AAAA-MM-DD), no posterior a hoy ni anterior al inicio de la legislatura.");
        }

        var directory = manifest.Directory;
        if (!IsCantabriaUrl(directory?.Url))
        {
            errors.Add($"{ManifestName}: «directory.url» tiene que ser la dirección https://{CantabriaHost}/… del directorio de la legislatura.");
        }

        if (directory?.Pages is not (>= 1 and <= 100) || directory.Rows is not (>= 1 and <= 1000))
        {
            errors.Add($"{ManifestName}: «directory.pages» y «directory.rows» tienen que ser las páginas y las filas que dice el directorio («Mostrando 1 - 15 de 43»).");
        }

        var fileName = manifest.File;
        if (!IsPlainFileName(fileName) || !File.Exists(Path.Combine(folder, fileName)))
        {
            errors.Add($"{ManifestName}: «file» tiene que ser el nombre del fichero de la relación, en la misma carpeta, de hasta {MaxFileNameLength} caracteres.");
        }
        else if (new FileInfo(Path.Combine(folder, fileName)).Length > MaxFileBytes)
        {
            errors.Add($"{fileName} pasa de {MaxFileBytes / (1024 * 1024)} MB: no parece una relación de diputados.");
        }

        if (errors.Count > 0 || number is not { } legislatureNumber || startsOn is not { } legislatureStartsOn
            || electionOn is not { } election || accessedOn is not { } accessed || directory?.Url is null
            || directory.Pages is not { } pages || directory.Rows is not { } expectedRows || fileName is null)
        {
            return (null, errors);
        }

        string text;
        try
        {
            var bytes = await File.ReadAllBytesAsync(Path.Combine(folder, fileName));
            hash.AppendData(bytes);
            text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return (null, [$"{fileName} no está en UTF-8."]);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return (null, [$"{fileName} no se puede abrir: {exception.Message}"]);
        }

        var lines = text.TrimStart('﻿').Split('\n').Select(l => l.TrimEnd('\r')).ToList();
        if (lines.Count > 0 && lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        if (lines.Count == 0 || !lines[0].Split('\t').SequenceEqual(CantabriaColumns))
        {
            return (null, [$"{fileName}: la primera línea tiene que ser la cabecera, separada por tabuladores: {string.Join(" ", CantabriaColumns)}."]);
        }

        // El alcance: la relación trae todas las filas que dice el directorio, de todas sus
        // páginas. Si falta alguna, el lote está a medias y no se importa nada.
        var dataRows = lines.Count - 1;
        if (dataRows != expectedRows)
        {
            errors.Add($"{fileName}: trae {dataRows} filas, y el directorio dice {expectedRows}. La relación tiene que estar completa.");
        }

        var deputies = new List<BatchDeputy>();
        var rejected = new List<RejectedRow>();
        var pagesSeen = new HashSet<int>();
        for (var i = 1; i < lines.Count; i++)
        {
            var origin = $"{fileName}, fila {i}";
            var problems = new List<string>();
            var deputy = CantabriaRow(lines[i], pages, election, accessed, problems, out var shownName, out var page, origin);
            if (page is { } seen)
            {
                pagesSeen.Add(seen);
            }

            if (deputy is null)
            {
                rejected.Add(new RejectedRow(origin, shownName, problems));
            }
            else
            {
                deputies.Add(deputy);
            }
        }

        var missingPages = Enumerable.Range(0, pages).Where(p => !pagesSeen.Contains(p)).ToList();
        if (missingPages.Count > 0)
        {
            errors.Add($"{fileName}: no hay ninguna fila de la página {string.Join(", ", missingPages)} del directorio (la primera es la 0).");
        }

        if (errors.Count > 0)
        {
            return (null, errors);
        }

        // Dos filas con la misma ficha serían dos cargos con el mismo identificador: no entra ninguna.
        var repeated = new HashSet<BatchDeputy>();
        foreach (var sameId in deputies.GroupBy(d => d.ExternalId).Where(g => g.Count() > 1))
        {
            foreach (var deputy in sameId)
            {
                repeated.Add(deputy);
                rejected.Add(new RejectedRow(deputy.Origin, deputy.FullName, [$"la ficha {sameId.Key} está en {sameId.Count()} filas. Se deja para revisar a mano."]));
            }
        }

        deputies.RemoveAll(repeated.Contains);

        var batch = new DeputyBatch
        {
            Institution = BatchInstitution.Cantabria,
            LegislatureNumber = legislatureNumber,
            LegislatureStartsOn = legislatureStartsOn,
            AccessedOn = accessed,
            Files = [new BatchFile(DirectoryKind, fileName, directory.Url, dataRows, null)],
            Deputies = deputies,
            Rejected = rejected,
            Hash = Convert.ToHexStringLower(hash.GetHashAndReset()),
        };
        return (batch, []);
    }

    /// <summary>
    /// El diputado de una fila de la relación, o null si tiene algún problema: entonces quedan todos
    /// en <paramref name="problems"/>. <paramref name="shownName"/> es su nombre en el directorio,
    /// si se pudo leer, y <paramref name="page"/>, su página, si es válida.
    /// </summary>
    private static BatchDeputy? CantabriaRow(
        string line, int pages, DateOnly electionOn, DateOnly accessedOn, List<string> problems,
        out string? shownName, out int? page, string origin)
    {
        shownName = null;
        page = null;
        var cells = line.Split('\t');
        if (cells.Length != CantabriaColumns.Length)
        {
            problems.Add($"tiene {cells.Length} columnas separadas por tabuladores, y son {CantabriaColumns.Length}.");
            return null;
        }

        var profile = Clean(cells[0]);
        if (profile is null || profile.Length > MaxProfileLength || !ProfilePattern().IsMatch(profile))
        {
            problems.Add($"perfil: tiene que ser el final del enlace de la ficha (minúsculas, cifras y guiones, hasta {MaxProfileLength} caracteres).");
        }

        if (int.TryParse(cells[1], NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number < pages)
        {
            page = number;
        }
        else
        {
            problems.Add($"pagina: tiene que ser la página del directorio donde está la fila, de 0 a {pages - 1}.");
        }

        var name = Clean(cells[2]);
        shownName = name;
        string? fullName = null;
        if (name?.Split(',') is [var surnames, var givenName]
            && surnames.Trim().Length > 0
            && givenName.Trim().Length > 0
            && name.Length <= MaxNameLength)
        {
            fullName = $"{givenName.Trim()} {surnames.Trim()}";
        }
        else
        {
            problems.Add("nombre_directorio: tiene que ser el nombre como lo escribe el directorio, «Apellidos, Nombre».");
        }

        var title = Clean(cells[3]);
        if (title is not ("Diputado" or "Diputada"))
        {
            problems.Add("cargo: tiene que ser «Diputado» o «Diputada», como lo escribe la fuente.");
        }

        DateOnly? startsOn = null;
        if (Clean(cells[4]) is { } startText)
        {
            startsOn = IsoDate(startText);
            if (startsOn is null || startsOn < electionOn || startsOn > accessedOn)
            {
                problems.Add($"alta_pleno: tiene que ser el alta en el Pleno que da la ficha (AAAA-MM-DD), no anterior a las elecciones ({Show(electionOn)}) ni posterior a la consulta ({Show(accessedOn)}); o nada si no la da.");
            }
        }

        var reference = Clean(cells[5]);
        if (reference is null || reference.Length > MaxReferenceLength)
        {
            problems.Add($"referencia: tiene que decir de dónde sale el cargo, en hasta {MaxReferenceLength} caracteres.");
        }

        if (problems.Count > 0 || profile is null || name is null || fullName is null || title is null || reference is null)
        {
            return null;
        }

        return new BatchDeputy(
            origin,
            profile,
            fullName,
            title,
            ElectoralList: null,
            startsOn,
            LeftOn: null,
            Group: null,
            GroupStartsOn: null,
            GroupEndsOn: null,
            CantabriaProfileBase + profile,
            $"{name} | Parlamento de Cantabria",
            SourceUpdatedOn: null,
            reference);
    }

    private static bool IsCantabriaUrl([NotNullWhen(true)] string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.Host == CantabriaHost
        && uri.UserInfo.Length == 0;

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex ProfilePattern();

    private sealed class CantabriaManifest
    {
        public string? Institution { get; init; }

        public CantabriaLegislature? Legislature { get; init; }

        public string? AccessedOn { get; init; }

        public CantabriaDirectory? Directory { get; init; }

        public string? File { get; init; }

        public string? Note { get; init; }
    }

    private sealed class CantabriaLegislature
    {
        public int? Number { get; init; }

        public string? StartsOn { get; init; }

        public string? ElectionOn { get; init; }
    }

    private sealed class CantabriaDirectory
    {
        public string? Url { get; init; }

        public int? Pages { get; init; }

        public int? Rows { get; init; }
    }
}

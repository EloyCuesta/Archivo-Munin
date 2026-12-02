namespace ArchivoMunin.Api;

/// <summary>Qué hizo la carga del .env: el archivo y los nombres de las variables, nunca sus valores.</summary>
internal sealed record DotEnvResult(
    string? Path,
    IReadOnlyList<string> Applied,
    IReadOnlyList<string> AlreadyDefined,
    IReadOnlyList<string> Empty)
{
    public static DotEnvResult NotFound { get; } = new(null, [], [], []);
}

/// <summary>
/// Carga un archivo .env sencillo (líneas CLAVE=valor) en las variables de entorno
/// del proceso. Solo rellena las variables que aún no existen.
/// </summary>
internal static class DotEnv
{
    /// <summary>
    /// Busca .env subiendo desde cada carpeta de inicio y se detiene en la raíz
    /// del repositorio (la carpeta que contiene .git). Carga el primero que encuentra.
    /// </summary>
    public static DotEnvResult LoadNearest(params string[] startDirectories)
    {
        foreach (var start in startDirectories)
        {
            for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
            {
                var candidate = Path.Combine(dir.FullName, ".env");
                if (File.Exists(candidate))
                {
                    return Load(candidate);
                }

                if (Directory.Exists(Path.Combine(dir.FullName, ".git")))
                {
                    break;
                }
            }
        }

        return DotEnvResult.NotFound;
    }

    private static DotEnvResult Load(string path)
    {
        var applied = new List<string>();
        var alreadyDefined = new List<string>();
        var empty = new List<string>();

        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var separator = line.IndexOf('=');
            if (separator <= 0)
            {
                continue;
            }

            var key = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();
            if (value.Length >= 2 && (value[0] == '"' || value[0] == '\'') && value[^1] == value[0])
            {
                value = value[1..^1];
            }

            if (Environment.GetEnvironmentVariable(key) is not null)
            {
                alreadyDefined.Add(key);
            }
            else if (value.Length == 0)
            {
                // En Windows, una variable vacía equivale a no tenerla.
                empty.Add(key);
            }
            else
            {
                Environment.SetEnvironmentVariable(key, value);
                applied.Add(key);
            }
        }

        return new DotEnvResult(path, applied, alreadyDefined, empty);
    }
}

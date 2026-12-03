using System.Text.RegularExpressions;

namespace ArchivoMunin.Api.Public;

/// <summary>Los identificadores de las URL públicas (personas, partidos).</summary>
public static partial class Slugs
{
    // Los slugs válidos: minúsculas, dígitos y guiones, como los que se guardan.
    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex SlugPattern();

    /// <summary>
    /// Si el slug tiene un formato que se puede guardar. Uno que no lo tiene no existe,
    /// así que la ruta responde 404 sin consultar la base.
    /// </summary>
    public static bool IsValid(string slug) => slug.Length <= 120 && SlugPattern().IsMatch(slug);
}

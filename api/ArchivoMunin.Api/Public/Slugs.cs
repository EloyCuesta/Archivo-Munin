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
    public static bool IsValid(string slug) => slug.Length <= MaxLength && SlugPattern().IsMatch(slug);

    public const int MaxLength = 120;

    // Lo que no es una letra sin tilde o una cifra, que pasa a ser un guion.
    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotSlugCharacters();

    /// <summary>
    /// Un slug a partir de un nombre: sin tildes (la ñ, como n), en minúsculas y con un guion
    /// entre palabras. Se corta a 100 caracteres, para dejar sitio a un «-2». Vacío si el
    /// nombre no tiene letras ni cifras.
    /// </summary>
    public static string FromName(string name)
    {
        var slug = NotSlugCharacters().Replace(Texts.WithoutAccents(name).ToLowerInvariant(), "-").Trim('-');
        return slug.Length <= 100 ? slug : slug[..100].TrimEnd('-');
    }
}

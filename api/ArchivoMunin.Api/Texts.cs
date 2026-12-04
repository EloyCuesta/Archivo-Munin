using System.Globalization;
using System.Text;

namespace ArchivoMunin.Api;

/// <summary>Arreglos de texto que comparten la búsqueda y el panel.</summary>
public static class Texts
{
    /// <summary>El texto sin tildes ni diéresis: «según» → «segun» y «España» → «Espana».</summary>
    public static string WithoutAccents(string text)
    {
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var kept = decomposed.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
        return new string(kept.ToArray()).Normalize(NormalizationForm.FormC);
    }
}

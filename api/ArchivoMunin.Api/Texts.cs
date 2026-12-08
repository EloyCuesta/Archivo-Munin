using System.Buffers;
using System.Globalization;
using System.Text;

namespace ArchivoMunin.Api;

/// <summary>Arreglos de texto que comparten la búsqueda, el panel y las importaciones.</summary>
public static class Texts
{
    /// <summary>El texto sin tildes ni diéresis: «según» → «segun» y «España» → «Espana».</summary>
    public static string WithoutAccents(string text)
    {
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var kept = decomposed.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
        return new string(kept.ToArray()).Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// Si el texto lleva algo que no se ve o que cambia cómo se lee: controles (saltos de línea,
    /// tabuladores), formato (marcas de dirección como U+202E, espacios de ancho cero),
    /// separadores de línea y de párrafo, uso privado, caracteres sin asignar o la mitad suelta
    /// de un par sustituto. Se mira cada carácter Unicode entero, no cada mitad.
    /// </summary>
    public static bool HasHiddenCharacters(string text)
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

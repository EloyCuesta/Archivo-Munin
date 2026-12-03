namespace ArchivoMunin.Api.Public;

/// <summary>El orden alfabético de los listados públicos: el mismo criterio para todos.</summary>
public static class Ordering
{
    /// <summary>
    /// La intercalación española de MySQL. La de las columnas (utf8mb4_0900_ai_ci) ordena la ñ
    /// como si fuera n; esta la pone detrás. No distingue acentos ni mayúsculas.
    /// </summary>
    public const string Spanish = "utf8mb4_es_0900_ai_ci";
}

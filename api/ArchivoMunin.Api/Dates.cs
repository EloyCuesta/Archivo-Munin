namespace ArchivoMunin.Api;

/// <summary>Los días tal como los ve quien usa la web: los de la España peninsular.</summary>
internal static class Dates
{
    private static readonly TimeZoneInfo? Madrid =
        TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Madrid", out var zone) ? zone : null;

    /// <summary>La fecha de hoy en la España peninsular.</summary>
    public static DateOnly MadridToday() => MadridDate(DateTime.UtcNow);

    /// <summary>El día de la España peninsular en que cae un instante en UTC.</summary>
    public static DateOnly MadridDate(DateTime utc)
    {
        var instant = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return DateOnly.FromDateTime(Madrid is null ? instant : TimeZoneInfo.ConvertTimeFromUtc(instant, Madrid));
    }
}

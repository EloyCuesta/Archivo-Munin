using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Import;

/// <summary>
/// <c>importar-municipios</c>: el catálogo de municipios de una provincia a partir de la relación
/// oficial del INE (MUN01, D-29). <c>comprobar</c> lee y comprueba el lote sin abrir la base;
/// <c>aplicar</c> da de alta los municipios que faltan, reconoce por su código los que ya están y
/// nunca cambia lo que ya estaba: una diferencia sale como conflicto.
/// </summary>
public static class ImportMunicipalitiesCommand
{
    public const string Name = "importar-municipios";

    public const string Usage = """
        Uso: dotnet run --project api/ArchivoMunin.Api -- importar-municipios ORDEN carpeta-del-lote
          comprobar   lee y comprueba el lote, sin abrir la base
          aplicar     aplica las migraciones pendientes e importa el lote
        Formato y pasos: docs/municipios.md.
        """;

    private const string CheckOrder = "comprobar";
    private const string ApplyOrder = "aplicar";

    /// <summary>Los argumentos del comando, hasta el primero que empieza por «--», que es del host.</summary>
    public static string[] OwnArguments(string[] args) =>
        [.. args.Skip(1).TakeWhile(a => !a.StartsWith("--", StringComparison.Ordinal))];

    public static bool IsValid(string[] own) => own is [CheckOrder or ApplyOrder, _];

    /// <summary>Si la orden necesita la base.</summary>
    public static bool NeedsDatabase(string[] own) => own is [ApplyOrder, _];

    /// <summary>
    /// Ejecuta la orden. Devuelve 0 si todo cuadra, 2 si se aplicó pero quedan diferencias con la
    /// base y 1 si no se hizo nada.
    /// </summary>
    public static async Task<int> RunAsync(MuninDbContext? db, string[] own)
    {
        var batch = await ReadAsync(own[1]);
        if (batch is null)
        {
            return 1;
        }

        if (own[0] == CheckOrder)
        {
            Console.WriteLine("Comprobado: el lote se puede importar. No se ha abierto la base.");
            return 0;
        }

        return await ApplyAsync(db!, batch);
    }

    private static async Task<IneMunicipalityBatch?> ReadAsync(string folder)
    {
        var (batch, errors, rejected) = await IneMunicipalityBatch.ReadAsync(folder, Dates.MadridToday());
        foreach (var row in rejected)
        {
            Console.Error.WriteLine($"Fila {row.Row} rechazada ({row.IneCode ?? "sin código"}, {row.Name ?? "sin nombre"}):");
            foreach (var problem in row.Problems)
            {
                Console.Error.WriteLine($"  - {problem}");
            }
        }

        foreach (var error in errors)
        {
            Console.Error.WriteLine(error);
        }

        if (batch is null)
        {
            Console.Error.WriteLine("No se ha importado nada.");
            return null;
        }

        var codes = batch.Municipalities.Select(m => m.IneCode).ToList();
        Console.WriteLine($"{batch.FileName}: {batch.Title}.");
        Console.WriteLine($"  {batch.FileUrl}, actualizado el {batch.LastUpdatedOn:yyyy-MM-dd}, consultado el {batch.AccessedOn:yyyy-MM-dd}, SHA-256 {batch.FileHash}.");
        Console.WriteLine(
            $"Provincia {batch.Province}: {codes.Count} municipios, {codes.Distinct(StringComparer.Ordinal).Count()} códigos únicos "
            + $"(del {codes.Min(StringComparer.Ordinal)} al {codes.Max(StringComparer.Ordinal)}); esperados: {batch.ExpectedCount}.");
        return batch;
    }

    private static async Task<int> ApplyAsync(MuninDbContext db, IneMunicipalityBatch batch)
    {
        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        await db.Database.MigrateAsync();
        Console.WriteLine(pending.Count == 0
            ? "Migraciones: la base ya estaba al día."
            : $"Migraciones aplicadas: {string.Join(", ", pending)}.");

        await using var transaction = await db.Database.BeginTransactionAsync();

        var codes = batch.Municipalities.Select(m => m.IneCode).ToList();
        var existing = await db.Municipalities
            .Where(m => m.IneCode.StartsWith(batch.Province))
            .ToDictionaryAsync(m => m.IneCode, StringComparer.Ordinal);
        var slugs = batch.Municipalities.Select(m => m.Slug).ToList();
        var takenSlugs = await db.Municipalities
            .Where(m => slugs.Contains(m.Slug))
            .Select(m => new { m.Slug, m.IneCode })
            .ToDictionaryAsync(m => m.Slug, m => m.IneCode, StringComparer.Ordinal);

        // La fuente: la misma relación consultada el mismo día se reutiliza. Las URL no son únicas
        // en la base, así que se busca en código (api/AGENTS.md).
        var source = (await db.Sources
                .Where(s => s.Title == batch.Title && s.AccessedOn == batch.AccessedOn && !s.IsDemo)
                .ToListAsync())
            .FirstOrDefault(s => s.Url == batch.FileUrl && s.LastUpdatedOn == batch.LastUpdatedOn);

        var created = 0;
        var matches = 0;
        var conflicts = new List<string>();
        foreach (var row in batch.Municipalities)
        {
            if (existing.TryGetValue(row.IneCode, out var current))
            {
                var differences = new List<string>();
                if (current.Name != row.Name)
                {
                    differences.Add($"denominación «{current.Name}» en la base, «{row.Name}» en el lote");
                }

                if (current.ReferenceYear != batch.ReferenceYear)
                {
                    differences.Add($"año de referencia {current.ReferenceYear} en la base, {batch.ReferenceYear} en el lote");
                }

                if (differences.Count == 0)
                {
                    matches++;
                }
                else
                {
                    conflicts.Add($"{row.IneCode}: {string.Join("; ", differences)}. No se cambia.");
                }

                continue;
            }

            if (takenSlugs.TryGetValue(row.Slug, out var owner))
            {
                Console.Error.WriteLine($"El enlace «{row.Slug}» de {row.IneCode} ya es de {owner}. No se ha importado nada.");
                return 1;
            }

            source ??= db.Sources.Add(new Source
            {
                Url = batch.FileUrl,
                Title = batch.Title,
                Publisher = batch.Publisher,
                PublishedOn = batch.PublishedOn,
                AccessedOn = batch.AccessedOn,
                LastUpdatedOn = batch.LastUpdatedOn,
            }).Entity;

            db.Municipalities.Add(new Municipality
            {
                IneCode = row.IneCode,
                Name = row.Name,
                Slug = row.Slug,
                ReferenceYear = batch.ReferenceYear,
                Source = source,
            });
            created++;
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        var missing = existing.Keys.Except(codes, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        Console.WriteLine($"Altas: {created}. Ya estaban igual: {matches}. Conflictos: {conflicts.Count}. En la base y no en el lote: {missing.Count}.");
        foreach (var conflict in conflicts)
        {
            Console.WriteLine($"  Conflicto {conflict}");
        }

        foreach (var code in missing)
        {
            Console.WriteLine($"  {code} está en la base y no en el lote. No se borra.");
        }

        var total = await db.Municipalities.CountAsync(m => m.IneCode.StartsWith(batch.Province));
        Console.WriteLine($"Municipios de la provincia {batch.Province} en la base: {total}.");
        return conflicts.Count == 0 && missing.Count == 0 ? 0 : 2;
    }
}

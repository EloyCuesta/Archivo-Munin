using System.Text.Json;
using System.Text.Json.Serialization;
using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Import;

/// <summary>Muestra revisada de la XV. El código oficial identifica el cargo y el nombre solo lo contrasta.</summary>
internal static class VotingSample
{
    internal const string Command = "cargar-votaciones";
    private sealed record Ballot(string Code, string Name, string Seat, VoteResult Result);
    private sealed record Entry(string Slug, string File, string Proposal, string Reference, DateOnly VotedOn,
        string Url, string MotionUrl, DateOnly AccessedOn, Ballot[] Votes);

    public static async Task<int> LoadAsync(MuninDbContext db)
    {
        using var stream = typeof(VotingSample).Assembly.GetManifestResourceStream("votaciones.json")!;
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter<VoteResult>(allowIntegerValues: false) }
        };
        var entries = JsonSerializer.Deserialize<Entry[]>(stream, options)!;
        await using var transaction = await db.Database.BeginTransactionAsync();
        var positions = await db.Positions.Include(p => p.Person)
            .Where(p => p.Legislature.Institution.Slug == "congreso-de-los-diputados"
                && p.Legislature.Name == "XV legislatura" && !p.IsDemo && !p.Person.IsDemo && p.ExternalId != null)
            .ToDictionaryAsync(p => p.ExternalId!);
        var added = 0;
        foreach (var e in entries)
        {
            var votes = new List<IndividualVote>();
            foreach (var row in e.Votes)
            {
                if (!positions.TryGetValue(row.Code, out var p) || p.Person.FullName != row.Name
                    || p.StartsOn is null || p.StartsOn > e.VotedOn || p.EndsOn < e.VotedOn)
                {
                    Console.Error.WriteLine($"Revisa el cargo {row.Code} de la XV para {e.Slug}. No se aplica el lote.");
                    return 1;
                }
                votes.Add(new IndividualVote { PositionId = p.Id, Seat = row.Seat, Result = row.Result });
            }
            var old = await db.Votings.Include(v => v.Votes).SingleOrDefaultAsync(v => v.Slug == e.Slug || v.Url == e.Url);
            if (old is not null)
            {
                if (old.Slug != e.Slug || old.File != e.File || old.VotedOn != e.VotedOn || old.Url != e.Url
                    || old.AccessedOn != e.AccessedOn || old.Proposal != e.Proposal || old.Reference != e.Reference
                    || old.MotionUrl != e.MotionUrl || old.Votes.Count != votes.Count
                    || votes.Any(x => !old.Votes.Any(y => x.PositionId == y.PositionId && x.Result == y.Result && x.Seat == y.Seat)))
                {
                    Console.Error.WriteLine($"Conflicto en {e.Slug}. No se aplica el lote.");
                    return 1;
                }
                continue;
            }
            var voting = new Voting { Slug = e.Slug, File = e.File, Proposal = e.Proposal,
                Reference = e.Reference, VotedOn = e.VotedOn, Url = e.Url, MotionUrl = e.MotionUrl, AccessedOn = e.AccessedOn };
            voting.Votes.AddRange(votes);
            db.Votings.Add(voting);
            added++;
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        Console.WriteLine($"Votaciones nuevas: {added}. Coincidencias: {entries.Length - added}.");
        return 0;
    }
}

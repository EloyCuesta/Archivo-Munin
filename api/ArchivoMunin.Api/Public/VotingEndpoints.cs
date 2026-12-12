using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Public;

internal static class VotingEndpoints
{
    internal static void MapVotings(this RouteGroupBuilder routes)
    {
        routes.MapGet("/votings", async (MuninDbContext db, CancellationToken ct) =>
        {
            var rows = await db.Votings.AsNoTracking()
                .Include(v => v.Votes.Where(b => b.Position.Person.Status == PublicationStatus.Published
                    && !b.Position.Person.IsDemo && !b.Position.IsDemo))
                .ThenInclude(b => b.Position).ThenInclude(p => p.Person)
                .OrderByDescending(v => v.VotedOn).ThenBy(v => v.Reference).ToListAsync(ct);
            return rows.Select(v => new
            {
                v.Slug, v.File, v.Proposal, v.Reference, v.VotedOn, v.Url, v.MotionUrl, v.AccessedOn,
                Votes = v.Votes.OrderBy(b => b.Position.Person.FullName).Select(b => new
                {
                    b.Id, b.Position.Person.Slug, b.Position.Person.FullName, b.Seat, Result = b.Result.ToString()
                })
            });
        });
    }
}

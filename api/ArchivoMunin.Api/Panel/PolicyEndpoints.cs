using System.Security.Claims;
using ArchivoMunin.Api.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Panel;

internal static class PolicyEndpoints
{
    internal sealed record Input(string? Topic, DateOnly StartsOn, DateOnly EndsOn, string? Summary,
        int? PartyId, SourceInput? Programme, DateOnly? ElectionOn, string? Reference, int? StatementId, int? VoteId);
    internal sealed record Change(int Version, string Action, string? Summary, string? Reason);

    public static void MapPolicies(this IEndpointRouteBuilder app, RouteGroupBuilder open)
    {
        open.MapGet("/policies", async (MuninDbContext db, CancellationToken ct) =>
        {
            var rows = await Query(db).AsNoTracking().Where(p => p.Status == StatementStatus.Published).ToListAsync(ct);
            return rows.Where(Eligible).Select(Describe);
        });
        var panel = app.MapGroup("/panel/policies").WithMetadata(new RequestSizeLimitAttribute(DirectoryEditing.MaxBodyBytes));
        panel.MapGet("", async (MuninDbContext db, CancellationToken ct) =>
        {
            var rows = await Query(db).Include(x => x.History).ThenInclude(r => r.RectificationRequest).AsNoTracking().ToListAsync(ct);
            return rows.Select(p => new { policy = Describe(p), p.Version, status = DirectoryEditing.StatusName(p.Status),
                valid = Eligible(p), history = p.History.OrderByDescending(r => r.Version).Select(r =>
                    new { r.Version, r.Reason, r.Summary, r.AccountId, status = DirectoryEditing.StatusName(r.Status),
                        changedAt = SessionAuthentication.AsUtc(r.ChangedAt), rectificationRequestId = r.RectificationRequest?.Id }) });
        });
        panel.MapPost("", Create);
        panel.MapPost("/{id:int}", Update);
    }

    internal static IQueryable<Policy> Query(MuninDbContext db) => db.Policies
        .Include(p => p.Topic).Include(p => p.Party).Include(p => p.Programme)
        .Include(p => p.Statement!).ThenInclude(s => s.Person)
        .Include(p => p.Statement!).ThenInclude(s => s.Source)
        .Include(p => p.Vote!).ThenInclude(v => v.Voting)
        .Include(p => p.Vote!).ThenInclude(v => v.Position).ThenInclude(x => x.Person)
        .OrderByDescending(p => p.StartsOn).ThenBy(p => p.Id);

    // La atribución nunca la decide el cliente. Si se corrige la cita, se exige una revisión nueva.
    internal static bool Eligible(Policy p)
    {
        var date = p.ElectionOn ?? p.Statement?.StatedOn ?? p.Vote?.Voting.VotedOn;
        if (date is null || date < p.StartsOn || date > p.EndsOn)
        {
            return false;
        }
        if (p.Programme is not null)
        {
            return !p.Programme.IsDemo && p.Party is { Status: PublicationStatus.Published, IsDemo: false };
        }
        if (p.Statement is { } s)
        {
            return s is { Status: StatementStatus.Published, IsDemo: false, Source.IsDemo: false,
                Person.Status: PublicationStatus.Published, Person.IsDemo: false } && p.StatementVersion == s.UpdatedAt;
        }
        return p.Vote?.Position is { IsDemo: false, Person.IsDemo: false, Person.Status: PublicationStatus.Published };
    }

    private static object Describe(Policy p)
    {
        var person = p.Statement?.Person ?? p.Vote?.Position.Person;
        var source = p.Programme ?? p.Statement?.Source;
        var v = p.Vote;
        return new
        {
            p.Id, topic = p.Topic.Slug, topicName = p.Topic.Name, p.StartsOn, p.EndsOn, p.Summary,
            author = p.Party?.Name ?? person?.FullName, slug = p.Party?.Slug ?? person?.Slug,
            kind = p.PartyId != null ? "programme" : v != null ? "vote" : "statement",
            date = p.ElectionOn ?? p.Statement?.StatedOn ?? v?.Voting.VotedOn,
            url = source?.Url ?? v?.Voting.Url, title = source?.Title ?? v?.Voting.Proposal,
            accessedOn = source?.AccessedOn ?? v?.Voting.AccessedOn,
            reference = p.Reference ?? p.Statement?.Reference ?? (v == null ? null : $"{v.Voting.Reference} · Escaño {v.Seat}"),
            quote = p.Statement?.Text, result = v?.Result.ToString(), votingSlug = v?.Voting.Slug
        };
    }

    private static async Task<IResult> Create(Input input, MuninDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var errors = new FormErrors();
        var topic = await db.Topics.SingleOrDefaultAsync(t => t.Slug == input.Topic, ct);
        var summary = DirectoryEditing.ReadParagraph(errors, "summary", input.Summary, 1200, "El resumen", "Falta el resumen.");
        if (topic is null || input.StartsOn.Year < 1900 || input.EndsOn < input.StartsOn)
        {
            return Invalid("Revisa el tema y el periodo.");
        }
        if (summary is null || errors.HasAny)
        {
            return errors.ToResult();
        }
        if (new[] { input.PartyId, input.StatementId, input.VoteId }.Count(x => x.HasValue) != 1)
        {
            return Invalid("Selecciona una sola evidencia.");
        }
        var p = new Policy { Topic = topic, StartsOn = input.StartsOn, EndsOn = input.EndsOn,
            Summary = summary, Status = StatementStatus.Draft };
        if (input.PartyId != null)
        {
            var source = DirectoryEditing.ReadSource(errors, input.Programme);
            if (source is null || input.Reference?.Trim().Length is not (>= 1 and <= 200)
                || input.ElectionOn is null || input.ElectionOn > source.AccessedOn || source.PublishedOn > input.ElectionOn)
            {
                return Invalid("Falta una referencia o hay fechas incompatibles en el programa.");
            }
            p.Party = await db.Parties.SingleOrDefaultAsync(x => x.Id == input.PartyId, ct);
            p.Programme = DirectoryEditing.Resolve(null, source, false);
            p.Reference = input.Reference.Trim();
            p.ElectionOn = input.ElectionOn;
        }
        else if (input.Programme != null || input.ElectionOn != null || input.Reference != null)
        {
            return Invalid("Una evidencia personal no es un programa electoral.");
        }
        else if (input.StatementId != null)
        {
            p.Statement = await db.Statements.Include(s => s.Person).Include(s => s.Source)
                .SingleOrDefaultAsync(s => s.Id == input.StatementId, ct);
            p.StatementVersion = p.Statement?.UpdatedAt;
        }
        else
        {
            p.Vote = await db.Set<IndividualVote>().Include(v => v.Voting).Include(v => v.Position).ThenInclude(x => x.Person)
                .SingleOrDefaultAsync(v => v.Id == input.VoteId, ct);
        }
        if (!Eligible(p))
        {
            return Invalid("La evidencia o su titular no se pueden publicar en este periodo.");
        }
        db.Policies.Add(p);
        Record(p, user, "Creación del borrador");
        await db.SaveChangesAsync(ct);
        return Results.Created($"/panel/policies/{p.Id}", new { p.Id, p.Version });
    }

    private static async Task<IResult> Update(int id, Change change, MuninDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var p = await Query(db).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (p is null)
        {
            return Results.NotFound();
        }
        if (change.Version != p.Version || p.Status == StatementStatus.Retired)
        {
            return DirectoryEditing.Conflict("la posición");
        }
        if (change.Action == "publish" && p.Status == StatementStatus.Draft && Eligible(p))
        {
            p.Status = StatementStatus.Published;
            Record(p, user, "Publicación");
        }
        else if (change.Action is "edit" or "retire" && change.Reason?.Trim().Length is >= 1 and <= 500)
        {
            if (change.Action == "edit")
            {
                var errors = new FormErrors();
                var text = DirectoryEditing.ReadParagraph(errors, "summary", change.Summary, 1200, "El resumen", "Falta el resumen.");
                if (text is null || errors.HasAny)
                {
                    return errors.ToResult();
                }
                p.Summary = text;
                p.Status = StatementStatus.Draft;
            }
            else
            {
                p.Status = StatementStatus.Retired;
            }
            Record(p, user, change.Reason.Trim());
        }
        else
        {
            return Invalid("Revisa la evidencia, el estado y el motivo.");
        }
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return DirectoryEditing.Conflict("la posición");
        }
        return Results.Ok(new { p.Id, p.Version });
    }

    private static void Record(Policy p, ClaimsPrincipal user, string reason)
    {
        p.Version++;
        p.History.Add(new PolicyRevision { Version = p.Version, Summary = p.Summary, Status = p.Status,
            AccountId = int.Parse(DirectoryEditing.AccountId(user)!), ChangedAt = DateTime.UtcNow, Reason = reason });
    }

    private static IResult Invalid(string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { ["evidence"] = [message] });
}

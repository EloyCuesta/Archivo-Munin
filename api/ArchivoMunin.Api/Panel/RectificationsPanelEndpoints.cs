using System.Globalization;
using System.Security.Claims;
using ArchivoMunin.Api.Model;
using ArchivoMunin.Api.Public;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace ArchivoMunin.Api.Panel;

/// <summary>
/// El dato de una solicitud en el panel: como en la web, más el id de su registro en el panel y su
/// estado (<c>draft</c>, <c>published</c> o <c>retired</c>).
/// </summary>
public sealed record PanelRectificationTarget(
    string Kind,
    int RecordId,
    string Ref,
    RectificationSubject Subject,
    DateOnly? Date,
    string? Name,
    string? Excerpt,
    string Status,
    bool IsDemo);

/// <summary>Una solicitud en la lista del panel. Sin el texto ni el contacto.</summary>
public sealed record PanelRectificationSummary(
    int Id,
    string Status,
    PanelRectificationTarget Target,
    DateTime ReceivedAt,
    DateTime UpdatedAt);

/// <summary>
/// Un cambio del historial que corrige o retira el dato: una entrada de <c>revisions</c>
/// (<c>source</c> «revision») o, en una posición, de <c>policy_revisions</c> («policy-revision»).
/// <c>action</c> es «corrected» o «retired».
/// </summary>
public sealed record RectificationChange(
    string Source,
    int Id,
    string Action,
    string Account,
    string? Reason,
    DateTime CreatedAt);

/// <summary>Un paso del rastro: el estado al que pasa, la cuenta (null en la recepción) y la nota.</summary>
public sealed record PanelRectificationEvent(string Status, string? Account, string? Note, DateTime CreatedAt);

/// <summary>
/// Una solicitud en su página del panel: lo enviado, el contacto mientras esté abierta, la nota y
/// el cambio aplicado al resolverla, el rastro y los cambios del dato que se pueden enlazar.
/// </summary>
public sealed record PanelRectification(
    int Id,
    string Status,
    PanelRectificationTarget Target,
    string Reason,
    string? EvidenceUrl,
    string? Contact,
    string? EditorialNote,
    RectificationChange? AppliedChange,
    IReadOnlyList<PanelRectificationEvent> Events,
    IReadOnlyList<RectificationChange> Candidates,
    int Version,
    DateTime ReceivedAt,
    DateTime UpdatedAt);

/// <summary>Lo que envía «Pasar a revisión».</summary>
public sealed record RectificationReviewInput(int? Version);

/// <summary>Lo que envía «Rechazar»: la nota es obligatoria.</summary>
public sealed record RectificationRejectInput(int? Version, string? Note);

/// <summary>El cambio que se enlaza al aceptar.</summary>
public sealed record RectificationChangeInput(string? Source, int? Id);

/// <summary>Lo que envía «Aceptar»: la nota y el cambio del historial que corrigió o retiró el dato.</summary>
public sealed record RectificationAcceptInput(int? Version, string? Note, RectificationChangeInput? Change);

/// <summary>
/// Las rutas del panel para las solicitudes de rectificación (T21, D-43): verlas, pasarlas a
/// revisión, aceptarlas y rechazarlas. Aceptar no cambia el dato: la corrección o la retirada se
/// hacen antes con sus rutas de siempre, que exigen motivo y dejan su entrada en el historial, y
/// aceptar enlaza esa entrada con la solicitud. Al resolverla se borra el contacto. Como todo lo
/// que no es público, exigen una sesión (D-23).
/// </summary>
public static class RectificationsPanelEndpoints
{
    public const int MaxNoteLength = 500;

    private const string RevisionSource = "revision";
    private const string PolicyRevisionSource = "policy-revision";

    public static void MapPanelRectifications(this IEndpointRouteBuilder app)
    {
        var requests = app.MapGroup("/panel/rectifications")
            .WithMetadata(new RequestSizeLimitAttribute(DirectoryEditing.MaxBodyBytes));
        requests.MapGet("", List);
        requests.MapGet("/{id:int}", Get);
        requests.MapPost("/{id:int}/review", Review);
        requests.MapPost("/{id:int}/accept", Accept);
        requests.MapPost("/{id:int}/reject", Reject);
    }

    /// <summary>Todas, primero las abiertas y de la más antigua a la más reciente: se atienden por orden de llegada.</summary>
    private static async Task<IResult> List(MuninDbContext db, CancellationToken cancellationToken)
    {
        var rows = await RectificationTargets.Including(db.RectificationRequests.AsNoTracking())
            .OrderBy(r => r.Status == RectificationStatus.Accepted || r.Status == RectificationStatus.Rejected)
            .ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);
        return Results.Ok(rows.Select(r => new PanelRectificationSummary(
            r.Id, StatusName(r.Status), Target(r), SessionAuthentication.AsUtc(r.CreatedAt), SessionAuthentication.AsUtc(r.UpdatedAt))));
    }

    private static async Task<IResult> Get(int id, MuninDbContext db, CancellationToken cancellationToken)
    {
        var request = await FindAsync(db.RectificationRequests.AsNoTracking(), id, cancellationToken);
        return request is null ? NotFound(id) : Results.Ok(await ToPanelAsync(request, db, cancellationToken));
    }

    /// <summary>De recibida a en revisión. Sobre una en revisión, no cambia nada; una resuelta, 409.</summary>
    private static async Task<IResult> Review(
        int id, RectificationReviewInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var request = await FindAsync(db.RectificationRequests, id, cancellationToken);
        if (request is null)
        {
            return NotFound(id);
        }

        if (CheckOpen(request, input?.Version) is { } refused)
        {
            return refused;
        }

        if (request.Status == RectificationStatus.Received)
        {
            Advance(request, RectificationStatus.InReview, user, null);
            if (await SaveAsync(db, cancellationToken) is { } conflict)
            {
                return conflict;
            }

            Log(loggerFactory, request, "pasa a revisión", user);
        }

        return Results.Ok(await ToPanelAsync(request, db, cancellationToken));
    }

    /// <summary>Rechaza con una nota: el dato no cambia y el contacto se borra.</summary>
    private static async Task<IResult> Reject(
        int id, RectificationRejectInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var request = await FindAsync(db.RectificationRequests, id, cancellationToken);
        if (request is null)
        {
            return NotFound(id);
        }

        if (CheckOpen(request, input?.Version) is { } refused)
        {
            return refused;
        }

        var errors = new FormErrors();
        var note = ReadNote(errors, input?.Note, "Para rechazar una solicitud hace falta la nota editorial: explica por qué el dato no cambia.");
        if (errors.HasAny)
        {
            return errors.ToResult();
        }

        Resolve(request, RectificationStatus.Rejected, user, note!);
        if (await SaveAsync(db, cancellationToken) is { } conflict)
        {
            return conflict;
        }

        Log(loggerFactory, request, "rechazada", user);
        return Results.Ok(await ToPanelAsync(request, db, cancellationToken));
    }

    /// <summary>
    /// Acepta enlazando el cambio del historial que corrigió o retiró el dato después de recibir la
    /// solicitud. 400 si el cambio no es del dato, no lo corrige ni lo retira, es anterior o ya
    /// responde a otra solicitud.
    /// </summary>
    private static async Task<IResult> Accept(
        int id, RectificationAcceptInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var request = await FindAsync(db.RectificationRequests, id, cancellationToken);
        if (request is null)
        {
            return NotFound(id);
        }

        if (CheckOpen(request, input?.Version) is { } refused)
        {
            return refused;
        }

        var errors = new FormErrors();
        var note = ReadNote(errors, input?.Note, "Para aceptar una solicitud hace falta la nota editorial: explica qué se ha cambiado.");
        var candidates = await CandidatesAsync(request, db, cancellationToken);
        var chosen = candidates.SingleOrDefault(c => c.Source == input?.Change?.Source && c.Id == input?.Change?.Id);
        if (chosen is null)
        {
            errors.Add("change", candidates.Count == 0
                ? "El dato no tiene ninguna corrección ni retirada desde que llegó la solicitud: corrígelo o retíralo primero, con su motivo, y vuelve aquí."
                : "Elige la corrección o la retirada que responde a la solicitud.");
        }

        if (errors.HasAny)
        {
            return errors.ToResult();
        }

        if (chosen!.Source == RevisionSource)
        {
            request.AppliedRevisionId = chosen.Id;
        }
        else
        {
            request.AppliedPolicyRevisionId = chosen.Id;
        }

        Resolve(request, RectificationStatus.Accepted, user, note!);
        if (await SaveAsync(db, cancellationToken) is { } conflict)
        {
            return conflict;
        }

        Log(loggerFactory, request, "aceptada", user);
        return Results.Ok(await ToPanelAsync(request, db, cancellationToken));
    }

    /// <summary>
    /// Los cambios del dato que pueden responder a la solicitud: correcciones y retiradas guardadas
    /// desde que llegó, que no respondan ya a otra. En una posición, sus revisiones que la
    /// devuelven a borrador (una edición) o la retiran.
    /// </summary>
    private static async Task<List<RectificationChange>> CandidatesAsync(
        RectificationRequest request, MuninDbContext db, CancellationToken cancellationToken)
    {
        if (request.PolicyId is { } policyId)
        {
            var rows = await db.Set<PolicyRevision>().AsNoTracking()
                .Where(r => r.PolicyId == policyId
                    && r.ChangedAt >= request.CreatedAt
                    && (r.Status == StatementStatus.Retired || r.Status == StatementStatus.Draft)
                    && !db.RectificationRequests.Any(q => q.AppliedPolicyRevisionId == r.Id))
                .OrderByDescending(r => r.Id)
                .Join(db.Accounts, r => r.AccountId, a => a.Id, (r, a) => new { r.Id, r.Status, a.Username, r.Reason, r.ChangedAt })
                .ToListAsync(cancellationToken);
            return rows.Select(r => new RectificationChange(
                PolicyRevisionSource, r.Id, r.Status == StatementStatus.Retired ? "retired" : "corrected",
                r.Username, r.Reason, SessionAuthentication.AsUtc(r.ChangedAt))).ToList();
        }

        var revisions = RevisionsOf(request, db.Revisions.AsNoTracking());
        var found = await revisions
            .Where(r => (r.Action == RevisionAction.Corrected || r.Action == RevisionAction.Retired)
                && r.CreatedAt >= request.CreatedAt
                && r.RectificationRequest == null)
            .OrderByDescending(r => r.Id)
            .Select(r => new { r.Id, r.Action, r.Account.Username, r.Reason, r.CreatedAt })
            .ToListAsync(cancellationToken);
        return found.Select(r => new RectificationChange(
            RevisionSource, r.Id, r.Action == RevisionAction.Retired ? "retired" : "corrected",
            r.Username, r.Reason, SessionAuthentication.AsUtc(r.CreatedAt))).ToList();
    }

    /// <summary>Las entradas del historial del dato de la solicitud.</summary>
    private static IQueryable<Revision> RevisionsOf(RectificationRequest request, IQueryable<Revision> revisions) =>
        request.StatementId is { } statement ? revisions.Where(r => r.StatementId == statement)
        : request.EconomicConceptId is { } concept ? revisions.Where(r => r.EconomicConceptId == concept)
        : request.AssetDeclarationId is { } declaration ? revisions.Where(r => r.AssetDeclarationId == declaration)
        : request.PersonId is { } person ? revisions.Where(r => r.PersonId == person)
        : request.PartyId is { } party ? revisions.Where(r => r.PartyId == party)
        : revisions.Where(_ => false);

    /// <summary>
    /// 400 sin versión; 409 si la versión no es la actual o si la solicitud ya está resuelta: una
    /// resolución no se cambia.
    /// </summary>
    private static IResult? CheckOpen(RectificationRequest request, int? version)
    {
        if (version is null)
        {
            var errors = new FormErrors();
            errors.Add("version", "Falta la versión que leyó el formulario.");
            return errors.ToResult();
        }

        if (request.Status is RectificationStatus.Accepted or RectificationStatus.Rejected)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "La solicitud está resuelta",
                detail: $"La solicitud {request.Id} ya está resuelta: su resolución no cambia.");
        }

        return version != request.Version ? DirectoryEditing.Conflict("esta solicitud") : null;
    }

    private static string? ReadNote(FormErrors errors, string? value, string missing) =>
        DirectoryEditing.ReadParagraph(errors, "note", value, MaxNoteLength, "La nota editorial", missing);

    private static void Advance(RectificationRequest request, RectificationStatus status, ClaimsPrincipal user, string? note)
    {
        request.Status = status;
        request.Version++;
        request.Events.Add(new RectificationEvent { Status = status, AccountId = AccountId(user), Note = note });
    }

    /// <summary>Resuelve: la nota queda en la solicitud y en el rastro, y el contacto se borra (D-43).</summary>
    private static void Resolve(RectificationRequest request, RectificationStatus status, ClaimsPrincipal user, string note)
    {
        Advance(request, status, user, note);
        request.EditorialNote = note;
        request.Contact = null;
    }

    /// <summary>
    /// Guarda. 409 si otra petición ha cambiado la solicitud mientras tanto o si el cambio elegido
    /// ya responde a otra (el índice único lo impide aunque las dos lleguen a la vez).
    /// </summary>
    private static async Task<IResult?> SaveAsync(MuninDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            return DirectoryEditing.Conflict("esta solicitud");
        }
        catch (DbUpdateException exception) when (exception.InnerException is MySqlException { Number: 1062 })
        {
            return DirectoryEditing.Conflict("esta solicitud");
        }
    }

    private static int AccountId(ClaimsPrincipal user) => int.Parse(
        DirectoryEditing.AccountId(user) ?? throw new InvalidOperationException("La sesión no trae el id de la cuenta."),
        CultureInfo.InvariantCulture);

    private static void Log(ILoggerFactory loggerFactory, RectificationRequest request, string what, ClaimsPrincipal user) =>
        loggerFactory.CreateLogger("Panel.Rectificaciones").LogInformation(
            "Solicitud de rectificación {Solicitud} {Que} por la cuenta {Cuenta}.", request.Id, what, DirectoryEditing.AccountId(user));

    private static Task<RectificationRequest?> FindAsync(IQueryable<RectificationRequest> requests, int id, CancellationToken cancellationToken) =>
        RectificationTargets.Including(requests)
            .Include(r => r.Events)
            .SingleOrDefaultAsync(r => r.Id == id, cancellationToken);

    private static PanelRectificationTarget Target(RectificationRequest request)
    {
        var d = RectificationTargets.Describe(request);
        return new(d.Kind, d.RecordId, d.Ref, d.Subject, d.Date, d.Name, d.Excerpt, d.Status, d.IsDemo);
    }

    private static async Task<PanelRectification> ToPanelAsync(RectificationRequest request, MuninDbContext db, CancellationToken cancellationToken)
    {
        var accountIds = request.Events.Where(e => e.AccountId is not null).Select(e => e.AccountId!.Value).Distinct().ToList();
        var accounts = await db.Accounts.AsNoTracking()
            .Where(a => accountIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, a => a.Username, cancellationToken);
        var events = request.Events
            .OrderBy(e => e.Id)
            .Select(e => new PanelRectificationEvent(
                StatusName(e.Status), e.AccountId is { } account ? accounts[account] : null, e.Note, SessionAuthentication.AsUtc(e.CreatedAt)))
            .ToList();

        var open = request.Status is RectificationStatus.Received or RectificationStatus.InReview;
        return new PanelRectification(
            request.Id,
            StatusName(request.Status),
            Target(request),
            request.Reason,
            request.EvidenceUrl,
            request.Contact,
            request.EditorialNote,
            await AppliedAsync(request, db, cancellationToken),
            events,
            open ? await CandidatesAsync(request, db, cancellationToken) : [],
            request.Version,
            SessionAuthentication.AsUtc(request.CreatedAt),
            SessionAuthentication.AsUtc(request.UpdatedAt));
    }

    private static async Task<RectificationChange?> AppliedAsync(RectificationRequest request, MuninDbContext db, CancellationToken cancellationToken)
    {
        if (request.AppliedRevisionId is { } revisionId)
        {
            var r = await db.Revisions.AsNoTracking()
                .Where(x => x.Id == revisionId)
                .Select(x => new { x.Id, x.Action, x.Account.Username, x.Reason, x.CreatedAt })
                .SingleAsync(cancellationToken);
            return new RectificationChange(RevisionSource, r.Id, r.Action == RevisionAction.Retired ? "retired" : "corrected",
                r.Username, r.Reason, SessionAuthentication.AsUtc(r.CreatedAt));
        }

        if (request.AppliedPolicyRevisionId is { } policyRevisionId)
        {
            var r = await db.Set<PolicyRevision>().AsNoTracking()
                .Where(x => x.Id == policyRevisionId)
                .Join(db.Accounts, x => x.AccountId, a => a.Id, (x, a) => new { x.Id, x.Status, a.Username, x.Reason, x.ChangedAt })
                .SingleAsync(cancellationToken);
            return new RectificationChange(PolicyRevisionSource, r.Id, r.Status == StatementStatus.Retired ? "retired" : "corrected",
                r.Username, r.Reason, SessionAuthentication.AsUtc(r.ChangedAt));
        }

        return null;
    }

    /// <summary>El estado tal como lo ven el panel y su cliente.</summary>
    public static string StatusName(RectificationStatus status) => status switch
    {
        RectificationStatus.Received => "received",
        RectificationStatus.InReview => "in-review",
        RectificationStatus.Accepted => "accepted",
        RectificationStatus.Rejected => "rejected",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Estado de solicitud desconocido."),
    };

    private static IResult NotFound(int id) => Results.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "No encontrado",
        detail: $"No hay ninguna solicitud de rectificación con el id {id}.");
}

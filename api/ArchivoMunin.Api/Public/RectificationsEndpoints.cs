using System.Globalization;
using System.Threading.RateLimiting;
using ArchivoMunin.Api.Model;
using ArchivoMunin.Api.Panel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Public;

/// <summary>
/// De quién es el dato afectado: una persona, un partido o una institución (en un baremo), con su
/// enlace y su nombre.
/// </summary>
public sealed record RectificationSubject(string Kind, string Slug, string Name);

/// <summary>
/// El dato al que se refiere una solicitud de rectificación, tal como lo ve quien la envía:
/// <c>kind</c> y <c>ref</c> lo identifican; <c>date</c>, <c>name</c> y <c>excerpt</c> dependen del
/// tipo (la fecha de una cita, el tema de una posición, el concepto de un importe).
/// </summary>
public sealed record PublicRectificationTarget(
    string Kind,
    string Ref,
    RectificationSubject Subject,
    DateOnly? Date,
    string? Name,
    string? Excerpt,
    bool IsDemo);

/// <summary>
/// Lo que envía el formulario público. <c>website</c> es el campo trampa: una persona no lo ve y
/// lo deja vacío (D-43).
/// </summary>
public sealed record RectificationInput(
    string? Kind,
    string? Ref,
    string? Reason,
    string? EvidenceUrl,
    string? Contact,
    string? Website);

/// <summary>La respuesta a un envío: nada de lo enviado vuelve (D-43).</summary>
public sealed record RectificationReceipt(string Status);

/// <summary>
/// Los datos que admiten una solicitud de rectificación (T21, D-43) y cómo se describen. Solo los
/// que el panel sabe corregir o retirar: citas, posiciones, conceptos económicos, declaraciones de
/// bienes, personas y partidos.
/// </summary>
internal static class RectificationTargets
{
    public const string Statement = "statement";
    public const string Policy = "policy";
    public const string EconomicConcept = "economic-concept";
    public const string AssetDeclaration = "asset-declaration";
    public const string Person = "person";
    public const string Party = "party";

    /// <summary>Lo que se muestra de una cita o una posición: basta para reconocerla.</summary>
    private const int MaxExcerptLength = 280;

    public static readonly IReadOnlyList<string> Kinds = [Statement, Policy, EconomicConcept, AssetDeclaration, Person, Party];

    /// <summary>Si <paramref name="reference"/> tiene la forma que corresponde al tipo: un número o un enlace.</summary>
    public static bool IsValidRef(string kind, string reference) => kind is Person or Party
        ? Slugs.IsValid(reference)
        : int.TryParse(reference, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0;

    /// <summary>
    /// El dato si se ve en la web, con el mismo criterio que sus rutas públicas: publicado y, si
    /// depende de una persona o un partido, con ellos publicados. Null si no existe o no se ve:
    /// la respuesta es la misma, para no decir qué hay en borrador.
    /// </summary>
    public static async Task<PublicRectificationTarget?> FindVisibleAsync(
        MuninDbContext db, string kind, string reference, CancellationToken cancellationToken)
    {
        if (!IsValidRef(kind, reference))
        {
            return null;
        }

        int.TryParse(reference, NumberStyles.None, CultureInfo.InvariantCulture, out var id);
        switch (kind)
        {
            case Statement:
                var statement = await PublishedStatements.Query(db.Statements)
                    .Include(s => s.Person)
                    .SingleOrDefaultAsync(s => s.Id == id, cancellationToken);
                return statement is null ? null : ToPublic(Describe(statement));
            case Policy:
                var policy = await PolicyEndpoints.Query(db).AsNoTracking()
                    .SingleOrDefaultAsync(p => p.Id == id && p.Status == StatementStatus.Published, cancellationToken);
                return policy is null || !PolicyEndpoints.Eligible(policy) ? null : ToPublic(Describe(policy));
            case EconomicConcept:
                var concept = await db.EconomicConcepts.AsNoTracking()
                    .Include(c => c.Institution)
                    .Include(c => c.Position!).ThenInclude(p => p.Person)
                    .Where(c => c.Status == StatementStatus.Published
                        && (c.Nature == AmountNature.Scale || c.Position!.Person.Status == PublicationStatus.Published))
                    .SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
                return concept is null ? null : ToPublic(Describe(concept));
            case AssetDeclaration:
                var declaration = await db.AssetDeclarations.AsNoTracking()
                    .Include(d => d.Person)
                    .Where(d => d.Status == StatementStatus.Published && d.Person.Status == PublicationStatus.Published)
                    .SingleOrDefaultAsync(d => d.Id == id, cancellationToken);
                return declaration is null ? null : ToPublic(Describe(declaration));
            case Person:
                var person = await db.People.AsNoTracking()
                    .SingleOrDefaultAsync(p => p.Slug == reference && p.Status == PublicationStatus.Published, cancellationToken);
                return person is null ? null : ToPublic(Describe(person));
            case Party:
                var party = await db.Parties.AsNoTracking()
                    .SingleOrDefaultAsync(p => p.Slug == reference && p.Status == PublicationStatus.Published, cancellationToken);
                return party is null ? null : ToPublic(Describe(party));
            default:
                return null;
        }
    }

    /// <summary>
    /// Una solicitud nueva apuntando al dato. Se busca por id o enlace: el dato ya se ha comprobado
    /// visible con <see cref="FindVisibleAsync"/>.
    /// </summary>
    public static async Task<RectificationRequest> NewRequestAsync(
        MuninDbContext db, string kind, string reference, string reason, CancellationToken cancellationToken)
    {
        var request = new RectificationRequest { Reason = reason, Status = RectificationStatus.Received };
        int.TryParse(reference, NumberStyles.None, CultureInfo.InvariantCulture, out var id);
        switch (kind)
        {
            case Statement: request.StatementId = id; break;
            case Policy: request.PolicyId = id; break;
            case EconomicConcept: request.EconomicConceptId = id; break;
            case AssetDeclaration: request.AssetDeclarationId = id; break;
            case Person:
                request.PersonId = await db.People.Where(p => p.Slug == reference).Select(p => p.Id).SingleAsync(cancellationToken);
                break;
            default:
                request.PartyId = await db.Parties.Where(p => p.Slug == reference).Select(p => p.Id).SingleAsync(cancellationToken);
                break;
        }

        return request;
    }

    /// <summary>
    /// La descripción del dato de una solicitud, en cualquier estado: el panel la ve también si el
    /// dato se ha retirado. Necesita cargados el dato y lo que <see cref="Including"/> trae.
    /// </summary>
    public static Described Describe(RectificationRequest request) =>
        request.Statement is { } statement ? Describe(statement)
        : request.Policy is { } policy ? Describe(policy)
        : request.EconomicConcept is { } concept ? Describe(concept)
        : request.AssetDeclaration is { } declaration ? Describe(declaration)
        : request.Person is { } person ? Describe(person)
        : request.Party is { } party ? Describe(party)
        : throw new InvalidOperationException($"La solicitud {request.Id} no trae cargado su dato.");

    /// <summary>Las solicitudes con su dato y lo que hace falta para describirlo.</summary>
    public static IQueryable<RectificationRequest> Including(IQueryable<RectificationRequest> requests) => requests
        .Include(r => r.Statement!).ThenInclude(s => s.Person)
        .Include(r => r.Policy!).ThenInclude(p => p.Topic)
        .Include(r => r.Policy!).ThenInclude(p => p.Party)
        .Include(r => r.Policy!).ThenInclude(p => p.Statement!).ThenInclude(s => s.Person)
        .Include(r => r.Policy!).ThenInclude(p => p.Vote!).ThenInclude(v => v.Position).ThenInclude(x => x.Person)
        .Include(r => r.EconomicConcept!).ThenInclude(c => c.Institution)
        .Include(r => r.EconomicConcept!).ThenInclude(c => c.Position!).ThenInclude(p => p.Person)
        .Include(r => r.AssetDeclaration!).ThenInclude(d => d.Person)
        .Include(r => r.Person)
        .Include(r => r.Party)
        .AsSplitQuery();

    /// <summary>El dato descrito, con el id de su registro y su estado, que solo ve el panel.</summary>
    internal sealed record Described(
        string Kind,
        int RecordId,
        string Ref,
        RectificationSubject Subject,
        DateOnly? Date,
        string? Name,
        string? Excerpt,
        string Status,
        bool IsDemo);

    public static PublicRectificationTarget ToPublic(Described d) =>
        new(d.Kind, d.Ref, d.Subject, d.Date, d.Name, d.Excerpt, d.IsDemo);

    private static Described Describe(Statement s) => new(
        Statement, s.Id, Id(s.Id), OfPerson(s.Person), s.StatedOn, null, Excerpt(s.Text),
        DirectoryEditing.StatusName(s.Status), s.IsDemo);

    private static Described Describe(Policy p)
    {
        var person = p.Statement?.Person ?? p.Vote?.Position.Person;
        var subject = p.Party is { } party ? OfParty(party) : person is not null ? OfPerson(person) : new RectificationSubject(Person, "", "");
        return new(Policy, p.Id, Id(p.Id), subject, p.StartsOn, p.Topic.Name, Excerpt(p.Summary),
            DirectoryEditing.StatusName(p.Status), p.Party?.IsDemo ?? person?.IsDemo ?? false);
    }

    private static Described Describe(EconomicConcept c)
    {
        var subject = c.Position?.Person is { } person
            ? OfPerson(person)
            : new RectificationSubject("institution", c.Institution?.Slug ?? "", c.Institution?.Name ?? "");
        return new(EconomicConcept, c.Id, Id(c.Id), subject, c.StartsOn, c.Name, null,
            DirectoryEditing.StatusName(c.Status), c.IsDemo);
    }

    private static Described Describe(AssetDeclaration d) => new(
        AssetDeclaration, d.Id, Id(d.Id), OfPerson(d.Person), d.DeclaredOn, null, null,
        DirectoryEditing.StatusName(d.Status), d.IsDemo);

    private static Described Describe(Person p) => new(
        Person, p.Id, p.Slug, OfPerson(p), null, null, null, DirectoryEditing.StatusName(p.Status), p.IsDemo);

    private static Described Describe(Party p) => new(
        Party, p.Id, p.Slug, OfParty(p), null, null, null, DirectoryEditing.StatusName(p.Status), p.IsDemo);

    private static RectificationSubject OfPerson(Person p) => new(Person, p.Slug, p.FullName);

    private static RectificationSubject OfParty(Party p) => new(Party, p.Slug, p.Name);

    private static string Id(int id) => id.ToString(CultureInfo.InvariantCulture);

    private static string Excerpt(string text) =>
        text.Length <= MaxExcerptLength ? text : string.Concat(text.AsSpan(0, MaxExcerptLength).TrimEnd(), "…");
}

/// <summary>
/// La vía pública de rectificación (T21, D-43): describir el dato afectado y recibir una
/// solicitud. Es la única escritura sin sesión además de entrar: se abre con
/// <c>AllowAnonymousWrite</c>, con un límite de tamaño, otro de frecuencia y un campo trampa.
/// </summary>
public static class RectificationsEndpoints
{
    /// <summary>El nombre de la política de frecuencia de <c>POST /rectifications</c>.</summary>
    public const string RateLimitPolicy = "rectificaciones";

    /// <summary>Envíos admitidos por dirección de origen y ventana (D-43).</summary>
    public const int PermitsPerWindow = 20;

    public static readonly TimeSpan Window = TimeSpan.FromHours(1);

    /// <summary>Un envío cabe de sobra en 8 KB: motivo, URL y contacto.</summary>
    public const long MaxBodyBytes = 8 * 1024;

    public const int MaxReasonLength = 2000;
    public const int MaxContactLength = 200;

    /// <summary>
    /// La política de frecuencia: <see cref="PermitsPerWindow"/> envíos por dirección de origen
    /// cada <see cref="Window"/>. Detrás de la web todas las peticiones llegan desde ella, así
    /// que el límite es en la práctica para toda la web (D-43). Un rechazo es 429 con
    /// <c>Retry-After</c>.
    /// </summary>
    public static IServiceCollection AddRectificationRateLimit(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(RateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "sin-direccion",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = PermitsPerWindow, Window = Window, QueueLimit = 0 }));
            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }

                await Results.Problem(
                        statusCode: StatusCodes.Status429TooManyRequests,
                        title: "Demasiadas solicitudes",
                        detail: "Se han recibido demasiadas solicitudes de rectificación en poco tiempo. Inténtalo de nuevo más tarde.")
                    .ExecuteAsync(context.HttpContext);
            };
        });

    public static void MapPublicRectifications(this RouteGroupBuilder publicRoutes)
    {
        publicRoutes.MapGet("/rectifications/target", Target);
        publicRoutes.MapPost("/rectifications", Submit)
            .AllowAnonymousWrite()
            .RequireRateLimiting(RateLimitPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(MaxBodyBytes));
    }

    /// <summary>El dato que se quiere rectificar, si se ve en la web. 404 si no.</summary>
    private static async Task<IResult> Target(string? kind, string? @ref, MuninDbContext db, CancellationToken cancellationToken)
    {
        if (kind is null || !RectificationTargets.Kinds.Contains(kind) || @ref is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Filtro no válido",
                detail: $"Indica «kind» ({string.Join(", ", RectificationTargets.Kinds)}) y «ref», el número o el enlace del dato.");
        }

        var target = await RectificationTargets.FindVisibleAsync(db, kind, @ref, cancellationToken);
        return target is null ? NotVisible() : Results.Ok(target);
    }

    /// <summary>
    /// Recibe una solicitud: 202 sin devolver nada de lo enviado. Con el campo trampa relleno,
    /// responde igual y no guarda nada.
    /// </summary>
    private static async Task<IResult> Submit(
        RectificationInput? input, MuninDbContext db, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("Rectificaciones");
        if (!string.IsNullOrEmpty(input?.Website))
        {
            logger.LogInformation("Solicitud de rectificación descartada: trae relleno el campo trampa.");
            return Received();
        }

        var errors = new FormErrors();
        var kind = input?.Kind?.Trim();
        var reference = input?.Ref?.Trim();
        if (kind is null || !RectificationTargets.Kinds.Contains(kind) || reference is null
            || !RectificationTargets.IsValidRef(kind, reference))
        {
            errors.Add("target", "No se sabe a qué dato se refiere la solicitud: vuelve a abrirla desde el enlace del dato.");
        }

        var reason = DirectoryEditing.ReadParagraph(
            errors, "reason", input?.Reason, MaxReasonLength, "El motivo", "Explica qué está mal en el dato y por qué.");
        var evidence = DirectoryEditing.ReadText(
            errors, "evidenceUrl", input?.EvidenceUrl, DirectoryEditing.MaxUrlLength, "La URL de la evidencia", null);
        if (evidence is not null && !DirectoryEditing.IsWebAddress(evidence))
        {
            errors.Add("evidenceUrl", "La URL de la evidencia tiene que ser una dirección completa que empiece por https:// o http://, sin espacios y sin usuario delante del servidor.");
        }

        var contact = DirectoryEditing.ReadText(errors, "contact", input?.Contact, MaxContactLength, "El contacto", null);
        if (errors.HasAny)
        {
            return errors.ToResult();
        }

        if (await RectificationTargets.FindVisibleAsync(db, kind!, reference!, cancellationToken) is null)
        {
            return NotVisible();
        }

        var request = await RectificationTargets.NewRequestAsync(db, kind!, reference!, reason!, cancellationToken);
        request.EvidenceUrl = evidence;
        request.Contact = contact;
        request.Events.Add(new RectificationEvent { Status = RectificationStatus.Received });
        db.RectificationRequests.Add(request);
        await db.SaveChangesAsync(cancellationToken);

        // Ni el texto ni el contacto van al registro (D-43).
        logger.LogInformation(
            "Solicitud de rectificación {Solicitud} recibida sobre {Tipo} {Dato}.", request.Id, kind, reference);
        return Received();
    }

    private static IResult Received() =>
        Results.Json(new RectificationReceipt("received"), statusCode: StatusCodes.Status202Accepted);

    private static IResult NotVisible() => Results.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "No encontrado",
        detail: "Ese dato no existe o no está publicado.");
}

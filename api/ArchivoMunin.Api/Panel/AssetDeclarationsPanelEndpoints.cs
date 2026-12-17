using System.Security.Claims;
using ArchivoMunin.Api.Model;
using ArchivoMunin.Api.Public;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Panel;

/// <summary>Lo que envía el panel al publicar o retirar una declaración: la versión que leyó y, al retirar, el motivo.</summary>
public sealed record AssetDeclarationStateInput(int? Version, string? Reason);

/// <summary>La persona de una declaración, con su estado: una persona en borrador no se ve en la web.</summary>
public sealed record PanelAssetPerson(int Id, string Slug, string FullName, string Status);

/// <summary>Una declaración de bienes en la lista del panel.</summary>
public sealed record PanelAssetDeclarationSummary(
    int Id,
    PanelAssetPerson Person,
    DateOnly DeclaredOn,
    string? Reason,
    string SourceUrl,
    int ItemCount,
    string Status,
    bool IsDemo,
    int Version);

/// <summary>Una declaración de bienes en el panel, con sus partidas, su fuente y su historial.</summary>
public sealed record PanelAssetDeclaration(
    int Id,
    PanelAssetPerson Person,
    DateOnly DeclaredOn,
    string? Reason,
    PanelSource Source,
    string? Reference,
    IReadOnlyList<PublicAssetItem> Items,
    string Status,
    bool IsDemo,
    int Version,
    IReadOnlyList<PanelRevision> Revisions);

/// <summary>
/// El panel de las declaraciones de bienes (T20): verlas, publicarlas y retirarlas con un motivo.
/// Llegan como borradores con <c>cargar-bienes</c>, desde un lote revisado; el panel no las crea
/// ni cambia sus partidas. Como los conceptos económicos (D-39), la versión es el control de
/// concurrencia y cada cambio queda en el historial con su cuenta. Exigen sesión (D-23).
/// </summary>
public static class AssetDeclarationsPanelEndpoints
{
    private const string Record = "esta declaración";

    public static void MapPanelAssetDeclarations(this IEndpointRouteBuilder app)
    {
        var declarations = app.MapGroup("/panel/asset-declarations")
            .WithMetadata(new RequestSizeLimitAttribute(DirectoryEditing.MaxBodyBytes));
        declarations.MapGet("", List);
        declarations.MapGet("/{id:int}", Get);
        declarations.MapPost("/{id:int}/publish", Publish);
        declarations.MapPost("/{id:int}/retire", Retire);
    }

    private static async Task<IResult> List(MuninDbContext db, CancellationToken cancellationToken)
    {
        var rows = await db.AssetDeclarations.AsNoTracking()
            .OrderBy(d => d.Person.FullName)
            .ThenByDescending(d => d.DeclaredOn)
            .Select(d => new
            {
                d.Id,
                PersonId = d.Person.Id,
                d.Person.Slug,
                d.Person.FullName,
                PersonStatus = d.Person.Status,
                d.DeclaredOn,
                d.Reason,
                d.Source.Url,
                ItemCount = d.Items.Count,
                d.Status,
                d.IsDemo,
                d.Version,
            })
            .ToListAsync(cancellationToken);

        return Results.Ok(rows.Select(r => new PanelAssetDeclarationSummary(
            r.Id,
            new PanelAssetPerson(r.PersonId, r.Slug, r.FullName, DirectoryEditing.StatusName(r.PersonStatus)),
            r.DeclaredOn,
            AssetDeclarationText.ReasonName(r.Reason),
            r.Url,
            r.ItemCount,
            DirectoryEditing.StatusName(r.Status),
            r.IsDemo,
            r.Version)));
    }

    private static async Task<IResult> Get(int id, MuninDbContext db, CancellationToken cancellationToken)
    {
        var declaration = await FindAsync(db.AssetDeclarations.AsNoTracking(), id, cancellationToken);
        return declaration is null ? NotFound(id) : Results.Ok(await ToPanelAsync(declaration, db, cancellationToken));
    }

    /// <summary>
    /// Publica la declaración. Hace falta una fuente que no sea de demostración, como en los
    /// conceptos económicos (D-39). Sobre una publicada, no cambia nada; una retirada no vuelve.
    /// </summary>
    private static async Task<IResult> Publish(
        int id, AssetDeclarationStateInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var declaration = await FindAsync(db.AssetDeclarations, id, cancellationToken);
        if (declaration is null)
        {
            return NotFound(id);
        }

        if (declaration.Status == StatementStatus.Retired)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "La declaración está retirada",
                detail: $"La declaración {id} está retirada: no se vuelve a publicar.");
        }

        if (CheckVersion(input?.Version, declaration) is { } stale)
        {
            return stale;
        }

        if (declaration.Status == StatementStatus.Published)
        {
            return Results.Ok(await ToPanelAsync(declaration, db, cancellationToken));
        }

        if (declaration.Source.IsDemo)
        {
            var errors = new FormErrors();
            errors.Add("source", "Para publicar una declaración hace falta una fuente que no sea de demostración.");
            return errors.ToResult();
        }

        var before = Revisions.Of(declaration);
        declaration.Status = StatementStatus.Published;
        declaration.Version++;
        Revisions.Add(db, user, declaration, RevisionAction.Published, Revisions.Changes(before, Revisions.Of(declaration))!, null);
        if (await TrySaveAsync(db, cancellationToken) is { } conflict)
        {
            return conflict;
        }

        loggerFactory.CreateLogger("Panel.Bienes").LogInformation(
            "Declaración de bienes {Declaracion} publicada por la cuenta {Cuenta}.", declaration.Id, DirectoryEditing.AccountId(user));
        return Results.Ok(await ToPanelAsync(declaration, db, cancellationToken));
    }

    /// <summary>Retira la declaración con un motivo: deja de verse en la web. No tiene vuelta atrás.</summary>
    private static async Task<IResult> Retire(
        int id, AssetDeclarationStateInput? input, MuninDbContext db, ClaimsPrincipal user, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var declaration = await FindAsync(db.AssetDeclarations, id, cancellationToken);
        if (declaration is null)
        {
            return NotFound(id);
        }

        if (declaration.Status == StatementStatus.Retired)
        {
            return Results.Ok(await ToPanelAsync(declaration, db, cancellationToken));
        }

        if (CheckVersion(input?.Version, declaration) is { } stale)
        {
            return stale;
        }

        var errors = new FormErrors();
        var reason = Revisions.ReadReason(errors, input?.Reason);
        if (!errors.HasAny && reason is null)
        {
            errors.Add("reason", "Para retirar una declaración hace falta el motivo: queda en el historial.");
        }

        if (errors.HasAny)
        {
            return errors.ToResult();
        }

        var before = Revisions.Of(declaration);
        declaration.Status = StatementStatus.Retired;
        declaration.Version++;
        Revisions.Add(db, user, declaration, RevisionAction.Retired, Revisions.Changes(before, Revisions.Of(declaration))!, reason);
        if (await TrySaveAsync(db, cancellationToken) is { } conflict)
        {
            return conflict;
        }

        loggerFactory.CreateLogger("Panel.Bienes").LogInformation(
            "Declaración de bienes {Declaracion} retirada por la cuenta {Cuenta}.", declaration.Id, DirectoryEditing.AccountId(user));
        return Results.Ok(await ToPanelAsync(declaration, db, cancellationToken));
    }

    /// <summary>Sin versión, 400; con otra versión que la actual, 409: alguien la ha cambiado mientras tanto.</summary>
    private static IResult? CheckVersion(int? version, AssetDeclaration declaration)
    {
        if (version is null)
        {
            var errors = new FormErrors();
            errors.Add("version", "Falta la versión que leyó el panel. Vuelve a abrirlo.");
            return errors.ToResult();
        }

        return version == declaration.Version ? null : DirectoryEditing.Conflict(Record);
    }

    private static async Task<IResult?> TrySaveAsync(MuninDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            return DirectoryEditing.Conflict(Record);
        }
    }

    private static Task<AssetDeclaration?> FindAsync(IQueryable<AssetDeclaration> declarations, int id, CancellationToken cancellationToken) =>
        declarations
            .Include(d => d.Person)
            .Include(d => d.Source)
            .Include(d => d.Items)
            .SingleOrDefaultAsync(d => d.Id == id, cancellationToken);

    private static async Task<PanelAssetDeclaration> ToPanelAsync(AssetDeclaration d, MuninDbContext db, CancellationToken cancellationToken) => new(
        d.Id,
        new PanelAssetPerson(d.Person.Id, d.Person.Slug, d.Person.FullName, DirectoryEditing.StatusName(d.Person.Status)),
        d.DeclaredOn,
        AssetDeclarationText.ReasonName(d.Reason),
        PanelSource.From(d.Source)!,
        d.Reference,
        d.Items.OrderBy(i => i.Position).Select(i => new PublicAssetItem(
            i.Position,
            AssetDeclarationText.CategoryName(i.Category),
            AssetDeclarationText.RightName(i.OwnershipRight),
            i.SharePercent,
            AssetDeclarationText.ValueStatusName(i.ValueStatus),
            i.Value,
            i.Currency,
            i.Reference)).ToList(),
        DirectoryEditing.StatusName(d.Status),
        d.IsDemo,
        d.Version,
        await Revisions.LoadAsync(db.Revisions.Where(r => r.AssetDeclarationId == d.Id), cancellationToken));

    private static IResult NotFound(int id) => Results.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "No encontrada",
        detail: $"No hay ninguna declaración de bienes con el id {id}.");
}

using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Public;

/// <summary>
/// Una partida publicada de una declaración de bienes (T20, D-41). <c>valueStatus</c> es
/// «reported» (la fuente da la cifra) o «notStated» (no consta): entonces <c>value</c> y
/// <c>currency</c> son null, nunca 0. No lleva direcciones, situación, matrículas, entidades ni
/// otros identificadores: el esquema no los guarda.
/// </summary>
public sealed record PublicAssetItem(
    int Position,
    string Category,
    string? OwnershipRight,
    decimal? SharePercent,
    string ValueStatus,
    decimal? Value,
    string? Currency,
    string? Reference);

/// <summary>
/// Una declaración de bienes publicada: la fecha del documento, el motivo si consta («start»,
/// «change» o «end»), la fuente oficial y sus partidas en el orden del documento.
/// </summary>
public sealed record PublicAssetDeclaration(
    int Id,
    DateOnly DeclaredOn,
    string? Reason,
    PublicSource Source,
    string? Reference,
    bool IsDemo,
    IReadOnlyList<PublicAssetItem> Items);

/// <summary>Los nombres de los valores de una declaración de bienes tal como los dan la API y el panel.</summary>
public static class AssetDeclarationText
{
    public static string? ReasonName(AssetDeclarationReason? reason) => reason switch
    {
        null => null,
        AssetDeclarationReason.Start => "start",
        AssetDeclarationReason.Change => "change",
        AssetDeclarationReason.End => "end",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Motivo desconocido."),
    };

    public static string CategoryName(AssetCategory category) => category switch
    {
        AssetCategory.RealEstate => "realEstate",
        AssetCategory.Deposits => "deposits",
        AssetCategory.Securities => "securities",
        AssetCategory.Vehicles => "vehicles",
        AssetCategory.Debts => "debts",
        AssetCategory.Other => "other",
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Categoría desconocida."),
    };

    public static string? RightName(AssetRight? right) => right switch
    {
        null => null,
        AssetRight.FullOwnership => "fullOwnership",
        AssetRight.BareOwnership => "bareOwnership",
        AssetRight.Usufruct => "usufruct",
        AssetRight.Other => "other",
        _ => throw new ArgumentOutOfRangeException(nameof(right), right, "Derecho desconocido."),
    };

    public static string ValueStatusName(AssetValueStatus status) => status switch
    {
        AssetValueStatus.Reported => "reported",
        AssetValueStatus.NotStated => "notStated",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Estado del valor desconocido."),
    };
}

/// <summary>
/// La lectura pública de las declaraciones de bienes de una persona publicada (T20). Solo las
/// publicadas, de la más reciente a la más antigua. No suma partidas ni calcula patrimonio: cada
/// partida es lo que da su documento en su fecha.
/// </summary>
public static class AssetDeclarationsEndpoints
{
    public static void MapPublicAssetDeclarations(this IEndpointRouteBuilder app) =>
        app.MapGet("/asset-declarations", List);

    private static async Task<IResult> List(string? person, MuninDbContext db, CancellationToken cancellationToken)
    {
        person = StatementsEndpoints.Blank(person);
        if (person is null || !Slugs.IsValid(person))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Filtro no válido",
                detail: "Indica «person» con el enlace de una persona.");
        }

        var rows = await db.AssetDeclarations.AsNoTracking()
            .Where(d => d.Status == StatementStatus.Published
                && d.Person.Slug == person
                && d.Person.Status == PublicationStatus.Published)
            .OrderByDescending(d => d.DeclaredOn)
            .Select(d => new
            {
                d.Id,
                d.DeclaredOn,
                d.Reason,
                Source = new PublicSource(
                    d.Source.Url, d.Source.Title, d.Source.Publisher, d.Source.PublishedOn,
                    d.Source.AccessedOn, d.Source.LastUpdatedOn, d.Source.IsDemo),
                d.Reference,
                d.IsDemo,
                Items = d.Items
                    .OrderBy(i => i.Position)
                    .Select(i => new { i.Position, i.Category, i.OwnershipRight, i.SharePercent, i.ValueStatus, i.Value, i.Currency, i.Reference })
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        return Results.Ok(rows.Select(d => new PublicAssetDeclaration(
            d.Id,
            d.DeclaredOn,
            AssetDeclarationText.ReasonName(d.Reason),
            d.Source,
            d.Reference,
            d.IsDemo,
            d.Items.Select(i => new PublicAssetItem(
                i.Position,
                AssetDeclarationText.CategoryName(i.Category),
                AssetDeclarationText.RightName(i.OwnershipRight),
                i.SharePercent,
                AssetDeclarationText.ValueStatusName(i.ValueStatus),
                i.Value,
                i.Currency,
                i.Reference)).ToList())));
    }
}

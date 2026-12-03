using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Public;

/// <summary>Un tema del catálogo con el que se etiquetan las declaraciones.</summary>
public sealed record PublicTopic(
    string Slug,
    string Name);

/// <summary>Rutas públicas del catálogo de temas.</summary>
public static class TopicsEndpoints
{
    public static void MapPublicTopics(this IEndpointRouteBuilder app)
    {
        app.MapGet("/topics", ListTopics);
    }

    /// <summary>Todos los temas del catálogo, por orden alfabético.</summary>
    private static async Task<IResult> ListTopics(MuninDbContext db, CancellationToken cancellationToken)
    {
        var topics = await db.Topics
            .AsNoTracking()
            .OrderBy(t => EF.Functions.Collate(t.Name, Ordering.Spanish))
            .ThenBy(t => t.Slug)
            .Select(t => new PublicTopic(t.Slug, t.Name))
            .ToListAsync(cancellationToken);
        return Results.Ok(topics);
    }
}

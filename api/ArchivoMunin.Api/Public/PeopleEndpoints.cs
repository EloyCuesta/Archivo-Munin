using System.Text.RegularExpressions;
using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Public;

/// <summary>La fuente de una declaración, tal como se publica.</summary>
public sealed record PublicSource(
    string Url,
    string Title,
    string? Publisher,
    DateOnly? PublishedOn,
    DateOnly AccessedOn,
    bool IsDemo);

/// <summary>Una declaración publicada: la cita, cuándo se dijo, dónde está en la fuente y la fuente.</summary>
public sealed record PublicStatement(
    int Id,
    string Text,
    DateOnly StatedOn,
    string? Reference,
    bool IsDemo,
    PublicSource Source);

/// <summary>La ficha pública de una persona. Solo incluye lo publicado.</summary>
public sealed record PublicPerson(
    string Slug,
    string FullName,
    bool IsDemo,
    IReadOnlyList<PublicStatement> Statements);

/// <summary>Rutas públicas de personas. No devuelven borradores ni datos internos.</summary>
public static partial class PeopleEndpoints
{
    // Los slugs válidos: minúsculas, dígitos y guiones, como los que se guardan.
    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex SlugPattern();

    public static void MapPublicPeople(this IEndpointRouteBuilder app)
    {
        app.MapGet("/people/{slug}", GetPerson);
    }

    private static async Task<IResult> GetPerson(string slug, MuninDbContext db, CancellationToken cancellationToken)
    {
        if (slug.Length > 120 || !SlugPattern().IsMatch(slug))
        {
            return NotFound(slug);
        }

        var person = await db.People
            .AsNoTracking()
            .Where(p => p.Slug == slug)
            .Select(p => new PublicPerson(
                p.Slug,
                p.FullName,
                p.IsDemo,
                p.Statements
                    .Where(s => s.Status == StatementStatus.Published && s.Source != null)
                    .OrderByDescending(s => s.StatedOn)
                    .ThenBy(s => s.Id)
                    .Select(s => new PublicStatement(
                        s.Id,
                        s.Text,
                        s.StatedOn,
                        s.Reference,
                        s.IsDemo,
                        new PublicSource(
                            s.Source!.Url,
                            s.Source.Title,
                            s.Source.Publisher,
                            s.Source.PublishedOn,
                            s.Source.AccessedOn,
                            s.Source.IsDemo)))
                    .ToList()))
            .SingleOrDefaultAsync(cancellationToken);

        return person is null ? NotFound(slug) : Results.Ok(person);
    }

    private static IResult NotFound(string slug) => Results.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "No encontrado",
        detail: $"No hay ninguna persona con el identificador «{slug}».");
}

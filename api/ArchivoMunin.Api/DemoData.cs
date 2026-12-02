using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api;

/// <summary>Cuántas filas hay en cada tabla después de cargar la demo.</summary>
internal sealed record TableCounts(
    int Parties,
    int People,
    int Sources,
    int Statements,
    int PublishedStatements,
    int DraftStatements,
    int DemoRows)
{
    public override string ToString() =>
        $"partidos {Parties}, personas {People}, fuentes {Sources}, declaraciones {Statements} " +
        $"(publicadas: {PublishedStatements}, en borrador: {DraftStatements}); filas de demo: {DemoRows}";
}

/// <summary>
/// Datos ficticios de demostración, marcados con IsDemo. La carga se puede repetir:
/// busca cada registro por su clave natural (slug, URL o texto) y lo actualiza en
/// lugar de duplicarlo.
/// </summary>
internal static class DemoData
{
    private const string PartySlug = "partido-demo";
    private const string PersonSlug = "persona-demo";
    private const string SourceUrl = "https://example.org/demo/diario-de-sesiones-ficticio";

    private static readonly (string Text, DateOnly StatedOn, string Reference, StatementStatus Status)[] DemoStatements =
    [
        ("Cita de ejemplo (demo): este texto es ficticio y sirve para probar la ficha pública.",
            new DateOnly(2026, 1, 15), "Página 12 (referencia de ejemplo)", StatementStatus.Published),
        ("Borrador de ejemplo (demo): este texto ficticio no debe aparecer en la web pública.",
            new DateOnly(2026, 1, 20), "Minuto 01:23:45 (referencia de ejemplo)", StatementStatus.Draft),
    ];

    public static async Task<TableCounts> LoadAsync(MuninDbContext db, CancellationToken cancellationToken = default)
    {
        var party = await db.Parties.SingleOrDefaultAsync(p => p.Slug == PartySlug, cancellationToken);
        if (party is null)
        {
            party = new Party { Slug = PartySlug, Name = "" };
            db.Parties.Add(party);
        }
        party.Name = "Partido Demo (ficticio)";
        party.ShortName = "DEMO";
        party.IsDemo = true;

        var person = await db.People.SingleOrDefaultAsync(p => p.Slug == PersonSlug, cancellationToken);
        if (person is null)
        {
            person = new Person { Slug = PersonSlug, FullName = "" };
            db.People.Add(person);
        }
        person.FullName = "Persona Demo (ficticia)";
        person.IsDemo = true;

        var source = await db.Sources.SingleOrDefaultAsync(s => s.Url == SourceUrl, cancellationToken);
        if (source is null)
        {
            source = new Source { Url = SourceUrl, Title = "" };
            db.Sources.Add(source);
        }
        source.Title = "Diario de Sesiones de ejemplo (demo, documento ficticio)";
        source.Publisher = "Fuente de ejemplo (demo)";
        source.PublishedOn = new DateOnly(2026, 1, 15);
        source.AccessedOn = new DateOnly(2026, 12, 2);
        source.IsDemo = true;

        foreach (var demo in DemoStatements)
        {
            var statement = person.Id == 0
                ? null
                : await db.Statements.SingleOrDefaultAsync(
                    s => s.PersonId == person.Id && s.IsDemo && s.Text == demo.Text, cancellationToken);
            if (statement is null)
            {
                statement = new Statement { Text = demo.Text, Person = person };
                db.Statements.Add(statement);
            }
            statement.Source = source;
            statement.StatedOn = demo.StatedOn;
            statement.Reference = demo.Reference;
            statement.Status = demo.Status;
            statement.IsDemo = true;
        }

        // Un solo SaveChanges: la carga entra entera o no entra.
        await db.SaveChangesAsync(cancellationToken);

        var demoRows =
            await db.Parties.CountAsync(p => p.IsDemo, cancellationToken) +
            await db.People.CountAsync(p => p.IsDemo, cancellationToken) +
            await db.Sources.CountAsync(s => s.IsDemo, cancellationToken) +
            await db.Statements.CountAsync(s => s.IsDemo, cancellationToken);

        return new TableCounts(
            await db.Parties.CountAsync(cancellationToken),
            await db.People.CountAsync(cancellationToken),
            await db.Sources.CountAsync(cancellationToken),
            await db.Statements.CountAsync(cancellationToken),
            await db.Statements.CountAsync(s => s.Status == StatementStatus.Published, cancellationToken),
            await db.Statements.CountAsync(s => s.Status == StatementStatus.Draft, cancellationToken),
            demoRows);
    }
}

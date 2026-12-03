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
    int Institutions,
    int Legislatures,
    int ParliamentaryGroups,
    int Positions,
    int Memberships,
    int DemoRows)
{
    public override string ToString() =>
        $"partidos {Parties}, personas {People}, fuentes {Sources}, declaraciones {Statements} " +
        $"(publicadas: {PublishedStatements}, en borrador: {DraftStatements}), instituciones {Institutions}, " +
        $"legislaturas {Legislatures}, grupos parlamentarios {ParliamentaryGroups}, cargos {Positions}, " +
        $"pertenencias {Memberships}; filas de demo: {DemoRows}";
}

/// <summary>
/// Datos ficticios de demostración, marcados con IsDemo. La carga se puede repetir:
/// busca cada registro por su clave natural (slug, URL, nombre o texto) y lo actualiza
/// en lugar de duplicarlo.
/// </summary>
internal static class DemoData
{
    private const string PartySlug = "partido-demo";
    private const string PersonSlug = "persona-demo";
    private const string InstitutionSlug = "asamblea-demo";

    private const string FirstDiaryUrl = "https://example.org/demo/diario-de-sesiones-ficticio";
    private const string SecondDiaryUrl = "https://example.org/demo/diario-de-sesiones-ficticio-2";
    private const string RegistryUrl = "https://example.org/demo/registro-de-diputados-ficticio";

    // La Persona Demo cambia de grupo el 1 de marzo de 2026: la cita del 15 de enero
    // conserva el Grupo Demo Uno y la del 10 de marzo ya es del Grupo Demo Dos.
    private static readonly (string Text, DateOnly StatedOn, string Reference, StatementStatus Status, string SourceUrl)[] DemoStatements =
    [
        ("Cita de ejemplo (demo): este texto es ficticio y sirve para probar la ficha pública.",
            new DateOnly(2026, 1, 15), "Página 12 (referencia de ejemplo)", StatementStatus.Published, FirstDiaryUrl),
        ("Borrador de ejemplo (demo): este texto ficticio no debe aparecer en la web pública.",
            new DateOnly(2026, 1, 20), "Minuto 01:23:45 (referencia de ejemplo)", StatementStatus.Draft, FirstDiaryUrl),
        ("Segunda cita de ejemplo (demo): este texto ficticio es posterior al cambio de grupo parlamentario.",
            new DateOnly(2026, 3, 10), "Página 7 (referencia de ejemplo)", StatementStatus.Published, SecondDiaryUrl),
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

        var sources = new Dictionary<string, Source>
        {
            [FirstDiaryUrl] = await UpsertSourceAsync(db, FirstDiaryUrl,
                "Diario de Sesiones de ejemplo (demo, documento ficticio)", "Fuente de ejemplo (demo)",
                new DateOnly(2026, 1, 15), new DateOnly(2026, 12, 2), cancellationToken),
            [SecondDiaryUrl] = await UpsertSourceAsync(db, SecondDiaryUrl,
                "Diario de Sesiones de ejemplo n.º 2 (demo, documento ficticio)", "Fuente de ejemplo (demo)",
                new DateOnly(2026, 3, 10), new DateOnly(2026, 12, 3), cancellationToken),
            [RegistryUrl] = await UpsertSourceAsync(db, RegistryUrl,
                "Registro de diputados de ejemplo (demo, documento ficticio)", "Asamblea Demo (ficticia)",
                null, new DateOnly(2026, 12, 3), cancellationToken),
        };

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
            statement.Source = sources[demo.SourceUrl];
            statement.StatedOn = demo.StatedOn;
            statement.Reference = demo.Reference;
            statement.Status = demo.Status;
            statement.IsDemo = true;
        }

        var institution = await db.Institutions.SingleOrDefaultAsync(i => i.Slug == InstitutionSlug, cancellationToken);
        if (institution is null)
        {
            institution = new Institution { Slug = InstitutionSlug, Name = "" };
            db.Institutions.Add(institution);
        }
        institution.Name = "Asamblea Demo (ficticia)";
        institution.ShortName = "Asamblea Demo";
        institution.IsDemo = true;

        var firstLegislature = await UpsertLegislatureAsync(db, institution, "I legislatura (demo)",
            new DateOnly(2025, 1, 13), new DateOnly(2026, 1, 9), cancellationToken);
        var secondLegislature = await UpsertLegislatureAsync(db, institution, "II legislatura (demo)",
            new DateOnly(2026, 1, 10), null, cancellationToken);

        var firstGroup = await UpsertGroupAsync(db, secondLegislature, "Grupo Demo Uno (ficticio)", "GDU (demo)", cancellationToken);
        var secondGroup = await UpsertGroupAsync(db, secondLegislature, "Grupo Demo Dos (ficticio)", "GDD (demo)", cancellationToken);

        var registry = sources[RegistryUrl];

        // Dos cargos de la misma persona, uno en cada legislatura.
        await UpsertPositionAsync(db, person, firstLegislature, "Diputada (demo)",
            new DateOnly(2025, 1, 13), new DateOnly(2026, 1, 9), registry, "Sección I (referencia de ejemplo)", cancellationToken);
        await UpsertPositionAsync(db, person, secondLegislature, "Diputada (demo)",
            new DateOnly(2026, 1, 10), null, registry, "Sección II (referencia de ejemplo)", cancellationToken);

        // El partido desde el primer cargo (lo acredita la fuente del cargo) y dos grupos
        // sucesivos en la II legislatura.
        await UpsertMembershipAsync(db, person, party, null,
            new DateOnly(2025, 1, 13), null, registry, "Partido (referencia de ejemplo)", cancellationToken);
        await UpsertMembershipAsync(db, person, null, firstGroup,
            new DateOnly(2026, 1, 10), new DateOnly(2026, 2, 28), registry, "Grupos, alta y baja (referencia de ejemplo)", cancellationToken);
        await UpsertMembershipAsync(db, person, null, secondGroup,
            new DateOnly(2026, 3, 1), null, registry, "Grupos, cambio de grupo (referencia de ejemplo)", cancellationToken);

        // Un solo SaveChanges: la carga entra entera o no entra.
        await db.SaveChangesAsync(cancellationToken);

        var demoRows =
            await db.Parties.CountAsync(p => p.IsDemo, cancellationToken) +
            await db.People.CountAsync(p => p.IsDemo, cancellationToken) +
            await db.Sources.CountAsync(s => s.IsDemo, cancellationToken) +
            await db.Statements.CountAsync(s => s.IsDemo, cancellationToken) +
            await db.Institutions.CountAsync(i => i.IsDemo, cancellationToken) +
            await db.Legislatures.CountAsync(l => l.IsDemo, cancellationToken) +
            await db.ParliamentaryGroups.CountAsync(g => g.IsDemo, cancellationToken) +
            await db.Positions.CountAsync(p => p.IsDemo, cancellationToken) +
            await db.Memberships.CountAsync(m => m.IsDemo, cancellationToken);

        return new TableCounts(
            await db.Parties.CountAsync(cancellationToken),
            await db.People.CountAsync(cancellationToken),
            await db.Sources.CountAsync(cancellationToken),
            await db.Statements.CountAsync(cancellationToken),
            await db.Statements.CountAsync(s => s.Status == StatementStatus.Published, cancellationToken),
            await db.Statements.CountAsync(s => s.Status == StatementStatus.Draft, cancellationToken),
            await db.Institutions.CountAsync(cancellationToken),
            await db.Legislatures.CountAsync(cancellationToken),
            await db.ParliamentaryGroups.CountAsync(cancellationToken),
            await db.Positions.CountAsync(cancellationToken),
            await db.Memberships.CountAsync(cancellationToken),
            demoRows);
    }

    // Cada Upsert busca el registro por su clave natural. Si su registro padre aún no está
    // guardado (Id 0), no puede existir en la base y se crea directamente.

    private static async Task<Source> UpsertSourceAsync(MuninDbContext db, string url, string title, string publisher,
        DateOnly? publishedOn, DateOnly accessedOn, CancellationToken cancellationToken)
    {
        var source = await db.Sources.SingleOrDefaultAsync(s => s.Url == url, cancellationToken);
        if (source is null)
        {
            source = new Source { Url = url, Title = "" };
            db.Sources.Add(source);
        }
        source.Title = title;
        source.Publisher = publisher;
        source.PublishedOn = publishedOn;
        source.AccessedOn = accessedOn;
        source.IsDemo = true;
        return source;
    }

    private static async Task<Legislature> UpsertLegislatureAsync(MuninDbContext db, Institution institution, string name,
        DateOnly startsOn, DateOnly? endsOn, CancellationToken cancellationToken)
    {
        var legislature = institution.Id == 0
            ? null
            : await db.Legislatures.SingleOrDefaultAsync(
                l => l.InstitutionId == institution.Id && l.Name == name, cancellationToken);
        if (legislature is null)
        {
            legislature = new Legislature { Name = name, Institution = institution };
            db.Legislatures.Add(legislature);
        }
        legislature.StartsOn = startsOn;
        legislature.EndsOn = endsOn;
        legislature.IsDemo = true;
        return legislature;
    }

    private static async Task<ParliamentaryGroup> UpsertGroupAsync(MuninDbContext db, Legislature legislature, string name,
        string shortName, CancellationToken cancellationToken)
    {
        var group = legislature.Id == 0
            ? null
            : await db.ParliamentaryGroups.SingleOrDefaultAsync(
                g => g.LegislatureId == legislature.Id && g.Name == name, cancellationToken);
        if (group is null)
        {
            group = new ParliamentaryGroup { Name = name, Legislature = legislature };
            db.ParliamentaryGroups.Add(group);
        }
        group.ShortName = shortName;
        group.IsDemo = true;
        return group;
    }

    private static async Task UpsertPositionAsync(MuninDbContext db, Person person, Legislature legislature, string title,
        DateOnly? startsOn, DateOnly? endsOn, Source source, string reference, CancellationToken cancellationToken)
    {
        var position = person.Id == 0 || legislature.Id == 0
            ? null
            : await db.Positions.SingleOrDefaultAsync(
                p => p.PersonId == person.Id && p.LegislatureId == legislature.Id && p.Title == title && p.IsDemo,
                cancellationToken);
        if (position is null)
        {
            position = new Position { Title = title, Person = person, Legislature = legislature };
            db.Positions.Add(position);
        }
        position.StartsOn = startsOn;
        position.EndsOn = endsOn;
        position.Source = source;
        position.Reference = reference;
        position.IsDemo = true;
    }

    /// <summary>Pertenencia a un partido o a un grupo: se pasa uno de los dos y el otro va nulo.</summary>
    private static async Task UpsertMembershipAsync(MuninDbContext db, Person person, Party? party, ParliamentaryGroup? group,
        DateOnly? startsOn, DateOnly? endsOn, Source source, string reference, CancellationToken cancellationToken)
    {
        var partyId = party?.Id;
        var groupId = group?.Id;
        var membership = person.Id == 0 || partyId == 0 || groupId == 0
            ? null
            : await db.Memberships.SingleOrDefaultAsync(
                m => m.PersonId == person.Id && m.PartyId == partyId && m.ParliamentaryGroupId == groupId && m.IsDemo,
                cancellationToken);
        if (membership is null)
        {
            membership = new Membership { Person = person, Party = party, ParliamentaryGroup = group };
            db.Memberships.Add(membership);
        }
        membership.StartsOn = startsOn;
        membership.EndsOn = endsOn;
        membership.Source = source;
        membership.Reference = reference;
        membership.IsDemo = true;
    }
}

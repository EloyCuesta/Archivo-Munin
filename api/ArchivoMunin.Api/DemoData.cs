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
    int RetiredStatements,
    int Topics,
    int StatementTopics,
    int Institutions,
    int Legislatures,
    int ParliamentaryGroups,
    int GroupParties,
    int Positions,
    int Memberships,
    int Revisions,
    int EconomicConcepts,
    int AssetDeclarations,
    int AssetDeclarationItems,
    int DemoRows)
{
    public override string ToString() =>
        $"partidos {Parties}, personas {People}, fuentes {Sources}, declaraciones {Statements} " +
        $"(publicadas: {PublishedStatements}, en borrador: {DraftStatements}, retiradas: {RetiredStatements}), temas {Topics}, " +
        $"temas de declaraciones {StatementTopics}, instituciones {Institutions}, " +
        $"legislaturas {Legislatures}, grupos parlamentarios {ParliamentaryGroups}, " +
        $"vínculos de grupo y partido {GroupParties}, cargos {Positions}, " +
        $"pertenencias {Memberships}, cambios en el historial {Revisions}, " +
        $"conceptos económicos {EconomicConcepts}, declaraciones de bienes {AssetDeclarations} " +
        $"(partidas: {AssetDeclarationItems}); filas de demo: {DemoRows}";
}

/// <summary>
/// Datos ficticios de demostración, marcados con IsDemo. La carga se puede repetir:
/// busca cada registro por su clave natural (slug, URL o nombre; una cita, por su texto, su
/// fecha o su orden de alta) y lo actualiza en lugar de duplicarlo. Deshace lo que se haya
/// cambiado desde el panel en esos registros, también una cita retirada, y borra su historial,
/// que ya no los describiría (D-25).
/// </summary>
internal static class DemoData
{
    private const string PartySlug = "partido-demo";
    private const string OtherPartySlug = "otro-partido-demo";
    private const string PersonSlug = "persona-demo";
    private const string OtherPersonSlug = "otra-persona-demo";
    private const string InstitutionSlug = "asamblea-demo";
    private const string RegionalInstitutionSlug = "parlamento-autonomico-demo";

    private const string FirstDiaryUrl = "https://example.org/demo/diario-de-sesiones-ficticio";
    private const string SecondDiaryUrl = "https://example.org/demo/diario-de-sesiones-ficticio-2";
    private const string ThirdDiaryUrl = "https://example.org/demo/diario-de-sesiones-ficticio-3";
    private const string RecordingUrl = "https://example.org/demo/grabacion-de-sesion-ficticia";
    private const string RegistryUrl = "https://example.org/demo/registro-de-diputados-ficticio";
    private const string PartyRegistryUrl = "https://example.org/demo/registro-de-partidos-ficticio";
    private const string RegionalRegistryUrl = "https://example.org/demo/registro-de-diputados-autonomicos-ficticio";
    private const string RegionalDiaryUrl = "https://example.org/demo/diario-de-sesiones-autonomico-ficticio";
    private const string ScaleUrl = "https://example.org/demo/baremo-de-retribuciones-ficticio";
    private const string PaymentsUrl = "https://example.org/demo/relacion-de-pagos-ficticia";
    private const string DeclarationUrl = "https://example.org/demo/declaracion-de-actividades-ficticia";
    private const string FirstAssetsUrl = "https://example.org/demo/declaracion-de-bienes-ficticia-2025";
    private const string SecondAssetsUrl = "https://example.org/demo/declaracion-de-bienes-ficticia-2026";

    /// <summary>Una partida de la demo: su apartado, derecho, porcentaje y valor, si consta.</summary>
    private sealed record DemoAssetItem(
        AssetCategory Category, AssetRight? Right, decimal? SharePercent, decimal? Value, string Reference);

    /// <summary>Una cita de demo, con la persona que la dijo y los temas del catálogo con que se etiqueta.</summary>
    private sealed record DemoStatement(
        string PersonSlug, string Text, DateOnly StatedOn, string Reference, StatementStatus Status, string SourceUrl,
        string[] TopicSlugs);

    // La Persona Demo cambia de grupo el 1 de marzo de 2026: la cita del 15 de enero
    // conserva el Grupo Demo Uno y la del 10 de marzo ya es del Grupo Demo Dos.
    // La Otra Persona Demo cambia de partido el 1 de marzo de 2026: su cita del 5 de febrero
    // es del Otro Partido Demo y la del 10 de marzo, del Partido Demo. Con ella, el filtro por
    // partido de la búsqueda tiene algo que dejar fuera y se ve que cuenta el partido de la
    // fecha. El borrador lleva tema para comprobar que no sale al filtrar.
    private static readonly DemoStatement[] DemoStatements =
    [
        new(PersonSlug, "Cita de ejemplo (demo): este texto es ficticio y sirve para probar la ficha pública.",
            new DateOnly(2026, 1, 15), "Página 12 (referencia de ejemplo)", StatementStatus.Published, FirstDiaryUrl,
            ["vivienda"]),
        new(PersonSlug, "Borrador de ejemplo (demo): este texto ficticio no debe aparecer en la web pública.",
            new DateOnly(2026, 1, 20), "Minuto 01:23:45 (referencia de ejemplo)", StatementStatus.Draft, RecordingUrl,
            ["vivienda"]),
        new(PersonSlug, "Segunda cita de ejemplo (demo): este texto ficticio es posterior al cambio de grupo parlamentario.",
            new DateOnly(2026, 3, 10), "Página 7 (referencia de ejemplo)", StatementStatus.Published, SecondDiaryUrl,
            ["sanidad", "impuestos"]),
        // Del tiempo en que la Persona Demo era diputada autonómica (CAN02): conserva el grupo
        // autonómico de su fecha, aunque después estuviera en otro grupo de otra cámara.
        new(PersonSlug, "Cita autonómica de ejemplo (demo): este texto ficticio es de su etapa en el parlamento autonómico.",
            new DateOnly(2024, 5, 10), "Página 4 (referencia de ejemplo)", StatementStatus.Published, RegionalDiaryUrl,
            ["vivienda"]),
        new(OtherPersonSlug, "Cita de otra persona (demo): este texto ficticio sirve para probar los filtros de la búsqueda.",
            new DateOnly(2026, 2, 5), "Página 3 (referencia de ejemplo)", StatementStatus.Published, ThirdDiaryUrl,
            ["vivienda"]),
        new(OtherPersonSlug, "Segunda cita de otra persona (demo): este texto ficticio es posterior a su cambio de partido.",
            new DateOnly(2026, 3, 10), "Página 9 (referencia de ejemplo)", StatementStatus.Published, SecondDiaryUrl,
            ["impuestos"]),
    ];

    public static async Task<TableCounts> LoadAsync(MuninDbContext db, CancellationToken cancellationToken = default)
    {
        var sources = new Dictionary<string, Source>
        {
            [FirstDiaryUrl] = await UpsertSourceAsync(db, FirstDiaryUrl,
                "Diario de Sesiones de ejemplo (demo, documento ficticio)", "Fuente de ejemplo (demo)",
                new DateOnly(2026, 1, 15), new DateOnly(2026, 12, 2), cancellationToken),
            [SecondDiaryUrl] = await UpsertSourceAsync(db, SecondDiaryUrl,
                "Diario de Sesiones de ejemplo n.º 2 (demo, documento ficticio)", "Fuente de ejemplo (demo)",
                new DateOnly(2026, 3, 10), new DateOnly(2026, 12, 3), cancellationToken),
            [ThirdDiaryUrl] = await UpsertSourceAsync(db, ThirdDiaryUrl,
                "Diario de Sesiones de ejemplo n.º 3 (demo, documento ficticio)", "Fuente de ejemplo (demo)",
                new DateOnly(2026, 2, 5), new DateOnly(2026, 12, 3), cancellationToken),
            // La del borrador, del día en que se dijo: una cita no puede ser posterior a su fuente.
            [RecordingUrl] = await UpsertSourceAsync(db, RecordingUrl,
                "Grabación de una sesión de ejemplo (demo, vídeo ficticio)", "Fuente de ejemplo (demo)",
                new DateOnly(2026, 1, 20), new DateOnly(2026, 12, 5), cancellationToken),
            [RegistryUrl] = await UpsertSourceAsync(db, RegistryUrl,
                "Registro de diputados de ejemplo (demo, documento ficticio)", "Asamblea Demo (ficticia)",
                null, new DateOnly(2026, 12, 3), cancellationToken),
            [PartyRegistryUrl] = await UpsertSourceAsync(db, PartyRegistryUrl,
                "Registro de partidos de ejemplo (demo, documento ficticio)", "Administración Demo (ficticia)",
                null, new DateOnly(2026, 12, 4), cancellationToken),
            [RegionalRegistryUrl] = await UpsertSourceAsync(db, RegionalRegistryUrl,
                "Registro de diputados autonómicos de ejemplo (demo, documento ficticio)", "Parlamento Autonómico Demo (ficticio)",
                null, new DateOnly(2026, 12, 9), cancellationToken),
            [RegionalDiaryUrl] = await UpsertSourceAsync(db, RegionalDiaryUrl,
                "Diario de Sesiones autonómico de ejemplo (demo, documento ficticio)", "Parlamento Autonómico Demo (ficticio)",
                new DateOnly(2024, 5, 10), new DateOnly(2026, 12, 9), cancellationToken),
            [ScaleUrl] = await UpsertSourceAsync(db, ScaleUrl,
                "Baremo de retribuciones de ejemplo (demo, documento ficticio)", "Asamblea Demo (ficticia)",
                new DateOnly(2026, 1, 10), new DateOnly(2026, 12, 13), cancellationToken),
            [PaymentsUrl] = await UpsertSourceAsync(db, PaymentsUrl,
                "Relación de pagos de ejemplo (demo, documento ficticio)", "Asamblea Demo (ficticia)",
                new DateOnly(2026, 3, 2), new DateOnly(2026, 12, 13), cancellationToken),
            [DeclarationUrl] = await UpsertSourceAsync(db, DeclarationUrl,
                "Declaración de actividades de ejemplo (demo, documento ficticio)", "Asamblea Demo (ficticia)",
                new DateOnly(2026, 1, 20), new DateOnly(2026, 12, 13), cancellationToken),
            [FirstAssetsUrl] = await UpsertSourceAsync(db, FirstAssetsUrl,
                "Declaración de bienes de ejemplo, 2025 (demo, documento ficticio)", "Asamblea Demo (ficticia)",
                new DateOnly(2025, 1, 27), new DateOnly(2026, 12, 17), cancellationToken),
            [SecondAssetsUrl] = await UpsertSourceAsync(db, SecondAssetsUrl,
                "Declaración de bienes de ejemplo, 2026 (demo, documento ficticio)", "Asamblea Demo (ficticia)",
                new DateOnly(2026, 1, 26), new DateOnly(2026, 12, 17), cancellationToken),
        };

        // Publicados, con la fuente de su nombre (D-24): el registro de partidos para los
        // partidos y el de diputados para las personas.
        var party = await UpsertPartyAsync(db, PartySlug, "Partido Demo (ficticio)", "DEMO",
            sources[PartyRegistryUrl], "Inscripción 1 (referencia de ejemplo)", cancellationToken);
        var otherParty = await UpsertPartyAsync(db, OtherPartySlug, "Otro Partido Demo (ficticio)", "OTRO (demo)",
            sources[PartyRegistryUrl], "Inscripción 2 (referencia de ejemplo)", cancellationToken);

        var person = await UpsertPersonAsync(db, PersonSlug, "Persona Demo (ficticia)",
            sources[RegistryUrl], "Ficha 1 (referencia de ejemplo)", cancellationToken);
        var otherPerson = await UpsertPersonAsync(db, OtherPersonSlug, "Otra Persona Demo (ficticia)",
            sources[RegistryUrl], "Ficha 2 (referencia de ejemplo)", cancellationToken);
        var people = new Dictionary<string, Person> { [PersonSlug] = person, [OtherPersonSlug] = otherPerson };

        // Los temas son del catálogo que crea la migración TemasYBusqueda: la demo solo los usa.
        var topicSlugs = DemoStatements.SelectMany(d => d.TopicSlugs).Distinct().ToList();
        var topics = await db.Topics
            .Where(t => topicSlugs.Contains(t.Slug))
            .ToDictionaryAsync(t => t.Slug, cancellationToken);
        var missingTopics = topicSlugs.Where(slug => !topics.ContainsKey(slug)).ToList();
        if (missingTopics.Count > 0)
        {
            throw new InvalidOperationException(
                $"Faltan temas del catálogo: {string.Join(", ", missingTopics)}. ¿Está aplicada la migración TemasYBusqueda?");
        }

        // Las citas de la demo que ya están en la base, de sus dos personas: el panel no crea otras
        // ni les cambia la persona (D-25), pero sí el texto y la fecha. Cada fila sirve a una sola
        // cita de la demo: primero la que conserva su texto; después, la de su persona y su fecha;
        // y si las dos cambiaron, la siguiente de su persona por orden de alta. Lo que no encuentra
        // fila se crea.
        var demoPeopleIds = new[] { person.Id, otherPerson.Id };
        var existingStatements = await db.Statements
            .Include(s => s.Topics)
            .Where(s => s.IsDemo && demoPeopleIds.Contains(s.PersonId))
            .OrderBy(s => s.Id)
            .ToListAsync(cancellationToken);
        var matches = new Statement?[DemoStatements.Length];
        Func<DemoStatement, Statement, bool>[] rules =
        [
            (demo, row) => row.Text == demo.Text,
            (demo, row) => row.StatedOn == demo.StatedOn,
            (_, _) => true,
        ];
        foreach (var rule in rules)
        {
            for (var i = 0; i < DemoStatements.Length; i++)
            {
                var demo = DemoStatements[i];
                matches[i] ??= existingStatements.FirstOrDefault(row =>
                    row.PersonId == people[demo.PersonSlug].Id && !matches.Contains(row) && rule(demo, row));
            }
        }

        for (var i = 0; i < DemoStatements.Length; i++)
        {
            var demo = DemoStatements[i];
            var statement = matches[i];
            if (statement is null)
            {
                statement = new Statement { Text = demo.Text, Person = people[demo.PersonSlug] };
                db.Statements.Add(statement);
            }

            statement.Text = demo.Text;
            statement.Source = sources[demo.SourceUrl];
            statement.StatedOn = demo.StatedOn;
            statement.Reference = demo.Reference;
            statement.Status = demo.Status;
            statement.IsDemo = true;

            // Deja exactamente los temas de la demo, sin volver a insertar los que ya tiene.
            statement.Topics.RemoveAll(t => !demo.TopicSlugs.Contains(t.Slug));
            foreach (var slug in demo.TopicSlugs.Where(slug => statement.Topics.All(t => t.Slug != slug)))
            {
                statement.Topics.Add(topics[slug]);
            }
        }

        var institution = await db.Institutions.SingleOrDefaultAsync(i => i.Slug == InstitutionSlug, cancellationToken);
        if (institution is null)
        {
            institution = new Institution { Slug = InstitutionSlug, Name = "" };
            db.Institutions.Add(institution);
        }
        institution.Name = "Asamblea Demo (ficticia)";
        institution.ShortName = "Asamblea Demo";
        institution.Scope = InstitutionScope.State;
        institution.Territory = null;
        institution.IsDemo = true;

        var firstLegislature = await UpsertLegislatureAsync(db, institution, "I legislatura (demo)",
            new DateOnly(2025, 1, 13), new DateOnly(2026, 1, 9), cancellationToken);
        var secondLegislature = await UpsertLegislatureAsync(db, institution, "II legislatura (demo)",
            new DateOnly(2026, 1, 10), null, cancellationToken);

        var firstGroup = await UpsertGroupAsync(db, secondLegislature, "Grupo Demo Uno (ficticio)", "GDU (demo)", cancellationToken);
        var secondGroup = await UpsertGroupAsync(db, secondLegislature, "Grupo Demo Dos (ficticio)", "GDD (demo)", cancellationToken);

        var registry = sources[RegistryUrl];

        // Dos cargos de la misma persona, uno en cada legislatura.
        var firstPosition = await UpsertPositionAsync(db, person, firstLegislature, "Diputada (demo)",
            new DateOnly(2025, 1, 13), new DateOnly(2026, 1, 9), registry, "Sección I (referencia de ejemplo)", cancellationToken);
        var secondPosition = await UpsertPositionAsync(db, person, secondLegislature, "Diputada (demo)",
            new DateOnly(2026, 1, 10), null, registry, "Sección II (referencia de ejemplo)", cancellationToken);

        // El partido desde el primer cargo (lo acredita la fuente del cargo) y dos grupos
        // sucesivos en la II legislatura.
        await UpsertMembershipAsync(db, person, party, null,
            new DateOnly(2025, 1, 13), null, registry, "Partido (referencia de ejemplo)", cancellationToken);
        await UpsertMembershipAsync(db, person, null, firstGroup,
            new DateOnly(2026, 1, 10), new DateOnly(2026, 2, 28), registry, "Grupos, alta y baja (referencia de ejemplo)", cancellationToken);
        await UpsertMembershipAsync(db, person, null, secondGroup,
            new DateOnly(2026, 3, 1), null, registry, "Grupos, cambio de grupo (referencia de ejemplo)", cancellationToken);

        // La otra persona: un cargo en la II legislatura, con su grupo desde el inicio y dos
        // partidos sucesivos.
        await UpsertPositionAsync(db, otherPerson, secondLegislature, "Diputado (demo)",
            new DateOnly(2026, 1, 10), null, registry, "Sección III (referencia de ejemplo)", cancellationToken);
        await UpsertMembershipAsync(db, otherPerson, otherParty, null,
            new DateOnly(2026, 1, 10), new DateOnly(2026, 2, 28), registry, "Partido, alta y baja (referencia de ejemplo)", cancellationToken);
        await UpsertMembershipAsync(db, otherPerson, party, null,
            new DateOnly(2026, 3, 1), null, registry, "Partido, cambio de partido (referencia de ejemplo)", cancellationToken);
        await UpsertMembershipAsync(db, otherPerson, null, secondGroup,
            new DateOnly(2026, 1, 10), null, registry, "Grupos, alta (referencia de ejemplo)", cancellationToken);

        // Un parlamento autonómico ficticio (CAN01): la Persona Demo fue diputada en él antes de su
        // primer cargo en la Asamblea Demo. El filtro de GET /people la encuentra en cada
        // institución solo en las fechas de su cargo allí.
        var regionalRegistry = sources[RegionalRegistryUrl];
        var regional = await db.Institutions.SingleOrDefaultAsync(i => i.Slug == RegionalInstitutionSlug, cancellationToken);
        if (regional is null)
        {
            regional = new Institution { Slug = RegionalInstitutionSlug, Name = "" };
            db.Institutions.Add(regional);
        }
        regional.Name = "Parlamento Autonómico Demo (ficticio)";
        regional.ShortName = "Parlamento Demo";
        regional.Scope = InstitutionScope.Regional;
        regional.Territory = "Comunidad Demo (ficticia)";
        regional.Source = regionalRegistry;
        regional.Reference = "Portada (referencia de ejemplo)";
        regional.IsDemo = true;

        var regionalLegislature = await UpsertLegislatureAsync(db, regional, "I legislatura autonómica (demo)",
            new DateOnly(2023, 6, 1), null, cancellationToken);
        regionalLegislature.Source = regionalRegistry;
        regionalLegislature.Reference = "Legislaturas (referencia de ejemplo)";
        await UpsertPositionAsync(db, person, regionalLegislature, "Diputada autonómica (demo)",
            new DateOnly(2023, 6, 1), new DateOnly(2024, 12, 20), regionalRegistry, "Ficha 1 (referencia de ejemplo)",
            cancellationToken);

        // Un grupo autonómico con su periodo y su fuente (CAN02). Él y el Grupo Demo Uno de la
        // Asamblea Demo se vinculan al mismo partido y siguen siendo dos grupos: la cita del 10 de
        // mayo de 2024 es del grupo autonómico y la del 15 de enero de 2026, del Grupo Demo Uno.
        var regionalGroup = await UpsertGroupAsync(db, regionalLegislature, "Grupo Autonómico Demo (ficticio)", "GAD (demo)", cancellationToken);
        regionalGroup.StartsOn = new DateOnly(2023, 6, 10);
        regionalGroup.EndsOn = null;
        regionalGroup.Source = regionalRegistry;
        regionalGroup.Reference = "Grupos (referencia de ejemplo)";
        await UpsertMembershipAsync(db, person, null, regionalGroup,
            new DateOnly(2023, 6, 10), new DateOnly(2024, 12, 20), regionalRegistry, "Grupos, alta y baja (referencia de ejemplo)",
            cancellationToken);
        await UpsertGroupPartyAsync(db, regionalGroup, party, regionalRegistry,
            "Grupos: «de la lista del Partido Demo» (referencia de ejemplo)", cancellationToken);
        await UpsertGroupPartyAsync(db, firstGroup, party, registry,
            "Grupos: «de la lista del Partido Demo» (referencia de ejemplo)", cancellationToken);

        // Conceptos económicos (T16, D-38). El baremo de la Asamblea Demo y el pago a la Persona Demo
        // tienen el mismo nombre, importe, moneda y unidad: los distinguen la naturaleza y a quién se
        // refieren. La dieta no tiene cuantía publicada y se queda sin importe, no en 0.
        const string role = "Diputado o diputada (demo)";
        await UpsertConceptAsync(db, "Asignación mensual (demo)", AmountNature.Scale, institution, role, null,
            1000.00m, AmountUnit.Monthly, new DateOnly(2026, 1, 10), null,
            sources[ScaleUrl], "Artículo 2 (referencia de ejemplo)", cancellationToken);
        await UpsertConceptAsync(db, "Dieta por asistencia a sesión (demo)", AmountNature.Scale, institution, role, null,
            null, AmountUnit.PerSession, new DateOnly(2026, 1, 10), null,
            sources[ScaleUrl], "Artículo 5, sin cuantía (referencia de ejemplo)", cancellationToken);
        await UpsertConceptAsync(db, "Asignación mensual (demo)", AmountNature.Paid, null, null, secondPosition,
            1000.00m, AmountUnit.Monthly, new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 28),
            sources[PaymentsUrl], "Febrero de 2026, fila 1 (referencia de ejemplo)", cancellationToken);
        await UpsertConceptAsync(db, "Retribución anual declarada (demo)", AmountNature.Declared, null, null, firstPosition,
            12000.00m, AmountUnit.Yearly, new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31),
            sources[DeclarationUrl], "Apartado 1 (referencia de ejemplo)", cancellationToken);

        // Un baremo en borrador (T17): no debe salir en la API pública ni en la ficha. Su fuente es
        // de demostración, así que el panel tampoco lo puede publicar.
        await UpsertConceptAsync(db, "Indemnización por desplazamiento (demo, borrador)", AmountNature.Scale, institution, role, null,
            0.26m, AmountUnit.PerKilometre, new DateOnly(2026, 1, 10), null,
            sources[ScaleUrl], "Artículo 7 (referencia de ejemplo)", cancellationToken, StatementStatus.Draft);

        // Declaraciones de bienes (T19, D-41): dos documentos de la Persona Demo, uno por cada cargo
        // en la Asamblea Demo. El de 2025 da sus cifras; el de 2026 declara los mismos apartados sin
        // cifra, y sus partidas quedan como «no consta», sin valor ni moneda, nunca en 0.
        await UpsertAssetDeclarationAsync(db, person, new DateOnly(2025, 1, 20), AssetDeclarationReason.Start,
            sources[FirstAssetsUrl], "Boletín de ejemplo n.º 1, página 3 (referencia de ejemplo)",
            [
                new(AssetCategory.RealEstate, AssetRight.FullOwnership, 50m, 85000.00m, "Apartado 1, fila 1 (referencia de ejemplo)"),
                new(AssetCategory.Deposits, null, null, 12000.00m, "Apartado 2, fila 1 (referencia de ejemplo)"),
            ],
            cancellationToken);
        await UpsertAssetDeclarationAsync(db, person, new DateOnly(2026, 1, 20), AssetDeclarationReason.Start,
            sources[SecondAssetsUrl], "Boletín de ejemplo n.º 7, página 12 (referencia de ejemplo)",
            [
                new(AssetCategory.RealEstate, AssetRight.FullOwnership, 50m, null, "Apartado 1, fila 1 (referencia de ejemplo)"),
                new(AssetCategory.Deposits, null, null, null, "Apartado 2, fila 1 (referencia de ejemplo)"),
                new(AssetCategory.Debts, null, null, null, "Apartado 5, fila 1 (referencia de ejemplo)"),
            ],
            cancellationToken);

        // Lo que se cambió desde el panel en estos registros se acaba de deshacer: su historial ya
        // no describe lo que tienen, y una cita no debe decir en la web que se corrigió (D-25).
        var statementIds = matches.OfType<Statement>().Select(s => (int?)s.Id).ToList();
        var personIds = new[] { person, otherPerson }.Where(p => p.Id != 0).Select(p => (int?)p.Id).ToList();
        var partyIds = new[] { party, otherParty }.Where(p => p.Id != 0).Select(p => (int?)p.Id).ToList();
        var conceptIds = await db.EconomicConcepts.Where(c => c.IsDemo).Select(c => (int?)c.Id).ToListAsync(cancellationToken);
        var declarationIds = await db.AssetDeclarations.Where(d => d.IsDemo).Select(d => (int?)d.Id).ToListAsync(cancellationToken);
        // Las solicitudes de rectificación sobre esos registros, con su rastro, también: pueden
        // enlazar un cambio del historial que se va a borrar (T21, D-43).
        var requests = await db.RectificationRequests
            .Include(r => r.Events)
            .Where(r => statementIds.Contains(r.StatementId) || personIds.Contains(r.PersonId) || partyIds.Contains(r.PartyId)
                || conceptIds.Contains(r.EconomicConceptId) || declarationIds.Contains(r.AssetDeclarationId))
            .ToListAsync(cancellationToken);
        db.RectificationEvents.RemoveRange(requests.SelectMany(r => r.Events));
        db.RectificationRequests.RemoveRange(requests);

        db.Revisions.RemoveRange(await db.Revisions
            .Where(r => statementIds.Contains(r.StatementId) || personIds.Contains(r.PersonId) || partyIds.Contains(r.PartyId)
                || conceptIds.Contains(r.EconomicConceptId) || declarationIds.Contains(r.AssetDeclarationId))
            .ToListAsync(cancellationToken));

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
            await db.ParliamentaryGroupParties.CountAsync(l => l.IsDemo, cancellationToken) +
            await db.Positions.CountAsync(p => p.IsDemo, cancellationToken) +
            await db.Memberships.CountAsync(m => m.IsDemo, cancellationToken) +
            await db.EconomicConcepts.CountAsync(c => c.IsDemo, cancellationToken) +
            await db.AssetDeclarations.CountAsync(d => d.IsDemo, cancellationToken) +
            await db.AssetDeclarationItems.CountAsync(i => i.AssetDeclaration.IsDemo, cancellationToken);

        return new TableCounts(
            await db.Parties.CountAsync(cancellationToken),
            await db.People.CountAsync(cancellationToken),
            await db.Sources.CountAsync(cancellationToken),
            await db.Statements.CountAsync(cancellationToken),
            await db.Statements.CountAsync(s => s.Status == StatementStatus.Published, cancellationToken),
            await db.Statements.CountAsync(s => s.Status == StatementStatus.Draft, cancellationToken),
            await db.Statements.CountAsync(s => s.Status == StatementStatus.Retired, cancellationToken),
            await db.Topics.CountAsync(cancellationToken),
            await db.Statements.SelectMany(s => s.Topics).CountAsync(cancellationToken),
            await db.Institutions.CountAsync(cancellationToken),
            await db.Legislatures.CountAsync(cancellationToken),
            await db.ParliamentaryGroups.CountAsync(cancellationToken),
            await db.ParliamentaryGroupParties.CountAsync(cancellationToken),
            await db.Positions.CountAsync(cancellationToken),
            await db.Memberships.CountAsync(cancellationToken),
            await db.Revisions.CountAsync(cancellationToken),
            await db.EconomicConcepts.CountAsync(cancellationToken),
            await db.AssetDeclarations.CountAsync(cancellationToken),
            await db.AssetDeclarationItems.CountAsync(cancellationToken),
            demoRows);
    }

    // Cada Upsert busca el registro por su clave natural. Si su registro padre aún no está
    // guardado (Id 0), no puede existir en la base y se crea directamente.

    private static async Task<Party> UpsertPartyAsync(MuninDbContext db, string slug, string name, string shortName,
        Source source, string reference, CancellationToken cancellationToken)
    {
        var party = await db.Parties.SingleOrDefaultAsync(p => p.Slug == slug, cancellationToken);
        if (party is null)
        {
            party = new Party { Slug = slug, Name = "" };
            db.Parties.Add(party);
        }
        party.Name = name;
        party.ShortName = shortName;
        party.Source = source;
        party.Reference = reference;
        party.Status = PublicationStatus.Published;
        party.IsDemo = true;
        return party;
    }

    private static async Task<Person> UpsertPersonAsync(MuninDbContext db, string slug, string fullName,
        Source source, string reference, CancellationToken cancellationToken)
    {
        var person = await db.People.SingleOrDefaultAsync(p => p.Slug == slug, cancellationToken);
        if (person is null)
        {
            person = new Person { Slug = slug, FullName = "" };
            db.People.Add(person);
        }
        person.FullName = fullName;
        person.Source = source;
        person.Reference = reference;
        person.Status = PublicationStatus.Published;
        person.IsDemo = true;
        return person;
    }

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

    private static async Task<Position> UpsertPositionAsync(MuninDbContext db, Person person, Legislature legislature, string title,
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
        return position;
    }

    /// <summary>
    /// Un concepto económico: un baremo lleva institución y cargo de la norma, y lo declarado o
    /// pagado, el cargo de la persona; lo que no toca va nulo. Sin importe, tampoco hay moneda.
    /// Se publica salvo que se pida otro estado (T17).
    /// </summary>
    /// <summary>
    /// Una declaración de bienes de la demo, por persona y fecha, publicada. Sus partidas se
    /// reconocen por su orden: las que sobran se borran y las demás vuelven a su valor.
    /// </summary>
    private static async Task UpsertAssetDeclarationAsync(MuninDbContext db, Person person, DateOnly declaredOn,
        AssetDeclarationReason? reason, Source source, string reference, DemoAssetItem[] items,
        CancellationToken cancellationToken)
    {
        var declaration = person.Id == 0
            ? null
            : await db.AssetDeclarations.Include(d => d.Items)
                .SingleOrDefaultAsync(d => d.PersonId == person.Id && d.DeclaredOn == declaredOn, cancellationToken);
        if (declaration is null)
        {
            declaration = new AssetDeclaration { Person = person, DeclaredOn = declaredOn };
            db.AssetDeclarations.Add(declaration);
        }
        declaration.Reason = reason;
        declaration.Source = source;
        declaration.Reference = reference;
        declaration.IsDemo = true;
        declaration.Status = StatementStatus.Published;

        db.AssetDeclarationItems.RemoveRange(declaration.Items.Where(i => i.Position > items.Length));
        for (var index = 0; index < items.Length; index++)
        {
            var demo = items[index];
            var item = declaration.Items.SingleOrDefault(i => i.Position == index + 1);
            if (item is null)
            {
                item = new AssetDeclarationItem { Position = index + 1 };
                declaration.Items.Add(item);
            }
            item.Category = demo.Category;
            item.OwnershipRight = demo.Right;
            item.SharePercent = demo.SharePercent;
            item.ValueStatus = demo.Value is null ? AssetValueStatus.NotStated : AssetValueStatus.Reported;
            item.Value = demo.Value;
            item.Currency = demo.Value is null ? null : "EUR";
            item.Reference = demo.Reference;
        }

        // La versión sube si algo cambia, como en los conceptos económicos.
        var itemsChanged = declaration.Items.Any(i => db.Entry(i).State is EntityState.Modified or EntityState.Deleted);
        if (db.Entry(declaration).State == EntityState.Modified || (db.Entry(declaration).State != EntityState.Added && itemsChanged))
        {
            declaration.Version++;
        }
    }

    private static async Task UpsertConceptAsync(MuninDbContext db, string name, AmountNature nature,
        Institution? institution, string? role, Position? position, decimal? amount, AmountUnit unit,
        DateOnly? startsOn, DateOnly? endsOn, Source source, string reference, CancellationToken cancellationToken,
        StatementStatus status = StatementStatus.Published)
    {
        var institutionId = institution?.Id;
        var positionId = position?.Id;
        var concept = institutionId == 0 || positionId == 0
            ? null
            : await db.EconomicConcepts.SingleOrDefaultAsync(
                c => c.IsDemo && c.Name == name && c.Nature == nature
                    && c.InstitutionId == institutionId && c.PositionId == positionId,
                cancellationToken);
        if (concept is null)
        {
            concept = new EconomicConcept { Name = name, Nature = nature, Institution = institution, Position = position };
            db.EconomicConcepts.Add(concept);
        }
        concept.Role = role;
        concept.Amount = amount;
        concept.Currency = amount is null ? null : "EUR";
        concept.Unit = unit;
        concept.StartsOn = startsOn;
        concept.EndsOn = endsOn;
        concept.Source = source;
        concept.Reference = reference;
        concept.IsDemo = true;

        // Como las citas de la demo, vuelve a su estado aunque el panel lo haya cambiado (D-25).
        // La versión sube si algo cambia, para que un formulario abierto antes no lo pise.
        concept.Status = status;
        if (db.Entry(concept).State == EntityState.Modified)
        {
            concept.Version++;
        }
    }

    private static async Task UpsertGroupPartyAsync(MuninDbContext db, ParliamentaryGroup group, Party party, Source source,
        string reference, CancellationToken cancellationToken)
    {
        var link = group.Id == 0 || party.Id == 0
            ? null
            : await db.ParliamentaryGroupParties.SingleOrDefaultAsync(
                l => l.ParliamentaryGroupId == group.Id && l.PartyId == party.Id, cancellationToken);
        if (link is null)
        {
            link = new ParliamentaryGroupParty { ParliamentaryGroup = group, Party = party };
            db.ParliamentaryGroupParties.Add(link);
        }
        link.Source = source;
        link.Reference = reference;
        link.IsDemo = true;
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

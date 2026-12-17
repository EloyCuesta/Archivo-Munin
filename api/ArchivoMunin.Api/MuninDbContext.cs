using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;
using MySql.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ArchivoMunin.Api;

/// <summary>Convierte DateOnly en DateTime a medianoche, y al leer descarta la hora.</summary>
internal sealed class DateOnlyToDateTimeConverter() : ValueConverter<DateOnly, DateTime>(
    date => date.ToDateTime(TimeOnly.MinValue),
    dateTime => DateOnly.FromDateTime(dateTime));

/// <summary>
/// Contexto de EF Core sobre MySQL. Las tablas van en minúsculas para que los
/// nombres coincidan en Windows y en Linux.
/// </summary>
public sealed class MuninDbContext(DbContextOptions<MuninDbContext> options) : DbContext(options)
{
    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<Voting> Votings => Set<Voting>();
    public DbSet<Party> Parties => Set<Party>();
    public DbSet<Person> People => Set<Person>();
    public DbSet<Source> Sources => Set<Source>();
    public DbSet<Statement> Statements => Set<Statement>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<Institution> Institutions => Set<Institution>();
    public DbSet<Legislature> Legislatures => Set<Legislature>();
    public DbSet<ParliamentaryGroup> ParliamentaryGroups => Set<ParliamentaryGroup>();
    public DbSet<ParliamentaryGroupParty> ParliamentaryGroupParties => Set<ParliamentaryGroupParty>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<AccountSession> AccountSessions => Set<AccountSession>();
    public DbSet<Revision> Revisions => Set<Revision>();
    public DbSet<ImportRun> ImportRuns => Set<ImportRun>();
    public DbSet<ImportRunItem> ImportRunItems => Set<ImportRunItem>();
    public DbSet<Municipality> Municipalities => Set<Municipality>();
    public DbSet<EconomicConcept> EconomicConcepts => Set<EconomicConcept>();
    public DbSet<AssetDeclaration> AssetDeclarations => Set<AssetDeclaration>();
    public DbSet<AssetDeclarationItem> AssetDeclarationItems => Set<AssetDeclarationItem>();
    public DbSet<RectificationRequest> RectificationRequests => Set<RectificationRequest>();
    public DbSet<RectificationEvent> RectificationEvents => Set<RectificationEvent>();

    /// <summary>Un periodo no puede acabar antes de empezar (si constan las dos fechas).</summary>
    private const string DatesInOrder = "`EndsOn` IS NULL OR `StartsOn` IS NULL OR `EndsOn` >= `StartsOn`";

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // MySql.EntityFrameworkCore escribe DateOnly pero no sabe leerlo (devuelve DateTime):
        // se guarda como DATE y se convierte en los dos sentidos.
        configurationBuilder.Properties<DateOnly>()
            .HaveConversion<DateOnlyToDateTimeConverter>()
            .HaveColumnType("date");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Policy>(p =>
        {
            p.ToTable("policies", t =>
            {
                t.HasCheckConstraint("ck_policy_dates", "`StartsOn` <= `EndsOn`");
                t.HasCheckConstraint("ck_policy_evidence", """
                    ((ProgrammeId IS NOT NULL) + (StatementId IS NOT NULL) + (VoteId IS NOT NULL)) = 1
                    AND (PartyId IS NULL) = (ProgrammeId IS NULL)
                    AND (StatementId IS NULL) = (StatementVersion IS NULL)
                    AND (ProgrammeId IS NULL OR (ElectionOn IS NOT NULL AND ElectionOn BETWEEN StartsOn AND EndsOn AND `Reference` IS NOT NULL))
                    """);
            });
            p.Property(x => x.Version).IsConcurrencyToken();
            p.Property(x => x.Summary).HasMaxLength(1200);
            p.Property(x => x.Reference).HasMaxLength(200);
            p.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            p.HasOne(x => x.Topic).WithMany().IsRequired().OnDelete(DeleteBehavior.Restrict);
            p.HasOne(x => x.Party).WithMany().HasForeignKey(x => x.PartyId).OnDelete(DeleteBehavior.Restrict);
            p.HasOne(x => x.Programme).WithMany().HasForeignKey(x => x.ProgrammeId).OnDelete(DeleteBehavior.Restrict);
            p.HasOne(x => x.Statement).WithMany().HasForeignKey(x => x.StatementId).OnDelete(DeleteBehavior.Restrict);
            p.HasOne(x => x.Vote).WithMany().HasForeignKey(x => x.VoteId).OnDelete(DeleteBehavior.Restrict);
            p.HasMany(x => x.History).WithOne().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PolicyRevision>(r =>
        {
            r.ToTable("policy_revisions");
            r.HasOne<Account>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
            r.Property(x => x.Reason).HasMaxLength(500);
            r.Property(x => x.Summary).HasMaxLength(1200);
            r.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            r.HasIndex(x => new { x.PolicyId, x.Version }).IsUnique();
        });
        modelBuilder.Entity<Voting>(v =>
        {
            v.ToTable("votings", table => table.HasCheckConstraint("ck_vote_date", "`VotedOn` <= `AccessedOn`"));
            v.Property(x => x.Slug).HasMaxLength(120);
            v.HasIndex(x => x.Slug).IsUnique();
            v.Property(x => x.File).HasMaxLength(40);
            v.Property(x => x.Reference).HasMaxLength(200);
            v.Property(x => x.Proposal).HasMaxLength(1000);
            v.Property(x => x.Url).HasMaxLength(500);
            v.Property(x => x.MotionUrl).HasMaxLength(500);
            v.HasIndex(x => x.Url).IsUnique();
        });
        modelBuilder.Entity<IndividualVote>(v =>
        {
            v.ToTable("individual_votes", table => table.HasCheckConstraint("ck_vote_result",
                "`Result` IN ('Yes','No','Abstain','Absent')"));
            v.Property(x => x.Result).HasConversion<string>().HasMaxLength(12);
            v.Property(x => x.Seat).HasMaxLength(20);
            v.HasIndex(x => new { x.VotingId, x.PositionId }).IsUnique();
            v.HasOne(x => x.Position).WithMany().HasForeignKey(x => x.PositionId).OnDelete(DeleteBehavior.Restrict);
            v.HasOne(x => x.Voting).WithMany(x => x.Votes).HasForeignKey(x => x.VotingId).OnDelete(DeleteBehavior.Restrict);
        });
        // Un partido o una persona publicados tienen siempre la fuente de su nombre (D-24).
        modelBuilder.Entity<Party>(party =>
        {
            party.ToTable("parties", table => table.HasCheckConstraint(
                "ck_parties_published_has_source",
                "`Status` <> 'Published' OR `SourceId` IS NOT NULL"));
            party.Property(p => p.Slug).HasMaxLength(120);
            party.HasIndex(p => p.Slug).IsUnique();
            party.Property(p => p.Name).HasMaxLength(200);
            party.Property(p => p.ShortName).HasMaxLength(40);

            // Dos partidos no se llaman igual ni comparten siglas, sin distinguir tildes ni
            // mayúsculas: lo dice la intercalación de la columna (utf8mb4_0900_ai_ci). Una fila sin
            // siglas (NULL) no choca con otra (D-24).
            party.HasIndex(p => p.Name).IsUnique();
            party.HasIndex(p => p.ShortName).IsUnique();
            party.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);

            // Un guardado que leyó la fila antes de que otro la cambiara (publicarla, por ejemplo)
            // no la pisa: la API responde 409 (D-24).
            party.Property(p => p.UpdatedAt).IsConcurrencyToken();
            party.Property(p => p.Reference).HasMaxLength(200);
            party.HasOne(p => p.Source)
                .WithMany()
                .HasForeignKey(p => p.SourceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Person>(person =>
        {
            person.ToTable("people", table => table.HasCheckConstraint(
                "ck_people_published_has_source",
                "`Status` <> 'Published' OR `SourceId` IS NOT NULL"));
            person.Property(p => p.Slug).HasMaxLength(120);
            person.HasIndex(p => p.Slug).IsUnique();
            person.Property(p => p.FullName).HasMaxLength(200);
            person.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
            person.Property(p => p.UpdatedAt).IsConcurrencyToken();
            person.Property(p => p.Reference).HasMaxLength(200);
            person.HasOne(p => p.Source)
                .WithMany()
                .HasForeignKey(p => p.SourceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Source>(source =>
        {
            source.ToTable("sources");
            source.Property(s => s.Url).HasMaxLength(2048);
            source.Property(s => s.Title).HasMaxLength(300);
            source.Property(s => s.Publisher).HasMaxLength(200);
        });

        modelBuilder.Entity<Statement>(statement =>
        {
            statement.ToTable("statements", table => table.HasCheckConstraint(
                "ck_statements_published_has_source",
                "`Status` <> 'Published' OR `SourceId` IS NOT NULL"));
            // Intercalación española: no distingue tildes ni mayúsculas, pero sí la ñ («año» no es
            // «ano»). La usa también el índice de texto completo de la búsqueda (D-20).
            statement.Property(s => s.Text).HasColumnType("text").UseCollation("utf8mb4_es_0900_ai_ci");
            statement.Property(s => s.Reference).HasMaxLength(200);
            statement.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);

            // Como en partidos y personas: un guardado que leyó la cita antes de que otro la
            // cambiara (o la retirara) no la pisa, y la API responde 409 (D-25).
            statement.Property(s => s.UpdatedAt).IsConcurrencyToken();
            statement.HasIndex(s => new { s.PersonId, s.StatedOn });
            // Índice de texto completo de InnoDB para la búsqueda (D-20). El proveedor no lo
            // genera como FULLTEXT: la migración TemasYBusqueda lo crea con SQL.
            statement.HasIndex(s => s.Text).IsFullText();

            statement.HasOne(s => s.Person)
                .WithMany(p => p.Statements)
                .HasForeignKey(s => s.PersonId)
                .OnDelete(DeleteBehavior.Restrict);

            statement.HasOne(s => s.Source)
                .WithMany()
                .HasForeignKey(s => s.SourceId)
                .OnDelete(DeleteBehavior.Restrict);

            // Los temas de cada cita, en una tabla de unión sin más columnas.
            statement.HasMany(s => s.Topics)
                .WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "statement_topics",
                    topic => topic.HasOne<Topic>().WithMany().HasForeignKey("TopicId").OnDelete(DeleteBehavior.Restrict),
                    tagged => tagged.HasOne<Statement>().WithMany().HasForeignKey("StatementId").OnDelete(DeleteBehavior.Restrict),
                    join =>
                    {
                        join.ToTable("statement_topics");
                        join.HasKey("StatementId", "TopicId");
                    });
        });

        modelBuilder.Entity<Topic>(topic =>
        {
            topic.ToTable("topics");
            topic.Property(t => t.Slug).HasMaxLength(120);
            topic.HasIndex(t => t.Slug).IsUnique();
            topic.Property(t => t.Name).HasMaxLength(100);
            topic.HasIndex(t => t.Name).IsUnique();

            // El catálogo inicial: los temas del calendario. No es demo, así que llega con la
            // migración y no con cargar-demo (D-20). Las fechas son fijas para que el modelo no
            // cambie en cada compilación.
            var seededAt = new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc);
            topic.HasData(
                new Topic { Id = 1, Slug = "vivienda", Name = "Vivienda", CreatedAt = seededAt, UpdatedAt = seededAt },
                new Topic { Id = 2, Slug = "sanidad", Name = "Sanidad", CreatedAt = seededAt, UpdatedAt = seededAt },
                new Topic { Id = 3, Slug = "impuestos", Name = "Impuestos", CreatedAt = seededAt, UpdatedAt = seededAt });
        });

        modelBuilder.Entity<Institution>(institution =>
        {
            institution.ToTable("institutions", table =>
                table.HasCheckConstraint("ck_institutions_regional_has_territory",
                    "`Scope` <> 'Regional' OR `Territory` IS NOT NULL"));
            institution.Property(i => i.Slug).HasMaxLength(120);
            institution.HasIndex(i => i.Slug).IsUnique();
            institution.Property(i => i.Name).HasMaxLength(200);
            institution.Property(i => i.ShortName).HasMaxLength(40);
            institution.Property(i => i.Scope).HasConversion<string>().HasMaxLength(20);
            institution.Property(i => i.Territory).HasMaxLength(100);
            institution.Property(i => i.Reference).HasMaxLength(200);

            institution.HasOne(i => i.Source)
                .WithMany()
                .HasForeignKey(i => i.SourceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Legislature>(legislature =>
        {
            legislature.ToTable("legislatures", table =>
                table.HasCheckConstraint("ck_legislatures_dates", DatesInOrder));
            legislature.Property(l => l.Name).HasMaxLength(100);
            legislature.HasIndex(l => new { l.InstitutionId, l.Name }).IsUnique();
            legislature.Property(l => l.Reference).HasMaxLength(200);

            legislature.HasOne(l => l.Source)
                .WithMany()
                .HasForeignKey(l => l.SourceId)
                .OnDelete(DeleteBehavior.Restrict);

            legislature.HasOne(l => l.Institution)
                .WithMany(i => i.Legislatures)
                .HasForeignKey(l => l.InstitutionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ParliamentaryGroup>(group =>
        {
            group.ToTable("parliamentary_groups", table =>
                table.HasCheckConstraint("ck_parliamentary_groups_dates", DatesInOrder));
            group.Property(g => g.Name).HasMaxLength(200);
            group.Property(g => g.ShortName).HasMaxLength(40);
            group.Property(g => g.Reference).HasMaxLength(200);
            group.HasIndex(g => new { g.LegislatureId, g.Name }).IsUnique();

            group.HasOne(g => g.Legislature)
                .WithMany()
                .HasForeignKey(g => g.LegislatureId)
                .OnDelete(DeleteBehavior.Restrict);

            group.HasOne(g => g.Source)
                .WithMany()
                .HasForeignKey(g => g.SourceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ParliamentaryGroupParty>(link =>
        {
            link.ToTable("parliamentary_group_parties");
            link.Property(l => l.Reference).HasMaxLength(200);

            // Un partido se vincula una sola vez a cada grupo.
            link.HasIndex(l => new { l.ParliamentaryGroupId, l.PartyId }).IsUnique();

            link.HasOne(l => l.ParliamentaryGroup)
                .WithMany(g => g.Parties)
                .HasForeignKey(l => l.ParliamentaryGroupId)
                .OnDelete(DeleteBehavior.Restrict);
            link.HasOne(l => l.Party)
                .WithMany()
                .HasForeignKey(l => l.PartyId)
                .OnDelete(DeleteBehavior.Restrict);
            link.HasOne(l => l.Source)
                .WithMany()
                .HasForeignKey(l => l.SourceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Position>(position =>
        {
            position.ToTable("positions", table =>
            {
                table.HasCheckConstraint("ck_positions_dates", DatesInOrder);

                // Solo se comprueba la ficha de un cargo importado (D-27).
                table.HasCheckConstraint("ck_positions_checked_imported", "`CheckedOn` IS NULL OR `ExternalId` IS NOT NULL");
            });
            position.Property(p => p.Title).HasMaxLength(120);
            position.Property(p => p.Reference).HasMaxLength(200);
            position.Property(p => p.ExternalId).HasMaxLength(40);
            position.Property(p => p.ElectoralList).HasMaxLength(150);
            position.HasIndex(p => new { p.PersonId, p.StartsOn });

            // El identificador de la institución no se repite en una legislatura: una importación
            // repetida, o dos a la vez, no pueden dar dos cargos al mismo diputado (D-26). Los
            // cargos sin identificador (NULL) no chocan entre sí.
            position.HasIndex(p => new { p.LegislatureId, p.ExternalId }).IsUnique();

            position.HasOne(p => p.Person)
                .WithMany(p => p.Positions)
                .HasForeignKey(p => p.PersonId)
                .OnDelete(DeleteBehavior.Restrict);

            position.HasOne(p => p.Legislature)
                .WithMany()
                .HasForeignKey(p => p.LegislatureId)
                .OnDelete(DeleteBehavior.Restrict);

            position.HasOne(p => p.Source)
                .WithMany()
                .HasForeignKey(p => p.SourceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Membership>(membership =>
        {
            membership.ToTable("memberships", table =>
            {
                // Una pertenencia es a un partido o a un grupo parlamentario: exactamente uno.
                table.HasCheckConstraint(
                    "ck_memberships_party_or_group",
                    "(`PartyId` IS NULL) <> (`ParliamentaryGroupId` IS NULL)");
                table.HasCheckConstraint("ck_memberships_dates", DatesInOrder);
            });
            membership.Property(m => m.Reference).HasMaxLength(200);
            membership.HasIndex(m => new { m.PersonId, m.StartsOn });

            membership.HasOne(m => m.Person)
                .WithMany(p => p.Memberships)
                .HasForeignKey(m => m.PersonId)
                .OnDelete(DeleteBehavior.Restrict);

            membership.HasOne(m => m.Party)
                .WithMany()
                .HasForeignKey(m => m.PartyId)
                .OnDelete(DeleteBehavior.Restrict);

            membership.HasOne(m => m.ParliamentaryGroup)
                .WithMany()
                .HasForeignKey(m => m.ParliamentaryGroupId)
                .OnDelete(DeleteBehavior.Restrict);

            membership.HasOne(m => m.Source)
                .WithMany()
                .HasForeignKey(m => m.SourceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Las cuentas internas del panel y sus sesiones (D-23). No son datos publicables.
        modelBuilder.Entity<Account>(account =>
        {
            account.ToTable("accounts");
            account.Property(a => a.Username).HasMaxLength(64);
            account.HasIndex(a => a.Username).IsUnique();
            account.Property(a => a.PasswordHash).HasMaxLength(255);
        });

        modelBuilder.Entity<AccountSession>(session =>
        {
            session.ToTable("account_sessions");
            session.Property(s => s.TokenHash).HasColumnType("char(64)");
            session.HasIndex(s => s.TokenHash).IsUnique();

            session.HasOne(s => s.Account)
                .WithMany(a => a.Sessions)
                .HasForeignKey(s => s.AccountId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // El historial de cambios del panel (D-25): de una cita, una persona o un partido.
        modelBuilder.Entity<Revision>(revision =>
        {
            revision.ToTable("revisions", table =>
            {
                // Cada cambio es de un solo registro, como una pertenencia es a un partido o a un grupo.
                table.HasCheckConstraint(
                    "ck_revisions_one_record",
                    "(`StatementId` IS NOT NULL) + (`PersonId` IS NOT NULL) + (`PartyId` IS NOT NULL) + (`EconomicConceptId` IS NOT NULL) + (`AssetDeclarationId` IS NOT NULL) = 1");

                // Corregir o retirar algo publicado exige decir por qué.
                table.HasCheckConstraint(
                    "ck_revisions_reason",
                    "`Action` NOT IN ('Corrected', 'Retired') OR `Reason` IS NOT NULL");
            });
            revision.Property(r => r.Action).HasConversion<string>().HasMaxLength(20);
            revision.Property(r => r.Reason).HasMaxLength(500);

            // MySQL comprueba que es JSON válido. La API no busca dentro: lo devuelve al panel.
            revision.Property(r => r.Changes).HasColumnType("json");

            revision.HasOne(r => r.Statement)
                .WithMany(s => s.Revisions)
                .HasForeignKey(r => r.StatementId)
                .OnDelete(DeleteBehavior.Restrict);

            revision.HasOne(r => r.Person)
                .WithMany()
                .HasForeignKey(r => r.PersonId)
                .OnDelete(DeleteBehavior.Restrict);

            revision.HasOne(r => r.Party)
                .WithMany()
                .HasForeignKey(r => r.PartyId)
                .OnDelete(DeleteBehavior.Restrict);

            revision.HasOne(r => r.EconomicConcept)
                .WithMany()
                .HasForeignKey(r => r.EconomicConceptId)
                .OnDelete(DeleteBehavior.Restrict);

            revision.HasOne(r => r.AssetDeclaration)
                .WithMany()
                .HasForeignKey(r => r.AssetDeclarationId)
                .OnDelete(DeleteBehavior.Restrict);

            revision.HasOne(r => r.Account)
                .WithMany()
                .HasForeignKey(r => r.AccountId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // El registro de las importaciones (D-27): cada ejecución y cómo quedó cada fila.
        modelBuilder.Entity<ImportRun>(run =>
        {
            // 0, nada pendiente; 2, filas por revisar o sin importar; 1, no se hizo nada.
            run.ToTable("import_runs", table =>
                table.HasCheckConstraint("ck_import_runs_exit_code", "`ExitCode` IN (0, 1, 2)"));
            run.Property(r => r.Action).HasConversion<string>().HasMaxLength(20);
            run.Property(r => r.Folder).HasMaxLength(500);
            run.Property(r => r.InstitutionSlug).HasMaxLength(120);
            run.Property(r => r.BatchHash).HasColumnType("char(64)");
            run.Property(r => r.Error).HasColumnType("text");

            run.HasOne(r => r.PreviewRun)
                .WithMany()
                .HasForeignKey(r => r.PreviewRunId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ImportRunItem>(item =>
        {
            item.ToTable("import_run_items", table =>
            {
                // Solo se decide sobre una fila retenida, y la persona elegida va solo con «la misma persona».
                table.HasCheckConstraint("ck_import_run_items_decision", "`Decision` IS NULL OR `Outcome` = 'Held'");
                table.HasCheckConstraint(
                    "ck_import_run_items_decision_person",
                    "(COALESCE(`Decision`, '') = 'SamePerson') = (`DecisionPersonId` IS NOT NULL)");
            });
            item.Property(i => i.Origin).HasMaxLength(200);
            item.Property(i => i.ExternalId).HasMaxLength(40);
            item.Property(i => i.Name).HasMaxLength(200);
            item.Property(i => i.Outcome).HasConversion<string>().HasMaxLength(20);
            item.Property(i => i.Detail).HasColumnType("text");
            item.Property(i => i.Decision).HasConversion<string>().HasMaxLength(20);
            item.HasIndex(i => new { i.RunId, i.ExternalId });

            item.HasOne(i => i.Run)
                .WithMany(r => r.Items)
                .HasForeignKey(i => i.RunId)
                .OnDelete(DeleteBehavior.Restrict);

            item.HasOne(i => i.Person)
                .WithMany()
                .HasForeignKey(i => i.PersonId)
                .OnDelete(DeleteBehavior.Restrict);

            item.HasOne(i => i.DecisionPerson)
                .WithMany()
                .HasForeignKey(i => i.DecisionPersonId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // El catálogo de municipios del INE (MUN01, D-29): un municipio por código, con su fuente.
        modelBuilder.Entity<Municipality>(municipality =>
        {
            municipality.ToTable("municipalities", table =>
            {
                table.HasCheckConstraint("ck_municipalities_ine_code", "`IneCode` REGEXP '^[0-9]{5}$'");
                table.HasCheckConstraint("ck_municipalities_reference_year", "`ReferenceYear` BETWEEN 1900 AND 2999");
            });
            municipality.Property(m => m.IneCode).HasMaxLength(5).IsFixedLength();
            municipality.HasIndex(m => m.IneCode).IsUnique();
            municipality.Property(m => m.Name).HasMaxLength(200);
            municipality.Property(m => m.Slug).HasMaxLength(120);
            municipality.HasIndex(m => m.Slug).IsUnique();

            municipality.HasOne(m => m.Source)
                .WithMany()
                .HasForeignKey(m => m.SourceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Retribuciones, dietas e indemnizaciones (T16, D-38).
        modelBuilder.Entity<EconomicConcept>(concept =>
        {
            concept.ToTable("economic_concepts", table =>
            {
                table.HasCheckConstraint("ck_economic_concepts_nature", "`Nature` IN ('Scale','Declared','Paid')");
                table.HasCheckConstraint("ck_economic_concepts_unit",
                    "`Unit` IS NULL OR `Unit` IN ('Monthly','Yearly','Daily','PerSession','PerKilometre','OneOff')");

                // Un baremo es de un cargo de una institución; lo declarado y lo pagado, de una
                // persona por su cargo. Así un mismo importe no puede pasar de una naturaleza a otra
                // sin cambiar también a quién se refiere.
                table.HasCheckConstraint("ck_economic_concepts_scope", """
                    (`Nature` = 'Scale' AND `InstitutionId` IS NOT NULL AND `Role` IS NOT NULL AND `PositionId` IS NULL)
                    OR (`Nature` <> 'Scale' AND `PositionId` IS NOT NULL AND `InstitutionId` IS NULL AND `Role` IS NULL)
                    """);

                // Un importe lleva su moneda y su unidad. Sin importe no hay moneda: la ausencia no
                // se rellena con 0.
                table.HasCheckConstraint("ck_economic_concepts_amount",
                    "`Amount` IS NULL OR (`Amount` >= 0 AND `Unit` IS NOT NULL)");
                // La columna no distingue mayúsculas: «c» hace que el código vaya en mayúsculas, como en ISO 4217.
                table.HasCheckConstraint("ck_economic_concepts_currency",
                    "(`Amount` IS NULL) = (`Currency` IS NULL) AND (`Currency` IS NULL OR REGEXP_LIKE(`Currency`, '^[A-Z]{3}$', 'c'))");
                table.HasCheckConstraint("ck_economic_concepts_dates", DatesInOrder);
                table.HasCheckConstraint("ck_economic_concepts_status", "`Status` IN ('Draft','Published','Retired')");
            });
            concept.Property(c => c.Status).HasConversion<string>().HasMaxLength(16);
            concept.Property(c => c.Version).IsConcurrencyToken();
            concept.Property(c => c.Name).HasMaxLength(200);
            concept.Property(c => c.Nature).HasConversion<string>().HasMaxLength(12);
            concept.Property(c => c.Role).HasMaxLength(120);
            concept.Property(c => c.Amount).HasPrecision(12, 2);
            concept.Property(c => c.Currency).HasMaxLength(3).IsFixedLength();
            concept.Property(c => c.Unit).HasConversion<string>().HasMaxLength(16);
            concept.Property(c => c.Reference).HasMaxLength(200);

            concept.HasOne(c => c.Institution)
                .WithMany()
                .HasForeignKey(c => c.InstitutionId)
                .OnDelete(DeleteBehavior.Restrict);
            concept.HasOne(c => c.Position)
                .WithMany()
                .HasForeignKey(c => c.PositionId)
                .OnDelete(DeleteBehavior.Restrict);
            concept.HasOne(c => c.Source)
                .WithMany()
                .HasForeignKey(c => c.SourceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Declaraciones de bienes (T19, D-41): un documento por persona y fecha, y sus partidas.
        modelBuilder.Entity<AssetDeclaration>(declaration =>
        {
            declaration.ToTable("asset_declarations", table =>
            {
                table.HasCheckConstraint("ck_asset_declarations_reason",
                    "`Reason` IS NULL OR `Reason` IN ('Start','Change','End')");
                table.HasCheckConstraint("ck_asset_declarations_status", "`Status` IN ('Draft','Published','Retired')");
            });
            declaration.Property(d => d.Reason).HasConversion<string>().HasMaxLength(8);
            declaration.Property(d => d.Reference).HasMaxLength(200);
            declaration.Property(d => d.Status).HasConversion<string>().HasMaxLength(16);
            declaration.Property(d => d.Version).IsConcurrencyToken();
            declaration.HasIndex(d => new { d.PersonId, d.DeclaredOn }).IsUnique();

            declaration.HasOne(d => d.Person)
                .WithMany()
                .HasForeignKey(d => d.PersonId)
                .OnDelete(DeleteBehavior.Restrict);
            declaration.HasOne(d => d.Source)
                .WithMany()
                .HasForeignKey(d => d.SourceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AssetDeclarationItem>(item =>
        {
            item.ToTable("asset_declaration_items", table =>
            {
                table.HasCheckConstraint("ck_asset_declaration_items_category",
                    "`Category` IN ('RealEstate','Deposits','Securities','Vehicles','Debts','Other')");
                table.HasCheckConstraint("ck_asset_declaration_items_right",
                    "`OwnershipRight` IS NULL OR `OwnershipRight` IN ('FullOwnership','BareOwnership','Usufruct','Other')");
                table.HasCheckConstraint("ck_asset_declaration_items_share",
                    "`SharePercent` IS NULL OR (`SharePercent` > 0 AND `SharePercent` <= 100)");

                // Un valor solo con «valor informado»; «no consta» no lleva cifra, y la ausencia no
                // se rellena con 0. El estado no tiene valor por defecto: hay que decirlo.
                table.HasCheckConstraint("ck_asset_declaration_items_value",
                    "`ValueStatus` IN ('Reported','NotStated') AND (`ValueStatus` = 'Reported') = (`Value` IS NOT NULL) AND (`Value` IS NULL OR `Value` >= 0)");
                // Como en los conceptos económicos: «c» exige el código en mayúsculas.
                table.HasCheckConstraint("ck_asset_declaration_items_currency",
                    "(`Value` IS NULL) = (`Currency` IS NULL) AND (`Currency` IS NULL OR REGEXP_LIKE(`Currency`, '^[A-Z]{3}$', 'c'))");
            });
            item.Property(i => i.Category).HasConversion<string>().HasMaxLength(16);
            item.Property(i => i.OwnershipRight).HasConversion<string>().HasMaxLength(16);
            item.Property(i => i.SharePercent).HasPrecision(5, 2);
            item.Property(i => i.ValueStatus).HasConversion<string>().HasMaxLength(12);
            item.Property(i => i.Value).HasPrecision(14, 2);
            item.Property(i => i.Currency).HasMaxLength(3).IsFixedLength();
            item.Property(i => i.Reference).HasMaxLength(200);
            item.HasIndex(i => new { i.AssetDeclarationId, i.Position }).IsUnique();

            item.HasOne(i => i.AssetDeclaration)
                .WithMany(d => d.Items)
                .HasForeignKey(i => i.AssetDeclarationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Solicitudes de rectificación (T21, D-43): privadas, con su rastro.
        modelBuilder.Entity<RectificationRequest>(request =>
        {
            request.ToTable("rectification_requests", table =>
            {
                // Cada solicitud es de un solo dato, como una entrada del historial.
                table.HasCheckConstraint("ck_rectification_requests_one_record",
                    "(`StatementId` IS NOT NULL) + (`PolicyId` IS NOT NULL) + (`EconomicConceptId` IS NOT NULL) + (`AssetDeclarationId` IS NOT NULL) + (`PersonId` IS NOT NULL) + (`PartyId` IS NOT NULL) = 1");
                table.HasCheckConstraint("ck_rectification_requests_status",
                    "`Status` IN ('Received','InReview','Accepted','Rejected')");

                // Abierta: sin nota ni cambio. Aceptada: con nota y un solo cambio aplicado.
                // Rechazada: con nota y sin cambio. Resuelta, sin contacto (D-43).
                table.HasCheckConstraint("ck_rectification_requests_resolution", """
                    (`Status` IN ('Received','InReview') AND `EditorialNote` IS NULL AND `AppliedRevisionId` IS NULL AND `AppliedPolicyRevisionId` IS NULL)
                    OR (`Status` = 'Accepted' AND `EditorialNote` IS NOT NULL AND `Contact` IS NULL
                        AND (`AppliedRevisionId` IS NOT NULL) + (`AppliedPolicyRevisionId` IS NOT NULL) = 1)
                    OR (`Status` = 'Rejected' AND `EditorialNote` IS NOT NULL AND `Contact` IS NULL
                        AND `AppliedRevisionId` IS NULL AND `AppliedPolicyRevisionId` IS NULL)
                    """);
            });
            request.Property(r => r.Reason).HasMaxLength(2000);
            request.Property(r => r.EvidenceUrl).HasMaxLength(2048);
            request.Property(r => r.Contact).HasMaxLength(200);
            request.Property(r => r.Status).HasConversion<string>().HasMaxLength(12);
            request.Property(r => r.EditorialNote).HasMaxLength(500);
            request.Property(r => r.Version).IsConcurrencyToken();

            // Un cambio del historial responde, como mucho, a una solicitud.
            request.HasIndex(r => r.AppliedRevisionId).IsUnique();
            request.HasIndex(r => r.AppliedPolicyRevisionId).IsUnique();
            request.HasIndex(r => r.Status);

            request.HasOne(r => r.Statement).WithMany().HasForeignKey(r => r.StatementId).OnDelete(DeleteBehavior.Restrict);
            request.HasOne(r => r.Policy).WithMany().HasForeignKey(r => r.PolicyId).OnDelete(DeleteBehavior.Restrict);
            request.HasOne(r => r.EconomicConcept).WithMany().HasForeignKey(r => r.EconomicConceptId).OnDelete(DeleteBehavior.Restrict);
            request.HasOne(r => r.AssetDeclaration).WithMany().HasForeignKey(r => r.AssetDeclarationId).OnDelete(DeleteBehavior.Restrict);
            request.HasOne(r => r.Person).WithMany().HasForeignKey(r => r.PersonId).OnDelete(DeleteBehavior.Restrict);
            request.HasOne(r => r.Party).WithMany().HasForeignKey(r => r.PartyId).OnDelete(DeleteBehavior.Restrict);
            request.HasOne(r => r.AppliedRevision)
                .WithOne(r => r.RectificationRequest)
                .HasForeignKey<RectificationRequest>(r => r.AppliedRevisionId)
                .OnDelete(DeleteBehavior.Restrict);
            request.HasOne(r => r.AppliedPolicyRevision)
                .WithOne(r => r.RectificationRequest)
                .HasForeignKey<RectificationRequest>(r => r.AppliedPolicyRevisionId)
                .OnDelete(DeleteBehavior.Restrict);
            request.HasMany(r => r.Events).WithOne().HasForeignKey(e => e.RectificationRequestId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RectificationEvent>(step =>
        {
            step.ToTable("rectification_events", table =>
                table.HasCheckConstraint("ck_rectification_events_status",
                    "`Status` IN ('Received','InReview','Accepted','Rejected')"));
            step.Property(e => e.Status).HasConversion<string>().HasMaxLength(12);
            step.Property(e => e.Note).HasMaxLength(500);
            step.HasOne(e => e.Account).WithMany().HasForeignKey(e => e.AccountId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampTimes();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        StampTimes();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void StampTimes()
    {
        // En microsegundos, lo que guarda datetime(6): así el UpdatedAt que devuelve la API tras
        // guardar es el mismo que se lee después de la base, y el formulario que lo envía de
        // vuelta (D-25) no choca consigo mismo.
        var now = DateTime.UtcNow;
        now = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
        foreach (var entry in ChangeTracker.Entries<ITimestamped>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }
    }
}

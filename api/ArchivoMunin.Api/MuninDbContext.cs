using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;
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
    public DbSet<Party> Parties => Set<Party>();
    public DbSet<Person> People => Set<Person>();
    public DbSet<Source> Sources => Set<Source>();
    public DbSet<Statement> Statements => Set<Statement>();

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
        modelBuilder.Entity<Party>(party =>
        {
            party.ToTable("parties");
            party.Property(p => p.Slug).HasMaxLength(120);
            party.HasIndex(p => p.Slug).IsUnique();
            party.Property(p => p.Name).HasMaxLength(200);
            party.Property(p => p.ShortName).HasMaxLength(40);
        });

        modelBuilder.Entity<Person>(person =>
        {
            person.ToTable("people");
            person.Property(p => p.Slug).HasMaxLength(120);
            person.HasIndex(p => p.Slug).IsUnique();
            person.Property(p => p.FullName).HasMaxLength(200);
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
            statement.Property(s => s.Text).HasColumnType("text");
            statement.Property(s => s.Reference).HasMaxLength(200);
            statement.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
            statement.HasIndex(s => new { s.PersonId, s.StatedOn });

            statement.HasOne(s => s.Person)
                .WithMany(p => p.Statements)
                .HasForeignKey(s => s.PersonId)
                .OnDelete(DeleteBehavior.Restrict);

            statement.HasOne(s => s.Source)
                .WithMany()
                .HasForeignKey(s => s.SourceId)
                .OnDelete(DeleteBehavior.Restrict);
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
        var now = DateTime.UtcNow;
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

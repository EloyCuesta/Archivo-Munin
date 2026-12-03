namespace ArchivoMunin.Api.Model;

/// <summary>Fechas de alta y de último cambio, en UTC. Las pone MuninDbContext al guardar.</summary>
public interface ITimestamped
{
    DateTime CreatedAt { get; set; }
    DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Un partido político. La pertenencia de cada persona, con sus fechas, está en
/// <see cref="Membership"/>.
/// </summary>
public sealed class Party : ITimestamped
{
    public int Id { get; set; }

    /// <summary>Identificador estable para la URL pública.</summary>
    public required string Slug { get; set; }

    public required string Name { get; set; }

    /// <summary>Siglas, si las tiene.</summary>
    public string? ShortName { get; set; }

    /// <summary>Dato ficticio de demostración, no un partido real.</summary>
    public bool IsDemo { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Una persona con cargo público. Sus cargos están en <see cref="Position"/> y sus
/// partidos y grupos, en <see cref="Membership"/>, cada uno con su periodo.
/// </summary>
public sealed class Person : ITimestamped
{
    public int Id { get; set; }

    /// <summary>Identificador estable para la URL pública (/politicos/[slug]).</summary>
    public required string Slug { get; set; }

    public required string FullName { get; set; }

    /// <summary>Dato ficticio de demostración, no una persona real.</summary>
    public bool IsDemo { get; set; }

    public List<Statement> Statements { get; } = [];

    public List<Position> Positions { get; } = [];

    public List<Membership> Memberships { get; } = [];

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>El documento del que sale un dato: un Diario de Sesiones, un acta, un programa…</summary>
public sealed class Source : ITimestamped
{
    public int Id { get; set; }

    public required string Url { get; set; }

    public required string Title { get; set; }

    /// <summary>Quién publica el documento, por ejemplo «Congreso de los Diputados».</summary>
    public string? Publisher { get; set; }

    /// <summary>Fecha del documento, si consta.</summary>
    public DateOnly? PublishedOn { get; set; }

    /// <summary>Fecha en que se consultó la fuente.</summary>
    public DateOnly AccessedOn { get; set; }

    /// <summary>Fuente ficticia de demostración.</summary>
    public bool IsDemo { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public enum StatementStatus
{
    /// <summary>Privada: no aparece en la web pública.</summary>
    Draft,

    /// <summary>Pública. Exige una fuente (la base lo comprueba).</summary>
    Published,
}

/// <summary>Una cita de una persona, con la fecha en que la dijo y su fuente.</summary>
public sealed class Statement : ITimestamped
{
    public int Id { get; set; }

    public int PersonId { get; set; }
    public Person Person { get; set; } = null!;

    /// <summary>Puede faltar en un borrador; una declaración publicada siempre la tiene.</summary>
    public int? SourceId { get; set; }
    public Source? Source { get; set; }

    /// <summary>El texto de la cita.</summary>
    public required string Text { get; set; }

    /// <summary>Fecha del hecho: cuándo lo dijo.</summary>
    public DateOnly StatedOn { get; set; }

    /// <summary>Página, minuto o sección dentro de la fuente, cuando existe.</summary>
    public string? Reference { get; set; }

    public StatementStatus Status { get; set; }

    /// <summary>Cita ficticia de demostración.</summary>
    public bool IsDemo { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

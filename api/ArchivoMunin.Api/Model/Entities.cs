namespace ArchivoMunin.Api.Model;

/// <summary>Fechas de alta y de último cambio, en UTC. Las pone MuninDbContext al guardar.</summary>
public interface ITimestamped
{
    DateTime CreatedAt { get; set; }
    DateTime UpdatedAt { get; set; }
}

/// <summary>Si un partido o una persona se ven en la web pública (D-24).</summary>
public enum PublicationStatus
{
    /// <summary>Privado: solo se ve en el panel.</summary>
    Draft,

    /// <summary>Público. Exige la fuente de su nombre (la base lo comprueba).</summary>
    Published,
}

/// <summary>
/// Un partido político. La pertenencia de cada persona, con sus fechas, está en
/// <see cref="Membership"/>.
/// </summary>
public sealed class Party : ITimestamped
{
    public int Id { get; set; }

    /// <summary>
    /// Identificador estable para la URL pública (/partidos/[slug]). Se puede cambiar mientras
    /// es un borrador; desde que se publica, no cambia.
    /// </summary>
    public required string Slug { get; set; }

    public required string Name { get; set; }

    /// <summary>Siglas, si las tiene.</summary>
    public string? ShortName { get; set; }

    public PublicationStatus Status { get; set; }

    /// <summary>
    /// El documento que acredita el nombre y las siglas: el Registro de Partidos Políticos o el
    /// BOE. Puede faltar en un borrador; un partido publicado siempre la tiene.
    /// </summary>
    public int? SourceId { get; set; }
    public Source? Source { get; set; }

    /// <summary>Página o sección de la fuente donde constan, cuando existe.</summary>
    public string? Reference { get; set; }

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

    /// <summary>
    /// Identificador estable para la URL pública (/politicos/[slug]). Se puede cambiar
    /// mientras es un borrador; desde que se publica, no cambia.
    /// </summary>
    public required string Slug { get; set; }

    public required string FullName { get; set; }

    public PublicationStatus Status { get; set; }

    /// <summary>
    /// El documento que acredita el nombre: la ficha oficial de su cargo o el BOE. Puede faltar
    /// en un borrador; una persona publicada siempre la tiene.
    /// </summary>
    public int? SourceId { get; set; }
    public Source? Source { get; set; }

    /// <summary>Página o sección de la fuente donde consta, cuando existe.</summary>
    public string? Reference { get; set; }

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

    /// <summary>
    /// La última actualización de los datos según la institución que los publica, si la da. En lo
    /// importado del Congreso, la de los ficheros abiertos de los que sale, que su aviso legal pide
    /// mencionar (D-28). El panel no la escribe.
    /// </summary>
    public DateOnly? LastUpdatedOn { get; set; }

    /// <summary>Fuente ficticia de demostración.</summary>
    public bool IsDemo { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Si una cita se ve en la web. Una cita pasa de borrador a publicada y de cualquiera de los dos
/// a retirada; nunca vuelve atrás (D-25).
/// </summary>
public enum StatementStatus
{
    /// <summary>Privada: no aparece en la web pública.</summary>
    Draft,

    /// <summary>Pública. Exige una fuente (la base lo comprueba).</summary>
    Published,

    /// <summary>
    /// Retirada: deja de verse en la ficha, los listados y la búsqueda, y queda en el panel con
    /// su historial. No se borra ni se vuelve a publicar.
    /// </summary>
    Retired,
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

    /// <summary>Los temas de los que habla (tabla statement_topics). Puede no tener ninguno.</summary>
    public List<Topic> Topics { get; } = [];

    /// <summary>Su historial de cambios en el panel (D-25).</summary>
    public List<Revision> Revisions { get; } = [];

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Un tema con el que se etiquetan las declaraciones para buscarlas: vivienda, sanidad,
/// impuestos… Es un catálogo del archivo, no un dato de una fuente (D-20): los tres primeros
/// los crea una migración. Quién asigna y amplía los temas está pendiente de decidir.
/// </summary>
public sealed class Topic : ITimestamped
{
    public int Id { get; set; }

    /// <summary>Identificador estable para la URL de la búsqueda (/buscar?tema=[slug]).</summary>
    public required string Slug { get; set; }

    public required string Name { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

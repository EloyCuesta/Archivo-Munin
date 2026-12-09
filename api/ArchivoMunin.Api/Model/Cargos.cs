namespace ArchivoMunin.Api.Model;

/// <summary>El ámbito de una institución: el Estado o una comunidad autónoma (CAN01).</summary>
public enum InstitutionScope
{
    /// <summary>De ámbito estatal, como el Congreso.</summary>
    State,

    /// <summary>De una comunidad autónoma, como el Parlamento de Cantabria. Lleva su territorio.</summary>
    Regional,
}

/// <summary>
/// El órgano donde se ejerce un cargo: el Congreso o un parlamento autonómico. Una sola tabla
/// para todos: el ámbito los distingue.
/// </summary>
public sealed class Institution : ITimestamped
{
    public int Id { get; set; }

    /// <summary>Identificador estable, para URL y filtros.</summary>
    public required string Slug { get; set; }

    public required string Name { get; set; }

    /// <summary>Nombre corto, si lo tiene.</summary>
    public string? ShortName { get; set; }

    public InstitutionScope Scope { get; set; }

    /// <summary>La comunidad autónoma de una institución autonómica: «Cantabria». Vacío en las estatales.</summary>
    public string? Territory { get; set; }

    /// <summary>
    /// La fuente del nombre, el ámbito y el territorio. Vacía en las que se dieron de alta antes
    /// de CAN01 y en las que da de alta el importador del Congreso.
    /// </summary>
    public int? SourceId { get; set; }
    public Source? Source { get; set; }

    /// <summary>Dónde están esos datos dentro de la fuente.</summary>
    public string? Reference { get; set; }

    /// <summary>Institución ficticia de demostración.</summary>
    public bool IsDemo { get; set; }

    public List<Legislature> Legislatures { get; } = [];

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>El periodo entre dos elecciones de una institución, por ejemplo «XV legislatura».</summary>
public sealed class Legislature : ITimestamped
{
    public int Id { get; set; }

    public int InstitutionId { get; set; }
    public Institution Institution { get; set; } = null!;

    /// <summary>Su nombre dentro de la institución, por ejemplo «XV legislatura».</summary>
    public required string Name { get; set; }

    public DateOnly StartsOn { get; set; }

    /// <summary>Vacía mientras la legislatura sigue abierta.</summary>
    public DateOnly? EndsOn { get; set; }

    /// <summary>
    /// La fuente del nombre y de las fechas. Vacía en las que se dieron de alta antes de CAN01 y
    /// en las que da de alta el importador del Congreso, cuyas fechas vienen del lote.
    /// </summary>
    public int? SourceId { get; set; }
    public Source? Source { get; set; }

    /// <summary>Dónde están el nombre y las fechas dentro de la fuente.</summary>
    public string? Reference { get; set; }

    /// <summary>Legislatura ficticia de demostración.</summary>
    public bool IsDemo { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Un grupo parlamentario de una legislatura. No es un partido: puede reunir a varios
/// y cambia de una legislatura a otra.
/// </summary>
public sealed class ParliamentaryGroup : ITimestamped
{
    public int Id { get; set; }

    public int LegislatureId { get; set; }
    public Legislature Legislature { get; set; } = null!;

    public required string Name { get; set; }

    /// <summary>Siglas o nombre corto, si lo tiene.</summary>
    public string? ShortName { get; set; }

    /// <summary>
    /// Desde cuándo existe, según su fuente (CAN02). Vacío si no consta: entonces vale el inicio
    /// de su legislatura.
    /// </summary>
    public DateOnly? StartsOn { get; set; }

    /// <summary>Hasta cuándo, si se disolvió antes del fin de su legislatura. Vacío si no consta.</summary>
    public DateOnly? EndsOn { get; set; }

    /// <summary>
    /// La fuente del nombre y del periodo: en un parlamento, el escrito de constitución publicado en
    /// su boletín. Vacía en los grupos que da de alta el importador del Congreso (D-26).
    /// </summary>
    public int? SourceId { get; set; }
    public Source? Source { get; set; }

    /// <summary>Dónde están el nombre y el periodo dentro de la fuente.</summary>
    public string? Reference { get; set; }

    /// <summary>Los partidos a los que lo vincula una fuente (CAN02).</summary>
    public List<ParliamentaryGroupParty> Parties { get; } = [];

    /// <summary>Grupo ficticio de demostración.</summary>
    public bool IsDemo { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Un grupo parlamentario y un partido que una fuente vincula: el partido de la lista por la que
/// se eligieron sus miembros, como lo dice el boletín al publicar su constitución (CAN02, D-32).
/// No es una pertenencia de nadie ni hace del grupo el partido: dos grupos de cámaras distintas
/// pueden vincularse al mismo partido y siguen siendo dos grupos.
/// </summary>
public sealed class ParliamentaryGroupParty : ITimestamped
{
    public int Id { get; set; }

    public int ParliamentaryGroupId { get; set; }
    public ParliamentaryGroup ParliamentaryGroup { get; set; } = null!;

    public int PartyId { get; set; }
    public Party Party { get; set; } = null!;

    /// <summary>La fuente del vínculo. Obligatoria.</summary>
    public int SourceId { get; set; }
    public Source Source { get; set; } = null!;

    /// <summary>Dónde lo dice, con su texto: «de la lista del Partido Popular».</summary>
    public string? Reference { get; set; }

    /// <summary>Vínculo ficticio de demostración.</summary>
    public bool IsDemo { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Un cargo de una persona en una legislatura (y por tanto en su institución), con su
/// periodo y la fuente que lo acredita. Una persona puede tener varios.
/// </summary>
public sealed class Position : ITimestamped
{
    public int Id { get; set; }

    public int PersonId { get; set; }
    public Person Person { get; set; } = null!;

    public int LegislatureId { get; set; }
    public Legislature Legislature { get; set; } = null!;

    /// <summary>El cargo tal como lo nombra la fuente, por ejemplo «Diputada por Madrid».</summary>
    public required string Title { get; set; }

    /// <summary>Inicio del cargo. Vacío si no consta en la fuente.</summary>
    public DateOnly? StartsOn { get; set; }

    /// <summary>Fin del cargo. Vacío si la fuente no da fecha de fin.</summary>
    public DateOnly? EndsOn { get; set; }

    /// <summary>
    /// El identificador que da la institución a este cargo, si viene de una importación: en el
    /// Congreso, el <c>codParlamentario</c> de la ficha del diputado en esa legislatura (D-26). Es
    /// único dentro de la legislatura, y una importación reconoce por él lo que ya cargó.
    /// </summary>
    public string? ExternalId { get; set; }

    /// <summary>
    /// La formación electoral (la candidatura) por la que se obtuvo el cargo, tal como figura en
    /// la fuente: un partido, una federación o una coalición. No es una pertenencia a un partido
    /// (D-26). Vacía si no consta o si el cargo no es electivo.
    /// </summary>
    public string? ElectoralList { get; set; }

    /// <summary>
    /// En un cargo importado, el último día en que alguien abrió su ficha y la comparó con lo
    /// importado (<c>importar-diputados comprobar</c>, D-27). Vacío hasta entonces: la persona no
    /// se puede publicar.
    /// </summary>
    public DateOnly? CheckedOn { get; set; }

    public int SourceId { get; set; }
    public Source Source { get; set; } = null!;

    /// <summary>Página, sección o registro dentro de la fuente, cuando existe.</summary>
    public string? Reference { get; set; }

    /// <summary>Cargo ficticio de demostración.</summary>
    public bool IsDemo { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// La pertenencia de una persona a un partido o a un grupo parlamentario (exactamente uno
/// de los dos; la base lo comprueba), con su periodo y su fuente. El partido o el grupo de
/// una fecha se calcula con estos periodos, no se guarda en cada acto.
/// </summary>
public sealed class Membership : ITimestamped
{
    public int Id { get; set; }

    public int PersonId { get; set; }
    public Person Person { get; set; } = null!;

    public int? PartyId { get; set; }
    public Party? Party { get; set; }

    public int? ParliamentaryGroupId { get; set; }
    public ParliamentaryGroup? ParliamentaryGroup { get; set; }

    /// <summary>Inicio de la pertenencia. Vacío si no consta: entonces no se atribuye a ningún acto.</summary>
    public DateOnly? StartsOn { get; set; }

    /// <summary>Fin de la pertenencia. Vacío si la fuente no da fecha de fin.</summary>
    public DateOnly? EndsOn { get; set; }

    public int SourceId { get; set; }
    public Source Source { get; set; } = null!;

    /// <summary>Página, sección o registro dentro de la fuente, cuando existe.</summary>
    public string? Reference { get; set; }

    /// <summary>Pertenencia ficticia de demostración.</summary>
    public bool IsDemo { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

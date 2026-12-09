namespace ArchivoMunin.Api.Model;

/// <summary>Qué hace una ejecución de <c>importar-diputados</c> (D-27).</summary>
public enum ImportAction
{
    /// <summary>Vista previa: lee el lote y lo compara con la base. Solo escribe en el registro.</summary>
    Preview,

    /// <summary>Decisión sobre una fila retenida de una vista previa: la misma persona u otra.</summary>
    Decide,

    /// <summary>Aplicación de una vista previa ya revisada: crea las altas y los duplicados decididos.</summary>
    Apply,

    /// <summary>Comprobación de la ficha de un cargo importado: renueva la fecha de consulta de su fuente.</summary>
    Check,
}

/// <summary>Cómo queda una fila del lote frente a la base (D-27).</summary>
public enum ImportOutcome
{
    /// <summary>Alta: su identificador no está en la legislatura y nadie de la base tiene su nombre.</summary>
    New,

    /// <summary>Ya importada, y la base dice lo mismo que el lote.</summary>
    Match,

    /// <summary>
    /// Ya importada, y la base dice otra cosa: por un cambio oficial entre dos lotes o por una
    /// corrección del panel. No se toca; queda para revisar.
    /// </summary>
    Conflict,

    /// <summary>Posible duplicado: alguien de la base, u otra fila del lote, tiene su nombre. Espera una decisión.</summary>
    Held,

    /// <summary>La fila no se puede importar: falta un dato, una fecha no cuadra o no casa con el buscador.</summary>
    Rejected,

    /// <summary>Al aplicar, un duplicado decidido como la misma persona: su cargo y su grupo se le añaden.</summary>
    Linked,

    /// <summary>Alguien ha abierto su ficha y la ha comparado con lo importado.</summary>
    Checked,
}

/// <summary>La decisión sobre una fila retenida como posible duplicado (D-27).</summary>
public enum DuplicateDecision
{
    /// <summary>Es la persona que ya está en la base: se le añaden el cargo y el grupo.</summary>
    SamePerson,

    /// <summary>Es otra persona con el mismo nombre: se da de alta aparte, con otro enlace.</summary>
    OtherPerson,
}

/// <summary>
/// Una ejecución de <c>importar-diputados</c>: qué lote leyó, qué hizo y cómo acabó, también si no
/// hizo nada (D-27). Es el registro de lo que cambian las importaciones, que no pasan por el
/// historial del panel. No es un dato publicable.
/// </summary>
public sealed class ImportRun : ITimestamped
{
    public int Id { get; set; }

    public ImportAction Action { get; set; }

    /// <summary>La carpeta del lote, tal como se escribió en el comando.</summary>
    public string? Folder { get; set; }

    /// <summary>
    /// El enlace de la institución del lote o del cargo comprobado: «congreso-de-los-diputados»,
    /// «parlamento-de-cantabria» (D-34). Null si la ejecución no llegó a saberla.
    /// </summary>
    public string? InstitutionSlug { get; set; }

    /// <summary>El número de la legislatura del lote o del cargo comprobado.</summary>
    public int? LegislatureNumber { get; set; }

    /// <summary>El día en que se descargó el lote (<c>accessedOn</c>).</summary>
    public DateOnly? AccessedOn { get; set; }

    /// <summary>
    /// SHA-256 de <c>lote.json</c> y de sus ficheros, en hexadecimal: identifica el lote
    /// exacto, para que se aplique el mismo que se revisó.
    /// </summary>
    public string? BatchHash { get; set; }

    /// <summary>En una aplicación o una decisión, la vista previa a la que se refiere.</summary>
    public int? PreviewRunId { get; set; }
    public ImportRun? PreviewRun { get; set; }

    /// <summary>
    /// El código con el que terminó: 0 si no quedó nada pendiente, 2 si quedan filas sin importar
    /// y 1 si no se hizo nada.
    /// </summary>
    public int ExitCode { get; set; }

    /// <summary>Por qué no se hizo nada, si fue así.</summary>
    public string? Error { get; set; }

    public List<ImportRunItem> Items { get; } = [];

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>Una fila del lote en una ejecución: cómo quedó y por qué (D-27).</summary>
public sealed class ImportRunItem : ITimestamped
{
    public int Id { get; set; }

    public int RunId { get; set; }
    public ImportRun Run { get; set; } = null!;

    /// <summary>Dónde está la fila: «DiputadosActivos.json, fila 3».</summary>
    public required string Origin { get; set; }

    /// <summary>El identificador de la institución (el <c>codParlamentario</c>), si se pudo leer.</summary>
    public string? ExternalId { get; set; }

    /// <summary>El nombre de la fila, si se pudo leer.</summary>
    public string? Name { get; set; }

    public ImportOutcome Outcome { get; set; }

    /// <summary>Los problemas de una fila rechazada, las diferencias de un conflicto o el motivo de una retención.</summary>
    public string? Detail { get; set; }

    /// <summary>La persona de la base: la creada, la que ya estaba o la que tiene el mismo nombre.</summary>
    public int? PersonId { get; set; }
    public Person? Person { get; set; }

    /// <summary>
    /// En una vista previa, la decisión vigente sobre una fila retenida, si ya se tomó; en una
    /// decisión, la que se tomó.
    /// </summary>
    public DuplicateDecision? Decision { get; set; }

    /// <summary>Con <see cref="DuplicateDecision.SamePerson"/>, la persona elegida.</summary>
    public int? DecisionPersonId { get; set; }
    public Person? DecisionPerson { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

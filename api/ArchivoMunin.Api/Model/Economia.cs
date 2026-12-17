namespace ArchivoMunin.Api.Model;

/// <summary>
/// La naturaleza de la cifra de un concepto económico (T16, D-38). Dice qué acredita el documento:
/// lo que corresponde a un cargo, lo que declara una persona o lo que consta pagado. Dos cifras
/// iguales de distinta naturaleza no son el mismo dato.
/// </summary>
public enum AmountNature
{
    /// <summary>Baremo: lo que corresponde a un cargo según la norma, no a una persona concreta.</summary>
    Scale,

    /// <summary>Cifra declarada: lo que declara la propia persona.</summary>
    Declared,

    /// <summary>Pago documentado: lo que consta pagado a la persona en un documento.</summary>
    Paid,
}

/// <summary>
/// A qué se refiere el importe: a cada mes, año, día, sesión o kilómetro, o a un pago puntual.
/// Importes de distinta unidad no se suman ni se comparan como si fueran iguales.
/// </summary>
public enum AmountUnit
{
    Monthly,
    Yearly,
    Daily,
    PerSession,
    PerKilometre,

    /// <summary>Un pago o una cifra puntual, no periódica.</summary>
    OneOff,
}

/// <summary>
/// Una retribución, dieta o indemnización tal como la da su fuente (T16, D-38). Un baremo es de un
/// cargo en una institución; una cifra declarada o un pago documentado es de una persona, por el
/// cargo que ocupa (la base lo comprueba). Sin cuantía documentada, el importe queda vacío: nunca 0.
/// Desde T17 tiene estado y se edita en el panel.
/// </summary>
public sealed class EconomicConcept : ITimestamped
{
    public int Id { get; set; }

    /// <summary>El concepto como lo nombra la fuente, por ejemplo «Asignación constitucional».</summary>
    public required string Name { get; set; }

    public AmountNature Nature { get; set; }

    /// <summary>
    /// En un baremo, la institución donde rige. Vacía en una cifra declarada o en un pago, que
    /// llevan el cargo de la persona.
    /// </summary>
    public int? InstitutionId { get; set; }
    public Institution? Institution { get; set; }

    /// <summary>
    /// En un baremo, el cargo como lo nombra la norma: «Diputado», «Portavoz de grupo». No es una
    /// fila de <c>positions</c>, que son cargos de personas.
    /// </summary>
    public string? Role { get; set; }

    /// <summary>
    /// En una cifra declarada o en un pago, el cargo de la persona que la declara o la recibe (y,
    /// con él, la persona). Vacío en un baremo.
    /// </summary>
    public int? PositionId { get; set; }
    public Position? Position { get; set; }

    /// <summary>El importe, si consta en la fuente. Vacío si no consta: nunca 0 por defecto.</summary>
    public decimal? Amount { get; set; }

    /// <summary>Código ISO 4217 de la moneda, como «EUR». Va si y solo si hay importe.</summary>
    public string? Currency { get; set; }

    /// <summary>A qué se refiere el importe. Obligatoria si hay importe; vacía si la fuente no la da.</summary>
    public AmountUnit? Unit { get; set; }

    /// <summary>Desde cuándo rige o a qué periodo se refiere. Vacío si no consta en la fuente.</summary>
    public DateOnly? StartsOn { get; set; }

    /// <summary>Hasta cuándo rige o a qué periodo se refiere. Vacío si no consta o sigue vigente.</summary>
    public DateOnly? EndsOn { get; set; }

    public int SourceId { get; set; }
    public Source Source { get; set; } = null!;

    /// <summary>Página, artículo, tabla o fila dentro de la fuente, cuando existe.</summary>
    public string? Reference { get; set; }

    /// <summary>Concepto ficticio de demostración.</summary>
    public bool IsDemo { get; set; }

    /// <summary>
    /// Borrador, publicado o retirado (T17). Solo lo publicado sale en la API pública; lo retirado
    /// no se edita ni se vuelve a publicar, como una cita (D-25).
    /// </summary>
    public StatementStatus Status { get; set; }

    /// <summary>
    /// Sube con cada cambio del panel y es el control de concurrencia, como en las posiciones
    /// (T14): un guardado que leyó una versión anterior no pisa el cambio de otro.
    /// </summary>
    public int Version { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

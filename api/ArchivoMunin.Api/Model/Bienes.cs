namespace ArchivoMunin.Api.Model;

/// <summary>
/// Por qué se presentó una declaración de bienes, si el documento lo dice: al adquirir la
/// condición, por una modificación durante el mandato o al perderla (T19, D-41).
/// </summary>
public enum AssetDeclarationReason
{
    Start,
    Change,
    End,
}

/// <summary>
/// El apartado del formulario en que figura lo declarado. La lista es cerrada para que dos
/// declaraciones se comparen por apartado sin interpretar textos libres.
/// </summary>
public enum AssetCategory
{
    /// <summary>Bienes inmuebles.</summary>
    RealEstate,

    /// <summary>Depósitos en cuentas corrientes o de ahorro, a la vista o a plazo.</summary>
    Deposits,

    /// <summary>Valores, acciones, participaciones, fondos de inversión y seguros.</summary>
    Securities,

    /// <summary>Vehículos, embarcaciones y aeronaves.</summary>
    Vehicles,

    /// <summary>Deudas: préstamos y créditos.</summary>
    Debts,

    /// <summary>Lo que el formulario declara en otro apartado.</summary>
    Other,
}

/// <summary>El derecho que se declara sobre el bien, si consta.</summary>
public enum AssetRight
{
    /// <summary>Pleno dominio.</summary>
    FullOwnership,

    /// <summary>Nuda propiedad.</summary>
    BareOwnership,

    Usufruct,

    /// <summary>Otro derecho que da la fuente.</summary>
    Other,
}

/// <summary>
/// Si la fuente da una cifra para lo declarado. Es obligatorio y no tiene valor por defecto: un
/// 0 solo entra si alguien dice que la fuente lo informa.
/// </summary>
public enum AssetValueStatus
{
    /// <summary>Valor informado: la fuente da la cifra, que puede ser 0.</summary>
    Reported,

    /// <summary>No consta: la fuente no da cifra. No hay valor ni moneda.</summary>
    NotStated,
}

/// <summary>
/// Una declaración de bienes: el documento que presenta una persona en una fecha (T19, D-41).
/// Cada documento es una fila; una persona tiene una por fecha. Guarda lo que declara el
/// documento, no el patrimonio actual de la persona.
/// </summary>
public sealed class AssetDeclaration : ITimestamped
{
    public int Id { get; set; }

    public int PersonId { get; set; }
    public Person Person { get; set; } = null!;

    /// <summary>La fecha del documento.</summary>
    public DateOnly DeclaredOn { get; set; }

    /// <summary>Inicio, modificación o cese del mandato. Vacío si el documento no lo dice.</summary>
    public AssetDeclarationReason? Reason { get; set; }

    /// <summary>El documento oficial. Obligatoria.</summary>
    public int SourceId { get; set; }
    public Source Source { get; set; } = null!;

    /// <summary>Página o boletín dentro de la fuente, cuando existe.</summary>
    public string? Reference { get; set; }

    public bool IsDemo { get; set; }

    /// <summary>Borrador, publicado o retirado, como un concepto económico (D-39).</summary>
    public StatementStatus Status { get; set; }

    /// <summary>Sube con cada cambio y es el control de concurrencia, como en los conceptos económicos.</summary>
    public int Version { get; set; }

    public List<AssetDeclarationItem> Items { get; set; } = [];

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Cada partida de una declaración de bienes: su apartado, el derecho y el porcentaje que se
/// declaran y su valor, si consta. No guarda direcciones, referencias catastrales, matrículas,
/// números de cuenta ni otros identificadores (D-41).
/// </summary>
public sealed class AssetDeclarationItem : ITimestamped
{
    public int Id { get; set; }

    public int AssetDeclarationId { get; set; }
    public AssetDeclaration AssetDeclaration { get; set; } = null!;

    /// <summary>El orden de la partida en el documento, para conservarlo al mostrarla.</summary>
    public int Position { get; set; }

    public AssetCategory Category { get; set; }

    /// <summary>El derecho sobre el bien. Vacío si no consta.</summary>
    public AssetRight? OwnershipRight { get; set; }

    /// <summary>El porcentaje de titularidad, mayor que 0 y hasta 100. Vacío si no consta.</summary>
    public decimal? SharePercent { get; set; }

    public AssetValueStatus ValueStatus { get; set; }

    /// <summary>La cifra que da la fuente. Solo con valor informado: nunca 0 por defecto.</summary>
    public decimal? Value { get; set; }

    /// <summary>Código ISO 4217, como «EUR». Va si y solo si hay valor.</summary>
    public string? Currency { get; set; }

    /// <summary>Apartado y fila dentro del documento, cuando existe.</summary>
    public string? Reference { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

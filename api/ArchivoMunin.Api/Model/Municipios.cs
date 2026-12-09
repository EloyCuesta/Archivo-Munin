namespace ArchivoMunin.Api.Model;

/// <summary>
/// Un municipio del catálogo oficial del INE (MUN01, D-29). Solo es territorio: no lleva cargos,
/// corporaciones ni hechos políticos. Se identifica por su código INE.
/// </summary>
public sealed class Municipality : ITimestamped
{
    public int Id { get; set; }

    /// <summary>
    /// El código INE de cinco cifras, provincia (2) y municipio (3), como texto: «39075». Sin el
    /// dígito de control, que el importador comprueba.
    /// </summary>
    public required string IneCode { get; set; }

    /// <summary>La denominación tal como la da el INE, con el artículo pospuesto: «Astillero, El».</summary>
    public required string Name { get; set; }

    /// <summary>Identificador estable para las URL. Se propone al dar de alta y no cambia después.</summary>
    public required string Slug { get; set; }

    /// <summary>El año de la relación del INE de la que sale (la relación a 1 de enero de ese año).</summary>
    public int ReferenceYear { get; set; }

    /// <summary>La relación del INE que acredita el código y la denominación.</summary>
    public int SourceId { get; set; }
    public Source Source { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

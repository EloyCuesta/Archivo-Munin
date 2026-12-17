namespace ArchivoMunin.Api.Model;

/// <summary>Qué se hizo en un cambio del historial (D-25).</summary>
public enum RevisionAction
{
    /// <summary>Alta en borrador.</summary>
    Created,

    /// <summary>Cambios en un borrador, antes de publicarlo.</summary>
    Edited,

    /// <summary>Publicación: desde entonces se ve en la web.</summary>
    Published,

    /// <summary>
    /// Cambios en algo publicado, que se ven en la web al guardarlos. Exige un motivo, y la
    /// tarjeta de una cita corregida lo dice.
    /// </summary>
    Corrected,

    /// <summary>Retirada de una cita: deja de verse en la web. Exige un motivo y no tiene vuelta atrás.</summary>
    Retired,
}

/// <summary>
/// Un cambio en el historial de una cita, una persona o un partido: qué cuenta lo hizo, cuándo,
/// qué campos cambiaron y, si se corrige o se retira algo publicado, por qué (D-25). Solo lo
/// escribe el panel, y nunca se edita. No es un dato publicable: la web pública solo muestra el
/// día en que se corrigió una cita.
/// </summary>
public sealed class Revision : ITimestamped
{
    public int Id { get; set; }

    /// <summary>
    /// El registro que cambia: una cita, una persona, un partido, un concepto económico o una
    /// declaración de bienes, exactamente uno (la base lo comprueba).
    /// </summary>
    public int? StatementId { get; set; }
    public Statement? Statement { get; set; }

    public int? PersonId { get; set; }
    public Person? Person { get; set; }

    public int? PartyId { get; set; }
    public Party? Party { get; set; }

    /// <summary>Un concepto económico (T17).</summary>
    public int? EconomicConceptId { get; set; }
    public EconomicConcept? EconomicConcept { get; set; }

    /// <summary>Una declaración de bienes (T20): su publicación y su retirada.</summary>
    public int? AssetDeclarationId { get; set; }
    public AssetDeclaration? AssetDeclaration { get; set; }

    /// <summary>La cuenta del panel que hizo el cambio.</summary>
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;

    public RevisionAction Action { get; set; }

    /// <summary>Por qué se corrige o se retira. Obligatorio en esos dos casos (la base lo comprueba).</summary>
    public string? Reason { get; set; }

    /// <summary>
    /// Los campos que cambian, en JSON, con su valor antes y después:
    /// <c>{"reference": {"before": "Página 12", "after": "Página 13"}}</c>. En un alta,
    /// <c>before</c> es null.
    /// </summary>
    public required string Changes { get; set; }

    /// <summary>
    /// La solicitud de rectificación a la que responde este cambio, si una se aceptó enlazándolo
    /// (T21, D-43). La clave está en la solicitud: el cambio no se edita.
    /// </summary>
    public RectificationRequest? RectificationRequest { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

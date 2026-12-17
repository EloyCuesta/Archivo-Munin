namespace ArchivoMunin.Api.Model;

/// <summary>En qué punto está una solicitud de rectificación (T21, D-43).</summary>
public enum RectificationStatus
{
    /// <summary>Llegó desde la web y nadie la ha abierto aún.</summary>
    Received,

    /// <summary>Una cuenta del panel la está revisando.</summary>
    InReview,

    /// <summary>
    /// Aceptada: el dato se corrigió o se retiró con el flujo de siempre, y la solicitud enlaza
    /// ese cambio del historial.
    /// </summary>
    Accepted,

    /// <summary>Rechazada con una nota editorial: el dato no cambia.</summary>
    Rejected,
}

/// <summary>
/// Una solicitud de rectificación de un dato publicado, enviada desde la web (T21, D-43). Es
/// privada: ninguna ruta pública la devuelve, ni su texto ni el contacto. El contacto se borra en
/// el mismo guardado que la resuelve.
/// </summary>
public sealed class RectificationRequest : ITimestamped
{
    public int Id { get; set; }

    /// <summary>El dato afectado: exactamente uno de estos (la base lo comprueba).</summary>
    public int? StatementId { get; set; }
    public Statement? Statement { get; set; }

    public int? PolicyId { get; set; }
    public Policy? Policy { get; set; }

    public int? EconomicConceptId { get; set; }
    public EconomicConcept? EconomicConcept { get; set; }

    public int? AssetDeclarationId { get; set; }
    public AssetDeclaration? AssetDeclaration { get; set; }

    public int? PersonId { get; set; }
    public Person? Person { get; set; }

    public int? PartyId { get; set; }
    public Party? Party { get; set; }

    /// <summary>Qué está mal y por qué, con las palabras de quien la envía.</summary>
    public required string Reason { get; set; }

    /// <summary>La URL de la evidencia que aporta, si aporta una.</summary>
    public string? EvidenceUrl { get; set; }

    /// <summary>Cómo contactar con quien la envía, si lo deja. Se borra al resolverla (D-43).</summary>
    public string? Contact { get; set; }

    public RectificationStatus Status { get; set; }

    /// <summary>La nota editorial de la resolución. Obligatoria al aceptar o rechazar.</summary>
    public string? EditorialNote { get; set; }

    /// <summary>
    /// Al aceptarla, el cambio del historial que corrigió o retiró el dato: una entrada de
    /// <c>revisions</c> o, en una posición, de <c>policy_revisions</c>. Un cambio solo responde a
    /// una solicitud.
    /// </summary>
    public int? AppliedRevisionId { get; set; }
    public Revision? AppliedRevision { get; set; }

    public int? AppliedPolicyRevisionId { get; set; }
    public PolicyRevision? AppliedPolicyRevision { get; set; }

    /// <summary>Control de concurrencia: sube con cada cambio de estado.</summary>
    public int Version { get; set; }

    public List<RectificationEvent> Events { get; } = [];

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Un paso del rastro privado de una solicitud: la recepción (sin cuenta), el paso a revisión y la
/// resolución, con la cuenta y la nota. Nunca se edita.
/// </summary>
public sealed class RectificationEvent : ITimestamped
{
    public int Id { get; set; }

    public int RectificationRequestId { get; set; }

    /// <summary>El estado al que pasa la solicitud.</summary>
    public RectificationStatus Status { get; set; }

    /// <summary>La cuenta del panel. Null en la recepción, que llega sin sesión.</summary>
    public int? AccountId { get; set; }
    public Account? Account { get; set; }

    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

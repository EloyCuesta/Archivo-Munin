namespace ArchivoMunin.Api.Model;

/// <summary>Una afirmación editorial por evidencia. El titular lo determina la evidencia.</summary>
public sealed class Policy
{
    public int Id { get; set; }
    public required Topic Topic { get; set; }
    public DateOnly StartsOn { get; set; }
    public DateOnly EndsOn { get; set; }
    public required string Summary { get; set; }
    public StatementStatus Status { get; set; }
    public int Version { get; set; }
    public int? PartyId { get; set; }
    public Party? Party { get; set; }
    public int? ProgrammeId { get; set; }
    public Source? Programme { get; set; }
    public string? Reference { get; set; }
    public DateOnly? ElectionOn { get; set; }
    public int? StatementId { get; set; }
    public Statement? Statement { get; set; }
    public DateTime? StatementVersion { get; set; }
    public int? VoteId { get; set; }
    public IndividualVote? Vote { get; set; }
    public List<PolicyRevision> History { get; } = [];
}

public sealed class PolicyRevision
{
    public int Id { get; set; }
    public int PolicyId { get; set; }
    public int AccountId { get; set; }
    public int Version { get; set; }
    public required string Summary { get; set; }
    public required string Reason { get; set; }
    public StatementStatus Status { get; set; }
    public DateTime ChangedAt { get; set; }

    /// <summary>La solicitud de rectificación a la que responde, si una se aceptó enlazándola (T21, D-43).</summary>
    public RectificationRequest? RectificationRequest { get; set; }
}

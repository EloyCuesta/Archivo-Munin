namespace ArchivoMunin.Api.Model;

public enum VoteResult { Yes, No, Abstain, Absent }

public sealed class Voting
{
    public int Id { get; set; }
    public required string Slug { get; set; }
    public required string File { get; set; }
    public required string Proposal { get; set; }
    public required string Reference { get; set; }
    public DateOnly VotedOn { get; set; }
    public required string Url { get; set; }
    public required string MotionUrl { get; set; }
    public DateOnly AccessedOn { get; set; }
    public List<IndividualVote> Votes { get; } = [];
}

public sealed class IndividualVote
{
    public int Id { get; set; }
    public int VotingId { get; set; }
    public Voting Voting { get; set; } = null!;
    public int PositionId { get; set; }
    public Position Position { get; set; } = null!;
    public required string Seat { get; set; }
    public VoteResult Result { get; set; }
}

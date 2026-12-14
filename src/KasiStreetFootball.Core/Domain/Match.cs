using System.ComponentModel.DataAnnotations;

namespace KasiStreetFootball.Core.Domain;

public enum MatchStatus
{
    Scheduled,
    InProgress,
    Completed,
    Cancelled
}

public sealed class Match : BaseEntity
{
    public Guid HomeTeamId { get; set; }
    public Team HomeTeam { get; set; } = null!;

    public Guid AwayTeamId { get; set; }
    public Team AwayTeam { get; set; } = null!;

    public Guid VenueId { get; set; }
    public Venue Venue { get; set; } = null!;

    public DateTime KickoffUtc { get; set; }
    public MatchStatus Status { get; set; } = MatchStatus.Scheduled;

    [Range(0, 100)]
    public int? HomeScore { get; set; }

    [Range(0, 100)]
    public int? AwayScore { get; set; }
}

using KasiStreetFootball.Core.Domain;

namespace KasiStreetFootball.Core.Contracts;

public interface IMatchService
{
    Task<Match?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Match>> GetUpcomingAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeamStanding>> GetStandingsAsync(CancellationToken cancellationToken = default);
    Task<Match> CreateAsync(Match match, CancellationToken cancellationToken = default);
    Task<Match?> RecordResultAsync(Guid matchId, int homeScore, int awayScore, CancellationToken cancellationToken = default);
}

public sealed record TeamStanding(
    Guid TeamId,
    string TeamName,
    int Played,
    int Won,
    int Drawn,
    int Lost,
    int GoalsFor,
    int GoalsAgainst,
    int Points);

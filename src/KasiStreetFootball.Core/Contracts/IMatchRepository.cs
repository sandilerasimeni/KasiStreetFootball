using KasiStreetFootball.Core.Domain;

namespace KasiStreetFootball.Core.Contracts;

public interface IMatchRepository
{
    Task<Match?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Match>> GetUpcomingAsync(DateTime nowUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Match>> GetCompletedAsync(CancellationToken cancellationToken = default);
    Task<bool> TeamsExistAsync(Guid homeTeamId, Guid awayTeamId, CancellationToken cancellationToken = default);
    Task<bool> VenueExistsAsync(Guid venueId, CancellationToken cancellationToken = default);
    Task AddAsync(Match match, CancellationToken cancellationToken = default);
    Task<Match?> RecordResultAsync(Guid matchId, int homeScore, int awayScore, CancellationToken cancellationToken = default);
}

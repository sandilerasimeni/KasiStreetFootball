using KasiStreetFootball.Core.Contracts;
using KasiStreetFootball.Core.Domain;
using KasiStreetFootball.Core.Services;
using KasiStreetFootball.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KasiStreetFootball.Infrastructure.Repositories;

public sealed class EfMatchRepository(KasiDbContext db) : IMatchRepository
{
    public Task<Match?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        BaseQuery().SingleOrDefaultAsync(match => match.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Match>> GetUpcomingAsync(DateTime nowUtc, CancellationToken cancellationToken = default) =>
        await BaseQuery().Where(match => match.Status == MatchStatus.Scheduled && match.KickoffUtc > nowUtc)
            .OrderBy(match => match.KickoffUtc).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Match>> GetCompletedAsync(CancellationToken cancellationToken = default) =>
        await BaseQuery().Where(match => match.Status == MatchStatus.Completed)
            .OrderBy(match => match.KickoffUtc).ToListAsync(cancellationToken);

    public async Task<bool> TeamsExistAsync(Guid homeTeamId, Guid awayTeamId, CancellationToken cancellationToken = default) =>
        await db.Teams.CountAsync(team => team.Id == homeTeamId || team.Id == awayTeamId, cancellationToken) == 2;

    public Task<bool> VenueExistsAsync(Guid venueId, CancellationToken cancellationToken = default) =>
        db.Venues.AnyAsync(venue => venue.Id == venueId, cancellationToken);

    public async Task AddAsync(Match match, CancellationToken cancellationToken = default)
    {
        db.Matches.Add(match);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<Match?> RecordResultAsync(
        Guid matchId,
        int homeScore,
        int awayScore,
        CancellationToken cancellationToken = default)
    {
        var match = await BaseQuery().AsTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == matchId, cancellationToken);
        if (match is null)
            return null;
        if (match.Status == MatchStatus.Cancelled)
            throw new ConflictException("A cancelled match cannot receive a result.");

        match.HomeScore = homeScore;
        match.AwayScore = awayScore;
        match.Status = MatchStatus.Completed;
        await db.SaveChangesAsync(cancellationToken);
        return match;
    }

    private IQueryable<Match> BaseQuery() => db.Matches.AsNoTracking()
        .Include(match => match.HomeTeam)
        .Include(match => match.AwayTeam)
        .Include(match => match.Venue);
}

using KasiStreetFootball.Core.Contracts;
using KasiStreetFootball.Core.Domain;

namespace KasiStreetFootball.Core.Services;

public sealed class MatchService(IMatchRepository matches, ITeamRepository teams) : IMatchService
{
    public Task<Match?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return matches.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyList<Match>> GetUpcomingAsync(CancellationToken cancellationToken = default)
    {
        return matches.GetUpcomingAsync(DateTime.UtcNow, cancellationToken);
    }

    public async Task<IReadOnlyList<TeamStanding>> GetStandingsAsync(CancellationToken cancellationToken = default)
    {
        var allTeams = await teams.GetAllAsync(cancellationToken);
        var completed = await matches.GetCompletedAsync(cancellationToken);
        var totals = allTeams.ToDictionary(
            team => team.Id,
            team => new StandingTotals(team.Id, team.Name));

        foreach (var match in completed)
        {
            if (match.HomeScore is not int homeGoals || match.AwayScore is not int awayGoals)
                continue;
            if (!totals.TryGetValue(match.HomeTeamId, out var home)
                || !totals.TryGetValue(match.AwayTeamId, out var away))
                continue;

            home.Played++;
            away.Played++;
            home.GoalsFor += homeGoals;
            home.GoalsAgainst += awayGoals;
            away.GoalsFor += awayGoals;
            away.GoalsAgainst += homeGoals;

            if (homeGoals > awayGoals)
            {
                home.Won++;
                away.Lost++;
                home.Points += 3;
            }
            else if (homeGoals < awayGoals)
            {
                away.Won++;
                home.Lost++;
                away.Points += 3;
            }
            else
            {
                home.Drawn++;
                away.Drawn++;
                home.Points++;
                away.Points++;
            }
        }

        return totals.Values
            .Select(total => total.ToStanding())
            .OrderByDescending(standing => standing.Points)
            .ThenByDescending(standing => standing.GoalsFor - standing.GoalsAgainst)
            .ThenByDescending(standing => standing.GoalsFor)
            .ThenBy(standing => standing.TeamName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public async Task<Match> CreateAsync(Match match, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(match);
        if (match.HomeTeamId == Guid.Empty || match.AwayTeamId == Guid.Empty)
            throw new ArgumentException("Both teams are required.", nameof(match));
        if (match.HomeTeamId == match.AwayTeamId)
            throw new ArgumentException("A team cannot play itself.", nameof(match));
        if (match.VenueId == Guid.Empty)
            throw new ArgumentException("A venue is required.", nameof(match.VenueId));
        if (match.KickoffUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Kickoff must be provided as a UTC date and time.", nameof(match.KickoffUtc));
        if (match.KickoffUtc <= DateTime.UtcNow)
            throw new ArgumentException("Kickoff must be in the future.", nameof(match.KickoffUtc));
        if (match.Status != MatchStatus.Scheduled)
            throw new ArgumentException("New matches must have Scheduled status.", nameof(match.Status));
        if (match.HomeScore.HasValue || match.AwayScore.HasValue)
            throw new ArgumentException("A new scheduled match cannot have a score.", nameof(match));
        if (!await matches.TeamsExistAsync(match.HomeTeamId, match.AwayTeamId, cancellationToken))
            throw new NotFoundException("One or both selected teams do not exist.");
        if (!await matches.VenueExistsAsync(match.VenueId, cancellationToken))
            throw new NotFoundException("The selected venue does not exist.");

        await matches.AddAsync(match, cancellationToken);
        return match;
    }

    public Task<Match?> RecordResultAsync(
        Guid matchId,
        int homeScore,
        int awayScore,
        CancellationToken cancellationToken = default)
    {
        if (matchId == Guid.Empty)
            throw new ArgumentException("A valid match ID is required.", nameof(matchId));
        if (homeScore is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(homeScore), "Scores must be from 0 to 100.");
        if (awayScore is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(awayScore), "Scores must be from 0 to 100.");

        return matches.RecordResultAsync(matchId, homeScore, awayScore, cancellationToken);
    }

    private sealed class StandingTotals(Guid teamId, string teamName)
    {
        public int Played { get; set; }
        public int Won { get; set; }
        public int Drawn { get; set; }
        public int Lost { get; set; }
        public int GoalsFor { get; set; }
        public int GoalsAgainst { get; set; }
        public int Points { get; set; }

        public TeamStanding ToStanding() => new(
            teamId, teamName, Played, Won, Drawn, Lost, GoalsFor, GoalsAgainst, Points);
    }
}

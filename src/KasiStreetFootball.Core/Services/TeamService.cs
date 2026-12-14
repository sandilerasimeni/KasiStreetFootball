using KasiStreetFootball.Core.Contracts;
using KasiStreetFootball.Core.Domain;

namespace KasiStreetFootball.Core.Services;

public sealed class TeamService(ITeamRepository teams) : ITeamService
{
    public Task<Team?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return teams.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyList<Team>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return teams.GetAllAsync(cancellationToken);
    }

    public async Task<Team> CreateAsync(Team team, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(team);
        if (string.IsNullOrWhiteSpace(team.Name) || team.Name.Trim().Length > 100)
            throw new ArgumentException("Team name is required and must be at most 100 characters.", nameof(team.Name));
        if (string.IsNullOrWhiteSpace(team.ShortName) || team.ShortName.Trim().Length is < 2 or > 5)
            throw new ArgumentException("Short name must contain 2 to 5 characters.", nameof(team.ShortName));

        team.Name = team.Name.Trim();
        team.ShortName = team.ShortName.Trim().ToUpperInvariant();
        await teams.AddAsync(team, cancellationToken);
        return team;
    }
}

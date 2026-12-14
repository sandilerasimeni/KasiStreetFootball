using KasiStreetFootball.Core.Contracts;
using KasiStreetFootball.Core.Domain;

namespace KasiStreetFootball.Core.Services;

public sealed class PlayerService(IPlayerRepository players) : IPlayerService
{
    public Task<Player?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return players.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyList<Player>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return players.GetAllAsync(cancellationToken);
    }

    public Task<IReadOnlyList<Player>> GetTopScorersAsync(int count, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, 100);
        return players.GetTopScorersAsync(count, cancellationToken);
    }

    public async Task<Player> CreateAsync(Player player, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(player);
        ValidateName(player.FirstName, nameof(player.FirstName), 60);
        ValidateName(player.LastName, nameof(player.LastName), 60);
        ValidateName(player.Position, nameof(player.Position), 30);
        if (player.JerseyNumber is < 1 or > 99)
            throw new ArgumentOutOfRangeException(nameof(player.JerseyNumber), "Jersey number must be from 1 to 99.");
        if (player.Goals < 0)
            throw new ArgumentOutOfRangeException(nameof(player.Goals), "Goals cannot be negative.");
        if (player.TeamId == Guid.Empty || !await players.TeamExistsAsync(player.TeamId, cancellationToken))
            throw new NotFoundException("The selected team does not exist.");

        player.FirstName = player.FirstName.Trim();
        player.LastName = player.LastName.Trim();
        player.Position = player.Position.Trim();
        await players.AddAsync(player, cancellationToken);
        return player;
    }

    private static void ValidateName(string? value, string parameter, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > maxLength)
            throw new ArgumentException($"{parameter} is required and must be at most {maxLength} characters.", parameter);
    }
}

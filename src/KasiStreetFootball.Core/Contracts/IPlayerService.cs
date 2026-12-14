using KasiStreetFootball.Core.Domain;

namespace KasiStreetFootball.Core.Contracts;

public interface IPlayerService
{
    Task<Player?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Player>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Player>> GetTopScorersAsync(int count, CancellationToken cancellationToken = default);
    Task<Player> CreateAsync(Player player, CancellationToken cancellationToken = default);
}

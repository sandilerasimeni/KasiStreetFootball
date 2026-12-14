using KasiStreetFootball.Core.Domain;

namespace KasiStreetFootball.Core.Contracts;

public interface IPlayerRepository
{
    Task<Player?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Player>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Player>> GetTopScorersAsync(int count, CancellationToken cancellationToken = default);
    Task<bool> TeamExistsAsync(Guid teamId, CancellationToken cancellationToken = default);
    Task AddAsync(Player player, CancellationToken cancellationToken = default);
}

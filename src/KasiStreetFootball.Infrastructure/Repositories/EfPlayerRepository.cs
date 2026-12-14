using KasiStreetFootball.Core.Contracts;
using KasiStreetFootball.Core.Domain;
using KasiStreetFootball.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KasiStreetFootball.Infrastructure.Repositories;

public sealed class EfPlayerRepository(KasiDbContext db) : IPlayerRepository
{
    public Task<Player?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Players.Include(player => player.Team).SingleOrDefaultAsync(player => player.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Player>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.Players.AsNoTracking().Include(player => player.Team)
            .OrderBy(player => player.LastName).ThenBy(player => player.FirstName)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Player>> GetTopScorersAsync(int count, CancellationToken cancellationToken = default) =>
        await db.Players.AsNoTracking().Include(player => player.Team)
            .OrderByDescending(player => player.Goals).ThenBy(player => player.LastName)
            .Take(count).ToListAsync(cancellationToken);

    public Task<bool> TeamExistsAsync(Guid teamId, CancellationToken cancellationToken = default) =>
        db.Teams.AnyAsync(team => team.Id == teamId, cancellationToken);

    public async Task AddAsync(Player player, CancellationToken cancellationToken = default)
    {
        db.Players.Add(player);
        await db.SaveChangesAsync(cancellationToken);
    }
}

using KasiStreetFootball.Core.Contracts;
using KasiStreetFootball.Core.Domain;
using KasiStreetFootball.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KasiStreetFootball.Infrastructure.Repositories;

public sealed class EfTeamRepository(KasiDbContext db) : ITeamRepository
{
    public Task<Team?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Teams.AsNoTracking().Include(team => team.Players)
            .SingleOrDefaultAsync(team => team.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Team>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.Teams.AsNoTracking().Include(team => team.Players)
            .OrderBy(team => team.Name).ToListAsync(cancellationToken);

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Teams.AnyAsync(team => team.Id == id, cancellationToken);

    public async Task AddAsync(Team team, CancellationToken cancellationToken = default)
    {
        db.Teams.Add(team);
        await db.SaveChangesAsync(cancellationToken);
    }
}

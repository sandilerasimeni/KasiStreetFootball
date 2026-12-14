using KasiStreetFootball.Core.Contracts;
using KasiStreetFootball.Core.Domain;
using KasiStreetFootball.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KasiStreetFootball.Infrastructure.Repositories;

public sealed class EfVenueRepository(KasiDbContext db) : IVenueRepository
{
    public Task<Venue?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Venues.AsNoTracking().SingleOrDefaultAsync(venue => venue.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Venue>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.Venues.AsNoTracking().OrderBy(venue => venue.Name).ToListAsync(cancellationToken);

    public async Task AddAsync(Venue venue, CancellationToken cancellationToken = default)
    {
        db.Venues.Add(venue);
        await db.SaveChangesAsync(cancellationToken);
    }
}

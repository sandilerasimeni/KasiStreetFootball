using KasiStreetFootball.Core.Domain;

namespace KasiStreetFootball.Core.Contracts;

public interface IVenueService
{
    Task<Venue?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Venue>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Venue> CreateAsync(Venue venue, CancellationToken cancellationToken = default);
}

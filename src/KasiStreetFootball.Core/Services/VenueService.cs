using KasiStreetFootball.Core.Contracts;
using KasiStreetFootball.Core.Domain;

namespace KasiStreetFootball.Core.Services;

public sealed class VenueService(IVenueRepository venues) : IVenueService
{
    public Task<Venue?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return venues.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyList<Venue>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return venues.GetAllAsync(cancellationToken);
    }

    public async Task<Venue> CreateAsync(Venue venue, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(venue);
        if (string.IsNullOrWhiteSpace(venue.Name) || venue.Name.Trim().Length > 120)
            throw new ArgumentException("Venue name is required and must be at most 120 characters.", nameof(venue.Name));
        if (string.IsNullOrWhiteSpace(venue.City) || venue.City.Trim().Length > 100)
            throw new ArgumentException("City is required and must be at most 100 characters.", nameof(venue.City));
        if (venue.Capacity is < 1 or > 100_000)
            throw new ArgumentOutOfRangeException(nameof(venue.Capacity), "Capacity must be from 1 to 100000.");

        venue.Name = venue.Name.Trim();
        venue.City = venue.City.Trim();
        await venues.AddAsync(venue, cancellationToken);
        return venue;
    }
}

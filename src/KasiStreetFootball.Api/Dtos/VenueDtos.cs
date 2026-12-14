using System.ComponentModel.DataAnnotations;
using KasiStreetFootball.Core.Domain;

namespace KasiStreetFootball.Api.Dtos;

public sealed record CreateVenueRequest(
    [property: Required, StringLength(120, MinimumLength = 2)] string Name,
    [property: Required, StringLength(100, MinimumLength = 2)] string City,
    [property: Range(1, 100000)] int Capacity);

public sealed record VenueResponse(Guid Id, string Name, string City, int Capacity)
{
    public static VenueResponse From(Venue venue) => new(venue.Id, venue.Name, venue.City, venue.Capacity);
}

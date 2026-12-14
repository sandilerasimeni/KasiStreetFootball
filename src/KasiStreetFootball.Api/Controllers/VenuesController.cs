using KasiStreetFootball.Api.Dtos;
using KasiStreetFootball.Core.Contracts;
using KasiStreetFootball.Core.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KasiStreetFootball.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class VenuesController(IVenueService venues) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<VenueResponse>>> GetAll(CancellationToken cancellationToken) =>
        Ok((await venues.GetAllAsync(cancellationToken)).Select(VenueResponse.From));

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<VenueResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var venue = await venues.GetByIdAsync(id, cancellationToken);
        return venue is null ? NotFound() : Ok(VenueResponse.From(venue));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<VenueResponse>> Create(
        CreateVenueRequest request,
        CancellationToken cancellationToken)
    {
        var venue = await venues.CreateAsync(new Venue
        {
            Name = request.Name,
            City = request.City,
            Capacity = request.Capacity
        }, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = venue.Id }, VenueResponse.From(venue));
    }
}

using KasiStreetFootball.Api.Dtos;
using KasiStreetFootball.Core.Contracts;
using KasiStreetFootball.Core.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KasiStreetFootball.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class MatchesController(IMatchService matches) : ControllerBase
{
    [HttpGet("upcoming")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<MatchResponse>>> GetUpcoming(CancellationToken cancellationToken) =>
        Ok((await matches.GetUpcomingAsync(cancellationToken)).Select(MatchResponse.From));

    [HttpGet("standings")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<StandingResponse>>> GetStandings(CancellationToken cancellationToken) =>
        Ok((await matches.GetStandingsAsync(cancellationToken)).Select(StandingResponse.From));

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<MatchResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var match = await matches.GetByIdAsync(id, cancellationToken);
        return match is null ? NotFound() : Ok(MatchResponse.From(match));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<MatchResponse>> Create(
        CreateMatchRequest request,
        CancellationToken cancellationToken)
    {
        var match = await matches.CreateAsync(new Match
        {
            HomeTeamId = request.HomeTeamId,
            AwayTeamId = request.AwayTeamId,
            VenueId = request.VenueId,
            KickoffUtc = request.KickoffUtc,
            Status = MatchStatus.Scheduled
        }, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = match.Id }, MatchResponse.From(match));
    }

    [HttpPatch("{id:guid}/result")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<MatchResponse>> RecordResult(
        Guid id,
        UpdateMatchResultRequest request,
        CancellationToken cancellationToken)
    {
        var match = await matches.RecordResultAsync(id, request.HomeScore, request.AwayScore, cancellationToken);
        return match is null ? NotFound() : Ok(MatchResponse.From(match));
    }
}

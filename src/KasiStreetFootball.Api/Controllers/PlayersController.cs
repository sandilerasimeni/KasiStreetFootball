using System.ComponentModel.DataAnnotations;
using KasiStreetFootball.Api.Dtos;
using KasiStreetFootball.Core.Contracts;
using KasiStreetFootball.Core.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KasiStreetFootball.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class PlayersController(IPlayerService players) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<PlayerResponse>>> GetAll(CancellationToken cancellationToken) =>
        Ok((await players.GetAllAsync(cancellationToken)).Select(PlayerResponse.From));

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<PlayerResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var player = await players.GetByIdAsync(id, cancellationToken);
        return player is null ? NotFound() : Ok(PlayerResponse.From(player));
    }

    [HttpGet("top-scorers")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<PlayerResponse>>> GetTopScorers(
        [FromQuery, Range(1, 100)] int count = 10,
        CancellationToken cancellationToken = default) =>
        Ok((await players.GetTopScorersAsync(count, cancellationToken)).Select(PlayerResponse.From));

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PlayerResponse>> Create(
        CreatePlayerRequest request,
        CancellationToken cancellationToken)
    {
        var player = await players.CreateAsync(new Player
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Position = request.Position,
            JerseyNumber = request.JerseyNumber,
            Goals = request.Goals,
            TeamId = request.TeamId
        }, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = player.Id }, PlayerResponse.From(player));
    }
}

using KasiStreetFootball.Api.Dtos;
using KasiStreetFootball.Core.Contracts;
using KasiStreetFootball.Core.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KasiStreetFootball.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class TeamsController(ITeamService teams) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<TeamResponse>>> GetAll(CancellationToken cancellationToken) =>
        Ok((await teams.GetAllAsync(cancellationToken)).Select(TeamResponse.From));

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<TeamResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var team = await teams.GetByIdAsync(id, cancellationToken);
        return team is null ? NotFound() : Ok(TeamResponse.From(team));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<TeamResponse>> Create(
        CreateTeamRequest request,
        CancellationToken cancellationToken)
    {
        var team = await teams.CreateAsync(new Team { Name = request.Name, ShortName = request.ShortName }, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = team.Id }, TeamResponse.From(team));
    }
}

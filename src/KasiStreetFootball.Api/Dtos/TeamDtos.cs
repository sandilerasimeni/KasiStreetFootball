using System.ComponentModel.DataAnnotations;
using KasiStreetFootball.Core.Domain;

namespace KasiStreetFootball.Api.Dtos;

public sealed record CreateTeamRequest(
    [property: Required, StringLength(100, MinimumLength = 2)] string Name,
    [property: Required, StringLength(5, MinimumLength = 2)] string ShortName);

public sealed record TeamResponse(Guid Id, string Name, string ShortName, int PlayerCount)
{
    public static TeamResponse From(Team team) =>
        new(team.Id, team.Name, team.ShortName, team.Players.Count);
}

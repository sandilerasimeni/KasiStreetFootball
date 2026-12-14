using System.ComponentModel.DataAnnotations;
using KasiStreetFootball.Core.Domain;

namespace KasiStreetFootball.Api.Dtos;

public sealed record CreatePlayerRequest(
    [property: Required, StringLength(60, MinimumLength = 1)] string FirstName,
    [property: Required, StringLength(60, MinimumLength = 1)] string LastName,
    [property: Required, StringLength(30, MinimumLength = 1)] string Position,
    [property: Range(1, 99)] int JerseyNumber,
    [property: Range(0, int.MaxValue)] int Goals,
    [property: Required] Guid TeamId);

public sealed record PlayerResponse(
    Guid Id, string FirstName, string LastName, string Position,
    int JerseyNumber, int Goals, Guid TeamId, string TeamName)
{
    public static PlayerResponse From(Player player) => new(
        player.Id, player.FirstName, player.LastName, player.Position,
        player.JerseyNumber, player.Goals, player.TeamId, player.Team?.Name ?? string.Empty);
}

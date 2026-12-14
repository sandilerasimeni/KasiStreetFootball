using System.ComponentModel.DataAnnotations;

namespace KasiStreetFootball.Api.Dtos;

public sealed record UpdateMatchResultRequest(
    [property: Range(0, 100)] int HomeScore,
    [property: Range(0, 100)] int AwayScore);

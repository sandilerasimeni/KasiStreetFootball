using System.ComponentModel.DataAnnotations;
using KasiStreetFootball.Core.Contracts;
using KasiStreetFootball.Core.Domain;

namespace KasiStreetFootball.Api.Dtos;

public sealed record CreateMatchRequest(
    [property: Required] Guid HomeTeamId,
    [property: Required] Guid AwayTeamId,
    [property: Required] Guid VenueId,
    [property: Required] DateTime KickoffUtc);

public sealed record MatchResponse(
    Guid Id,
    Guid HomeTeamId,
    string HomeTeam,
    Guid AwayTeamId,
    string AwayTeam,
    Guid VenueId,
    string Venue,
    DateTime KickoffUtc,
    MatchStatus Status,
    int? HomeScore,
    int? AwayScore)
{
    public static MatchResponse From(Match match) => new(
        match.Id, match.HomeTeamId, match.HomeTeam?.Name ?? string.Empty,
        match.AwayTeamId, match.AwayTeam?.Name ?? string.Empty,
        match.VenueId, match.Venue?.Name ?? string.Empty,
        match.KickoffUtc, match.Status, match.HomeScore, match.AwayScore);
}

public sealed record StandingResponse(
    Guid TeamId,
    string TeamName,
    int Played,
    int Won,
    int Drawn,
    int Lost,
    int GoalsFor,
    int GoalsAgainst,
    int GoalDifference,
    int Points)
{
    public static StandingResponse From(TeamStanding standing) => new(
        standing.TeamId, standing.TeamName, standing.Played, standing.Won,
        standing.Drawn, standing.Lost, standing.GoalsFor, standing.GoalsAgainst,
        standing.GoalsFor - standing.GoalsAgainst, standing.Points);
}

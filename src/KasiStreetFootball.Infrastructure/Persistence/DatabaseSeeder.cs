using KasiStreetFootball.Core.Domain;
using Microsoft.EntityFrameworkCore;

namespace KasiStreetFootball.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(KasiDbContext db, CancellationToken cancellationToken = default)
    {
        if (await db.Teams.AnyAsync(cancellationToken))
            return;

        var home = new Team { Id = Guid.Parse("a1000000-0000-4000-8000-000000000001"), Name = "Soweto Stars", ShortName = "SWS" };
        var away = new Team { Id = Guid.Parse("a1000000-0000-4000-8000-000000000002"), Name = "Alexandra United", ShortName = "ALX" };
        var venue = new Venue
        {
            Id = Guid.Parse("b1000000-0000-4000-8000-000000000001"),
            Name = "Meadowlands Cage",
            City = "Soweto",
            Capacity = 500
        };
        db.Teams.AddRange(home, away);
        db.Venues.Add(venue);
        db.Players.AddRange(
            new Player { Id = Guid.Parse("c1000000-0000-4000-8000-000000000001"), FirstName = "Thabo", LastName = "Mokoena", Position = "Striker", JerseyNumber = 9, Goals = 5, TeamId = home.Id },
            new Player { Id = Guid.Parse("c1000000-0000-4000-8000-000000000002"), FirstName = "Lerato", LastName = "Nkosi", Position = "Midfielder", JerseyNumber = 10, Goals = 3, TeamId = home.Id },
            new Player { Id = Guid.Parse("c1000000-0000-4000-8000-000000000003"), FirstName = "Sibusiso", LastName = "Dlamini", Position = "Striker", JerseyNumber = 7, Goals = 4, TeamId = away.Id });
        db.Matches.AddRange(
            new Match
            {
                Id = Guid.Parse("d1000000-0000-4000-8000-000000000001"),
                HomeTeamId = home.Id,
                AwayTeamId = away.Id,
                VenueId = venue.Id,
                KickoffUtc = DateTime.UtcNow.AddDays(-7),
                Status = MatchStatus.Completed,
                HomeScore = 2,
                AwayScore = 1
            },
            new Match
            {
                Id = Guid.Parse("d1000000-0000-4000-8000-000000000002"),
                HomeTeamId = away.Id,
                AwayTeamId = home.Id,
                VenueId = venue.Id,
                KickoffUtc = DateTime.UtcNow.AddDays(3),
                Status = MatchStatus.Scheduled
            });
        await db.SaveChangesAsync(cancellationToken);
    }
}

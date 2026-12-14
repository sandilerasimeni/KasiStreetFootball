using KasiStreetFootball.Core.Contracts;
using KasiStreetFootball.Core.Domain;
using KasiStreetFootball.Core.Services;
using Moq;
using Xunit;
using Match = KasiStreetFootball.Core.Domain.Match;

namespace KasiStreetFootball.Tests;

public sealed class MatchServiceTests
{
    private readonly Mock<IMatchRepository> matches = new();
    private readonly Mock<ITeamRepository> teams = new();
    private readonly MatchService service;

    public MatchServiceTests() => service = new MatchService(matches.Object, teams.Object);

    [Fact]
    public async Task GetById_ReturnsMatch()
    {
        var match = NewMatch();
        matches.Setup(repo => repo.GetByIdAsync(match.Id, It.IsAny<CancellationToken>())).ReturnsAsync(match);

        Assert.Same(match, await service.GetByIdAsync(match.Id));
    }

    [Fact]
    public async Task GetUpcoming_PassesUtcNowToRepository()
    {
        matches.Setup(repo => repo.GetUpcomingAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<Match>)Array.Empty<Match>());

        await service.GetUpcomingAsync();

        matches.Verify(repo => repo.GetUpcomingAsync(
            It.Is<DateTime>(time => time.Kind == DateTimeKind.Utc),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_PersistsValidFutureFixture()
    {
        var match = NewMatch();
        matches.Setup(repo => repo.TeamsExistAsync(match.HomeTeamId, match.AwayTeamId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        matches.Setup(repo => repo.VenueExistsAsync(match.VenueId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Assert.Same(match, await service.CreateAsync(match));
        matches.Verify(repo => repo.AddAsync(match, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_RejectsNullMatch()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => service.CreateAsync(null!));
    }

    [Fact]
    public async Task Create_RejectsSameTeamOnBothSides()
    {
        var match = NewMatch();
        match.AwayTeamId = match.HomeTeamId;

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(match));
    }

    [Fact]
    public async Task Create_RejectsMissingTeam()
    {
        matches.Setup(repo => repo.TeamsExistAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(NewMatch()));
        matches.Verify(repo => repo.AddAsync(It.IsAny<Match>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_RejectsMissingVenue()
    {
        var match = NewMatch();
        matches.Setup(repo => repo.TeamsExistAsync(match.HomeTeamId, match.AwayTeamId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        matches.Setup(repo => repo.VenueExistsAsync(match.VenueId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(match));
    }

    [Fact]
    public async Task Create_RejectsKickoffWithoutUtcKind()
    {
        var match = NewMatch();
        match.KickoffUtc = DateTime.SpecifyKind(match.KickoffUtc, DateTimeKind.Local);

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(match));
    }

    [Fact]
    public async Task Create_RejectsPastKickoff()
    {
        var match = NewMatch();
        match.KickoffUtc = DateTime.UtcNow.AddMinutes(-1);

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(match));
    }

    [Fact]
    public async Task Create_RejectsScoreOnScheduledMatch()
    {
        var match = NewMatch();
        match.HomeScore = 1;

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(match));
    }

    [Fact]
    public async Task RecordResult_ValidatesAndPersistsScores()
    {
        var match = NewMatch();
        matches.Setup(repo => repo.RecordResultAsync(match.Id, 2, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(match);

        Assert.Same(match, await service.RecordResultAsync(match.Id, 2, 1));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    public async Task RecordResult_RejectsNegativeScores(int homeScore, int awayScore)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.RecordResultAsync(Guid.NewGuid(), homeScore, awayScore));
        matches.Verify(repo => repo.RecordResultAsync(
            It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Standings_CalculatesPointsAndOrdersTeams()
    {
        var home = new Team { Name = "Soweto Stars", ShortName = "SWS" };
        var away = new Team { Name = "Alexandra United", ShortName = "ALX" };
        teams.Setup(repo => repo.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<Team>)[home, away]);
        matches.Setup(repo => repo.GetCompletedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<Match>)[
                Completed(home, away, 3, 1),
                Completed(away, home, 0, 0)]);

        var standings = await service.GetStandingsAsync();

        Assert.Equal(4, standings[0].Points);
        Assert.Equal(1, standings[0].Won);
        Assert.Equal(1, standings[0].Drawn);
        Assert.Equal(1, standings[1].Points);
        Assert.Equal(1, standings[1].Lost);
    }

    [Fact]
    public async Task Standings_IncludesTeamsWithoutGames()
    {
        var team = new Team { Name = "Soweto Stars", ShortName = "SWS" };
        teams.Setup(repo => repo.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<Team>)[team]);
        matches.Setup(repo => repo.GetCompletedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<Match>)Array.Empty<Match>());

        var standings = await service.GetStandingsAsync();

        var standing = Assert.Single(standings);
        Assert.Equal(0, standing.Played);
        Assert.Equal(0, standing.Points);
    }

    private static Match NewMatch() => new()
    {
        HomeTeamId = Guid.NewGuid(),
        AwayTeamId = Guid.NewGuid(),
        VenueId = Guid.NewGuid(),
        KickoffUtc = DateTime.UtcNow.AddDays(1),
        Status = MatchStatus.Scheduled
    };

    private static Match Completed(
        Team home,
        Team away,
        int homeScore,
        int awayScore) => new()
    {
        HomeTeamId = home.Id,
        AwayTeamId = away.Id,
        HomeTeam = home,
        AwayTeam = away,
        VenueId = Guid.NewGuid(),
        KickoffUtc = DateTime.UtcNow.AddDays(-1),
        Status = MatchStatus.Completed,
        HomeScore = homeScore,
        AwayScore = awayScore
    };
}

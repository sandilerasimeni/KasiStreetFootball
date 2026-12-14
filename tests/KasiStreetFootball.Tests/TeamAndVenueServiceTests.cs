using KasiStreetFootball.Core.Contracts;
using KasiStreetFootball.Core.Domain;
using KasiStreetFootball.Core.Services;
using Moq;
using Xunit;

namespace KasiStreetFootball.Tests;

public sealed class TeamAndVenueServiceTests
{
    [Fact]
    public async Task TeamGetById_ReturnsTeam()
    {
        var repository = new Mock<ITeamRepository>();
        var team = new Team { Name = "Soweto Stars", ShortName = "SWS" };
        repository.Setup(repo => repo.GetByIdAsync(team.Id, It.IsAny<CancellationToken>())).ReturnsAsync(team);

        Assert.Same(team, await new TeamService(repository.Object).GetByIdAsync(team.Id));
    }

    [Fact]
    public async Task TeamGetAll_ReturnsTeams()
    {
        var repository = new Mock<ITeamRepository>();
        IReadOnlyList<Team> teams = [new Team { Name = "Soweto Stars", ShortName = "SWS" }];
        repository.Setup(repo => repo.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(teams);

        Assert.Same(teams, await new TeamService(repository.Object).GetAllAsync());
    }

    [Fact]
    public async Task TeamCreate_NormalizesShortName()
    {
        var repository = new Mock<ITeamRepository>();
        var team = new Team { Name = " Soweto Stars ", ShortName = "sws" };

        var result = await new TeamService(repository.Object).CreateAsync(team);

        Assert.Equal("Soweto Stars", result.Name);
        Assert.Equal("SWS", result.ShortName);
        repository.Verify(repo => repo.AddAsync(team, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("S")]
    [InlineData("TOOLNG")]
    [InlineData("")]
    public async Task TeamCreate_RejectsInvalidShortName(string shortName)
    {
        var repository = new Mock<ITeamRepository>();
        var team = new Team { Name = "Soweto Stars", ShortName = shortName };

        await Assert.ThrowsAsync<ArgumentException>(() => new TeamService(repository.Object).CreateAsync(team));
    }

    [Fact]
    public async Task VenueGetById_ReturnsVenue()
    {
        var repository = new Mock<IVenueRepository>();
        var venue = NewVenue();
        repository.Setup(repo => repo.GetByIdAsync(venue.Id, It.IsAny<CancellationToken>())).ReturnsAsync(venue);

        Assert.Same(venue, await new VenueService(repository.Object).GetByIdAsync(venue.Id));
    }

    [Fact]
    public async Task VenueGetAll_ReturnsVenues()
    {
        var repository = new Mock<IVenueRepository>();
        IReadOnlyList<Venue> venues = [NewVenue()];
        repository.Setup(repo => repo.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(venues);

        Assert.Same(venues, await new VenueService(repository.Object).GetAllAsync());
    }

    [Fact]
    public async Task VenueCreate_TrimsFieldsAndPersists()
    {
        var repository = new Mock<IVenueRepository>();
        var venue = NewVenue();
        venue.Name = " Meadowlands Cage ";
        venue.City = " Soweto ";

        var result = await new VenueService(repository.Object).CreateAsync(venue);

        Assert.Equal("Meadowlands Cage", result.Name);
        Assert.Equal("Soweto", result.City);
        repository.Verify(repo => repo.AddAsync(venue, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100001)]
    public async Task VenueCreate_RejectsInvalidCapacity(int capacity)
    {
        var repository = new Mock<IVenueRepository>();
        var venue = NewVenue();
        venue.Capacity = capacity;

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => new VenueService(repository.Object).CreateAsync(venue));
    }

    private static Venue NewVenue() => new() { Name = "Meadowlands Cage", City = "Soweto", Capacity = 500 };
}

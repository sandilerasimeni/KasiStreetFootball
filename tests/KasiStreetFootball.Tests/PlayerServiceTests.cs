using KasiStreetFootball.Core.Contracts;
using KasiStreetFootball.Core.Domain;
using KasiStreetFootball.Core.Services;
using Moq;
using Xunit;

namespace KasiStreetFootball.Tests;

public sealed class PlayerServiceTests
{
    private readonly Mock<IPlayerRepository> repository = new();
    private readonly PlayerService service;

    public PlayerServiceTests() => service = new PlayerService(repository.Object);

    [Fact]
    public async Task GetById_ReturnsRepositoryPlayer()
    {
        var player = NewPlayer();
        repository.Setup(repo => repo.GetByIdAsync(player.Id, It.IsAny<CancellationToken>())).ReturnsAsync(player);

        Assert.Same(player, await service.GetByIdAsync(player.Id));
    }

    [Fact]
    public async Task GetById_ReturnsNullWhenMissing()
    {
        repository.Setup(repo => repo.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Player?)null);

        Assert.Null(await service.GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetAll_ReturnsRepositoryPlayers()
    {
        IReadOnlyList<Player> expected = [NewPlayer()];
        repository.Setup(repo => repo.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(expected);

        Assert.Same(expected, await service.GetAllAsync());
    }

    [Fact]
    public async Task GetTopScorers_UsesRequestedCount()
    {
        repository.Setup(repo => repo.GetTopScorersAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<Player>)[NewPlayer()]);

        Assert.Single(await service.GetTopScorersAsync(5));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task GetTopScorers_RejectsOutOfRangeCount(int count)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.GetTopScorersAsync(count));
    }

    [Fact]
    public async Task Create_RejectsNullPlayer()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => service.CreateAsync(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("This player name is definitely longer than sixty characters in all")]
    public async Task Create_RejectsInvalidFirstName(string firstName)
    {
        var player = NewPlayer();
        player.FirstName = firstName;
        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(player));
    }

    [Fact]
    public async Task Create_RejectsMissingTeam()
    {
        repository.Setup(repo => repo.TeamExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(NewPlayer()));
        repository.Verify(repo => repo.AddAsync(It.IsAny<Player>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_TrimsNamesAndPersistsPlayer()
    {
        var player = NewPlayer();
        player.FirstName = "  Thabo ";
        player.LastName = " Mokoena  ";
        player.Position = " Striker ";
        repository.Setup(repo => repo.TeamExistsAsync(player.TeamId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await service.CreateAsync(player);

        Assert.Equal("Thabo", result.FirstName);
        Assert.Equal("Mokoena", result.LastName);
        Assert.Equal("Striker", result.Position);
        repository.Verify(repo => repo.AddAsync(player, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public async Task Create_RejectsInvalidJerseyNumber(int number)
    {
        var player = NewPlayer();
        player.JerseyNumber = number;

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.CreateAsync(player));
    }

    private static Player NewPlayer() => new()
    {
        FirstName = "Thabo", LastName = "Mokoena", Position = "Striker",
        JerseyNumber = 9, Goals = 2, TeamId = Guid.NewGuid()
    };

}

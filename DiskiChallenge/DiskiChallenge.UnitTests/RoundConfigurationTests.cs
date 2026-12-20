using DiskiChallenge.Core.Entities;
using DiskiChallenge.Core.Rounds;
using DiskiChallenge.Core.Services;
using Xunit;

namespace DiskiChallenge.UnitTests;

public sealed class RoundConfigurationTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(100)]
    public async Task HostSelectionIsSavedWithTheRoom(int count)
    {
        var repository = new InMemoryRoomRepository(TimeProvider.System);
        var room = await new CreateRoom(repository, TimeProvider.System).ExecuteAsync(default, count);
        Assert.Equal(count, room!.RoundCount);
    }

    [Fact]
    public async Task NewRoomsDefaultToFiveRounds()
    {
        var room = await new CreateRoom(new InMemoryRoomRepository(TimeProvider.System), TimeProvider.System)
            .ExecuteAsync(default);
        Assert.Equal(5, room!.RoundCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public async Task UnsupportedCountsAreRejected(int count)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            new CreateRoom(new InMemoryRoomRepository(TimeProvider.System), TimeProvider.System)
                .ExecuteAsync(default, count));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    public void ConfiguredLastRoundFinishesAtItsDeadline(int count)
    {
        var start = DateTimeOffset.UtcNow;
        var round = new GameRound(Guid.NewGuid(), Guid.NewGuid(), count,
            SampleQuestions.All[count - 1].Id, start, start + RoundScoring.Duration) { TotalRounds = count };
        Assert.Equal("Playing", RoundViewFactory.Create(round, round.EndsAt.AddMilliseconds(-1)).Status);
        var ended = RoundViewFactory.Create(round, round.EndsAt);
        Assert.Equal("Finished", ended.Status);
        Assert.Equal(count, ended.TotalRounds);
    }

    [Fact]
    public void ThirdRoundDoesNotFinishAFiveRoundGame()
    {
        var now = DateTimeOffset.UtcNow;
        var round = new GameRound(Guid.NewGuid(), Guid.NewGuid(), 3,
            SampleQuestions.All[2].Id, now, now) { TotalRounds = 5 };
        Assert.Equal("BetweenRounds", RoundViewFactory.Create(round, now).Status);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(35)]
    [InlineData(120)]
    [InlineData(180)]
    public async Task HostRoundDurationIsSavedWithTheRoom(int durationSeconds)
    {
        var repository = new InMemoryRoomRepository(TimeProvider.System);
        var room = await new CreateRoom(repository, TimeProvider.System)
            .ExecuteAsync(default, roundDurationSeconds: durationSeconds);
        Assert.Equal(durationSeconds, room!.RoundDurationSeconds);
        var lobby = await repository.GetLobbyAsync(room.Code, RoomToken.Hash(room.HostToken)!, default);
        Assert.Equal(durationSeconds, lobby!.RoundDurationSeconds);
    }

    [Fact]
    public async Task NewRoomsDefaultTo120SecondRounds()
    {
        var room = await new CreateRoom(new InMemoryRoomRepository(TimeProvider.System), TimeProvider.System)
            .ExecuteAsync(default);
        Assert.Equal(120, room!.RoundDurationSeconds);
    }

    [Theory]
    [InlineData(9)]
    [InlineData(0)]
    [InlineData(181)]
    public async Task UnsupportedDurationsAreRejected(int durationSeconds)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            new CreateRoom(new InMemoryRoomRepository(TimeProvider.System), TimeProvider.System)
                .ExecuteAsync(default, roundDurationSeconds: durationSeconds));
    }
}

using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Entities;
using DiskiChallenge.Core.Services;
using Xunit;

namespace DiskiChallenge.UnitTests;

public sealed class SinglePlayerTests
{
    [Fact]
    public async Task SoloRoomAndPlayerAreCreatedTogetherWithSeparateCredentials()
    {
        var repository = new InMemoryRoomRepository(TimeProvider.System);
        var token = RoomToken.Generate();
        var player = new PlayerSession(Guid.NewGuid(), "You", RoomToken.Hash(token)!);
        var room = await new CreateRoom(repository, TimeProvider.System).ExecuteAsync(default, 5, player);
        Assert.NotNull(room);
        var view = await repository.GetLobbyAsync(room.Code, player.TokenHash, default);
        Assert.True(view!.IsSinglePlayer);
        Assert.Equal(player.Id, Assert.Single(view.Players).Id);
        Assert.Equal(5, view.RoundCount);
        Assert.NotEqual(token, room.HostToken);
        Assert.NotNull(await repository.GetLobbyAsync(room.Code, RoomToken.Hash(room.HostToken)!, default));
    }

    [Fact]
    public async Task SoloGamesRejectPublicJoinsWhileMultiplayerStillAcceptsThem()
    {
        var repository = new InMemoryRoomRepository(TimeProvider.System);
        var service = new CreateRoom(repository, TimeProvider.System);
        var player = new PlayerSession(Guid.NewGuid(), "You", RoomToken.Hash(RoomToken.Generate())!);
        var solo = await service.ExecuteAsync(default, 5, player);
        var multiplayer = await service.ExecuteAsync(default);
        var join = new JoinRoom(repository, new SilentNotifier());
        var rejected = await join.ExecuteAsync(solo!.Code, "Intruder", default);
        Assert.Equal(JoinStatus.RoomUnavailable, rejected.Status);
        Assert.Equal(JoinStatus.Joined, (await join.ExecuteAsync(multiplayer!.Code, "Friend", default)).Status);
        var soloView = await repository.GetLobbyAsync(solo.Code, player.TokenHash, default);
        Assert.Single(soloView!.Players);
    }

    private sealed class SilentNotifier : IRoomNotifier
    {
        public Task LobbyChangedAsync(Guid roomId) => Task.CompletedTask;
        public Task RoundStartedAsync(Guid roomId) => Task.CompletedTask;
        public Task GuessSubmittedAsync(Guid roomId) => Task.CompletedTask;
    }
}

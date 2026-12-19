using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Repositories;
using DiskiChallenge.Core.Services;
using Xunit;

namespace DiskiChallenge.UnitTests;

public sealed class RoomServiceTests
{
    [Fact]
    public async Task HostAndPlayerCanReadLobbyButUnknownTokenCannot()
    {
        var repository = new InMemoryRoomRepository(TimeProvider.System);
        var room = await new CreateRoom(repository, TimeProvider.System).ExecuteAsync(default);
        Assert.NotNull(room);

        var joined = await new JoinRoom(repository, new RecordingNotifier()).ExecuteAsync(room.Code.ToLowerInvariant(), " Lebo ", default);
        Assert.Equal(JoinStatus.Joined, joined.Status);
        Assert.Equal("Lebo", Assert.Single(joined.Lobby!.Players).Nickname);

        var service = new GetLobby(repository);
        Assert.NotNull(await service.ExecuteAsync(room.Code, RoomToken.Hash(room.HostToken)!, default));
        Assert.NotNull(await service.ExecuteAsync(room.Code, RoomToken.Hash(joined.PlayerToken!)!, default));
        Assert.Null(await service.ExecuteAsync(room.Code, RoomToken.Hash(RoomToken.Generate())!, default));
    }

    [Fact]
    public async Task ConcurrentJoinsCannotClaimTheSameNickname()
    {
        var repository = new InMemoryRoomRepository(TimeProvider.System);
        var room = await new CreateRoom(repository, TimeProvider.System).ExecuteAsync(default);
        var service = new JoinRoom(repository, new RecordingNotifier());

        var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(index => Task.Run(() =>
            service.ExecuteAsync(room!.Code, index % 2 == 0 ? "Lebo" : "lebo", default))));

        Assert.Single(results, result => result.Status == JoinStatus.Joined);
        Assert.Equal(19, results.Count(result => result.Status == JoinStatus.NicknameTaken));
    }
    [Fact]
    public async Task OnlySuccessfulJoinsNotifyTheRoomAfterItIsSaved()
    {
        var repository = new InMemoryRoomRepository(TimeProvider.System);
        var room = await new CreateRoom(repository, TimeProvider.System).ExecuteAsync(default);
        var notifier = new RecordingNotifier();
        var service = new JoinRoom(repository, notifier);

        var result = await service.ExecuteAsync(room!.Code, "Lebo", default);
        var lobby = await new GetLobby(repository).ExecuteAsync(
            room.Code, RoomToken.Hash(room.HostToken)!, default);
        Assert.Equal(JoinStatus.Joined, result.Status);
        Assert.Single(lobby!.Players);
        Assert.Equal(room.RoomId, Assert.Single(notifier.Rooms));

        await service.ExecuteAsync(room.Code, "lebo", default);
        await service.ExecuteAsync(room.Code, " ", default);
        await service.ExecuteAsync("MISSING", "Lebo", default);
        Assert.Single(notifier.Rooms);
    }

    private sealed class RecordingNotifier : IRoomNotifier
    {
        public System.Collections.Concurrent.ConcurrentBag<Guid> Rooms { get; } = [];

        public Task RoundStartedAsync(Guid roomId) => Task.CompletedTask;

        public Task GuessSubmittedAsync(Guid roomId) => Task.CompletedTask;

        public Task LobbyChangedAsync(Guid roomId)
        {
            Rooms.Add(roomId);
            return Task.CompletedTask;
        }
    }
}

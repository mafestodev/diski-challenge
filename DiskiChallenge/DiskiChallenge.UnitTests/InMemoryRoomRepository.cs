using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Entities;

using DiskiChallenge.Core.Repositories;

namespace DiskiChallenge.UnitTests;

internal sealed class InMemoryRoomRepository(TimeProvider clock) : IRoomRepository
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, Entry> _rooms = new(StringComparer.Ordinal);

    public Task<bool> TryCreateAsync(Room room, CancellationToken cancellationToken, PlayerSession? soloPlayer = null)
    {
        lock (_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var now = clock.GetUtcNow();
            foreach (var code in _rooms.Where(pair => pair.Value.Room.ExpiresAt <= now).Select(pair => pair.Key).ToArray())
                _rooms.Remove(code);

            var entry = new Entry(room);
            if (soloPlayer is not null) entry.Players.Add(soloPlayer with { RoomId = room.Id });
            return Task.FromResult(_rooms.TryAdd(room.Code, entry));
        }
    }

    public Task<JoinResult> TryJoinAsync(string code, PlayerSession player, int capacity, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!_rooms.TryGetValue(code, out var entry) || entry.Room.ExpiresAt <= clock.GetUtcNow() || entry.Room.IsSinglePlayer)
                return Task.FromResult(new JoinResult(JoinStatus.RoomUnavailable));

            if (entry.Players.Any(p => p.Nickname.Equals(player.Nickname, StringComparison.OrdinalIgnoreCase)))
                return Task.FromResult(new JoinResult(JoinStatus.NicknameTaken));

            if (entry.Players.Count >= capacity)
                return Task.FromResult(new JoinResult(JoinStatus.RoomFull));

            entry.Players.Add(player);
            return Task.FromResult(new JoinResult(JoinStatus.Joined, entry.Snapshot()));
        }
    }

    public Task<Lobby?> GetLobbyAsync(string code, string tokenHash, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!_rooms.TryGetValue(code, out var entry) || entry.Room.ExpiresAt <= clock.GetUtcNow())
                return Task.FromResult<Lobby?>(null);

            var authorized = entry.Room.HostTokenHash == tokenHash || entry.Players.Any(p => p.TokenHash == tokenHash);
            return Task.FromResult(authorized ? entry.Snapshot() : null);
        }
    }

    private sealed class Entry(Room room)
    {
        public Room Room { get; } = room;
        public List<PlayerSession> Players { get; } = [];

        public Lobby Snapshot() => new(Room.Id, Room.Code, Room.ExpiresAt,
            Players.Select(player => new LobbyPlayer(player.Id, player.Nickname)).ToArray(),
            RoundCount: Room.RoundCount, IsSinglePlayer: Room.IsSinglePlayer, RoundDurationSeconds: Room.RoundDurationSeconds);
    }
}

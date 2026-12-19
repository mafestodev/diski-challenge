using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Entities;

namespace DiskiChallenge.Core.Services;

public sealed class StartSoloGame(CreateRoom createRoom, StartRound startRound, GetLobby getLobby)
{
    public async Task<SoloGameResponse?> ExecuteAsync(int roundCount, CancellationToken cancellationToken, int roundDurationSeconds = Rounds.GameOptions.DefaultRoundDurationSeconds)
    {
        var playerToken = RoomToken.Generate();
        var playerHash = RoomToken.Hash(playerToken)!;
        var player = new PlayerSession(Guid.NewGuid(), "You", playerHash);
        // Room and sole player are saved together, before starting the normal game flow.
        var room = await createRoom.ExecuteAsync(cancellationToken, roundCount, player, roundDurationSeconds);
        if (room is null) return null;
        var started = await startRound.ExecuteAsync(room.Code, RoomToken.Hash(room.HostToken)!, null, cancellationToken);
        if (started.Status != StartRoundStatus.Started)
            throw new InvalidOperationException($"Could not start the reserved single-player game: {started.Status}");
        var lobby = await getLobby.ExecuteAsync(room.Code, playerHash, cancellationToken)
            ?? throw new InvalidOperationException("The single-player session is unavailable.");
        return new(room.RoomId, room.Code, room.HostToken, playerToken, player.Id, lobby);
    }
}

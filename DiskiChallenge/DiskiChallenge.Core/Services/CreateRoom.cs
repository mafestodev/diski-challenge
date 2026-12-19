using DiskiChallenge.Core.Entities;
using DiskiChallenge.Core.Contracts;
using System.Security.Cryptography;
using DiskiChallenge.Core.Rounds;
using DiskiChallenge.Core.Repositories;

namespace DiskiChallenge.Core.Services;

public sealed class CreateRoom(IRoomRepository repository, TimeProvider clock)
{
    private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public async Task<CreatedRoom?> ExecuteAsync(CancellationToken cancellationToken, int roundCount = GameOptions.DefaultRounds, PlayerSession? soloPlayer = null, int roundDurationSeconds = GameOptions.DefaultRoundDurationSeconds)
    {
        if (!GameOptions.IsValid(roundCount)) throw new ArgumentOutOfRangeException(nameof(roundCount));
        if (!GameOptions.IsValidDuration(roundDurationSeconds)) throw new ArgumentOutOfRangeException(nameof(roundDurationSeconds));
        var token = RoomToken.Generate();
        var tokenHash = RoomToken.Hash(token)!;

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var room = new Room(
                Guid.NewGuid(),
                RandomNumberGenerator.GetString(CodeAlphabet, 6),
                tokenHash,
                clock.GetUtcNow().AddHours(2))
            {
                RoundCount = roundCount,
                RoundDurationSeconds = roundDurationSeconds,
                IsSinglePlayer = soloPlayer is not null
            };

            if (await repository.TryCreateAsync(room, cancellationToken, soloPlayer))
                return new CreatedRoom(room.Id, room.Code, token, room.ExpiresAt, room.RoundCount, room.RoundDurationSeconds);
        }

        return null;
    }
}


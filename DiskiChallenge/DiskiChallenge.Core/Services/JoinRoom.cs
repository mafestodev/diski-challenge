using DiskiChallenge.Core.Entities;
using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Repositories;

namespace DiskiChallenge.Core.Services;

public sealed class JoinRoom(IRoomRepository repository, IRoomNotifier notifier)
{
    public const int Capacity = 20;

    public async Task<JoinOutcome> ExecuteAsync(string code, string? nickname, CancellationToken cancellationToken)
    {
        nickname = nickname?.Trim();
        if (string.IsNullOrEmpty(nickname) || nickname.Length > 24 || nickname.Any(char.IsControl))
            return new(JoinStatus.InvalidNickname);

        var token = RoomToken.Generate();
        var player = new PlayerSession(Guid.NewGuid(), nickname, RoomToken.Hash(token)!);
        var result = await repository.TryJoinAsync(code.Trim().ToUpperInvariant(), player, Capacity, cancellationToken);

        if (result.Status != JoinStatus.Joined)
            return new(result.Status);

        // The repository has committed before subscribers are notified.
        await notifier.LobbyChangedAsync(result.Lobby!.RoomId);
        return new(result.Status, player.Id, token, result.Lobby);
    }
}


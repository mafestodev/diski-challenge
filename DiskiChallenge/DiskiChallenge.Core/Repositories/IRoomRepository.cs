using DiskiChallenge.Core.Entities;
using DiskiChallenge.Core.Contracts;

namespace DiskiChallenge.Core.Repositories;

public interface IRoomRepository
{
    Task<bool> TryCreateAsync(Room room, CancellationToken cancellationToken, PlayerSession? soloPlayer = null);
    Task<JoinResult> TryJoinAsync(string code, PlayerSession player, int capacity, CancellationToken cancellationToken);
    Task<Lobby?> GetLobbyAsync(string code, string tokenHash, CancellationToken cancellationToken);
}

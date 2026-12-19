using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Repositories;

namespace DiskiChallenge.Core.Services;

public sealed class GetLobby(IRoomRepository repository)
{
    public Task<Lobby?> ExecuteAsync(string code, string tokenHash, CancellationToken cancellationToken) =>
        repository.GetLobbyAsync(code.Trim().ToUpperInvariant(), tokenHash, cancellationToken);
}

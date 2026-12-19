using DiskiChallenge.Core.Contracts;

namespace DiskiChallenge.Core.Repositories;

public interface IRoundRepository
{
    // A null previous round starts the game. Advancing requires the round being replaced.
    Task<StartRoundResult> StartAsync(
        string code, string hostTokenHash, Guid? previousRoundId, CancellationToken cancellationToken);
    Task<ReplayResult> ReplayAsync(
        string code, string hostTokenHash, Guid finishedRoundId, CancellationToken cancellationToken, int? roundCount = null, int? roundDurationSeconds = null);
}


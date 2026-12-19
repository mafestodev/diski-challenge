using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Repositories;

namespace DiskiChallenge.Core.Services;

public sealed class StartRound(IRoundRepository repository, IRoomNotifier notifier)
{
    public async Task<StartRoundResult> ExecuteAsync(
        string code, string hostTokenHash, Guid? previousRoundId, CancellationToken cancellationToken)
    {
        var result = await repository.StartAsync(
            code.Trim().ToUpperInvariant(), hostTokenHash, previousRoundId, cancellationToken);
        if (result.Status == StartRoundStatus.Started)
            await notifier.RoundStartedAsync(result.RoomId!.Value);
        return result;
    }
}

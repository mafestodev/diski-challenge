using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Repositories;

namespace DiskiChallenge.Core.Services;

public sealed class ReplayGame(IRoundRepository repository, IRoomNotifier notifier)
{
    public async Task<ReplayResult> ExecuteAsync(
        string code, string hostTokenHash, Guid finishedRoundId, CancellationToken cancellationToken, int? roundCount = null, int? roundDurationSeconds = null)
    {
        if (roundCount is not null && !Rounds.GameOptions.IsValid(roundCount.Value))
            return new(ReplayStatus.InvalidRoundCount);
        if (roundDurationSeconds is not null && !Rounds.GameOptions.IsValidDuration(roundDurationSeconds.Value))
            return new(ReplayStatus.InvalidRoundDuration);
        if (finishedRoundId == Guid.Empty) return new(ReplayStatus.StaleGame);
        var result = await repository.ReplayAsync(
            code.Trim().ToUpperInvariant(), hostTokenHash, finishedRoundId, cancellationToken, roundCount, roundDurationSeconds);
        if (result.Status == ReplayStatus.Started)
            await notifier.RoundStartedAsync(result.RoomId!.Value);
        return result;
    }
}

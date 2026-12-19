using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Repositories;
using DiskiChallenge.Core.Rounds;

namespace DiskiChallenge.Core.Services;

public sealed class SubmitGuess(IGuessRepository repository, IRoomNotifier notifier)
{
    public async Task<GuessResult> ExecuteAsync(
        string code, string playerTokenHash, SubmitGuessRequest request,
        DateTimeOffset receivedAt, CancellationToken cancellationToken)
    {
        if (request.RoundId == Guid.Empty || request.RequestId == Guid.Empty ||
            request.PlayerId <= 0)
            return new(GuessStatus.InvalidRequest);

        var result = await repository.SubmitAsync(code.Trim().ToUpperInvariant(), playerTokenHash,
            request, receivedAt, cancellationToken);
        if (result.Status == GuessStatus.Accepted)
            await notifier.GuessSubmittedAsync(result.RoomId!.Value);
        return result;
    }
}

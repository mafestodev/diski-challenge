using DiskiChallenge.Core.Contracts;

namespace DiskiChallenge.Core.Repositories;

public interface IGuessRepository
{
    Task<GuessResult> SubmitAsync(
        string code, string playerTokenHash, SubmitGuessRequest request,
        DateTimeOffset receivedAt, CancellationToken cancellationToken);
}

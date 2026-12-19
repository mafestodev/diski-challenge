namespace DiskiChallenge.Core.Entities;

public sealed record GuessSubmission(
    Guid PlayerId, Guid RequestId, Guid RoundId, int SelectedPlayerId,
    int AttemptNumber, bool Correct, int Points, DateTimeOffset ReceivedAt);

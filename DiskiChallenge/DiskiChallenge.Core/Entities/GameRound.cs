namespace DiskiChallenge.Core.Entities;

public sealed record GameRound(
    Guid Id, Guid RoomId, int Number, string QuestionId,
    DateTimeOffset StartsAt, DateTimeOffset EndsAt)
{
    // Existing saved games contain three rounds. New games set this explicitly.
    public DateTimeOffset? CompletedAt { get; set; }
    public bool HasEnded(DateTimeOffset now) => CompletedAt is not null || now >= EndsAt;
    public string QuestionBankId { get; init; } = "sample-v1";
    public int TotalRounds { get; init; } = 3;
    public int GameNumber { get; init; } = 1;
}

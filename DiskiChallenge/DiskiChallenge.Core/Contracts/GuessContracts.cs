namespace DiskiChallenge.Core.Contracts;

public sealed record PlayerOption(int Id, string Name, string? DisplayName = null)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public string DisplayLabel => DisplayName ?? Name;
}
public sealed record SubmitGuessRequest(Guid RoundId, Guid RequestId, int PlayerId);
public sealed record GuessResponse(bool Correct, int Points, int AttemptsUsed, int AttemptsRemaining);
public sealed record PlayerRoundProgress(int AttemptsUsed, int AttemptsRemaining, bool AnsweredCorrectly, int Points);
public enum GuessStatus
{
    Accepted, InvalidRequest, RoomUnavailable, Forbidden, RoundClosed,
    AttemptsExhausted, AlreadyCorrect, RequestConflict
}
public sealed record GuessResult(GuessStatus Status, GuessResponse? Response = null, Guid? RoomId = null);

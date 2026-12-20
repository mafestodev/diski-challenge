namespace DiskiChallenge.Core.Contracts;

public sealed record TeammateClue(string Player, string Club);
public sealed record RoundView(
    Guid Id, int Number, DateTimeOffset StartsAt, DateTimeOffset EndsAt,
    IReadOnlyList<TeammateClue> Clues, string? Answer);
public sealed record PlayerRoundResult(int Number, bool Correct);
public sealed record GameView(string Status, int TotalRounds, RoundView Round, PlayerRoundProgress? MyProgress = null, int GameNumber = 1, string PlayerCatalogId = "sample-v1", IReadOnlyList<PlayerRoundResult>? MyRoundResults = null);
public sealed record NextRoundRequest(Guid RoundId);

public enum StartRoundStatus
{
    Started, RoomUnavailable, Forbidden, NoPlayers, AlreadyStarted,
    RoundInProgress, StaleRound, GameComplete
}

public sealed record StartRoundResult(StartRoundStatus Status, Guid? RoomId = null);

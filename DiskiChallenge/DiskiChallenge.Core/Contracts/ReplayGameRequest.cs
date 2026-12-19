namespace DiskiChallenge.Core.Contracts;

public sealed record ReplayGameRequest(Guid FinishedRoundId, int? RoundCount = null, int? RoundDurationSeconds = null);
public enum ReplayStatus { Started, RoomUnavailable, Forbidden, NotFinished, StaleGame, NoPlayers, InvalidRoundCount, InvalidRoundDuration }
public sealed record ReplayResult(ReplayStatus Status, Guid? RoomId = null);

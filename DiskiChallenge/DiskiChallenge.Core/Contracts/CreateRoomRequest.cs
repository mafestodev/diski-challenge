namespace DiskiChallenge.Core.Contracts;

public sealed record CreateRoomRequest(int RoundCount = 5, int RoundDurationSeconds = 120);

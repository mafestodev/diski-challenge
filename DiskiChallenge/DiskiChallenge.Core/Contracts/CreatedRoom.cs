namespace DiskiChallenge.Core.Contracts;

public sealed record CreatedRoom(Guid RoomId, string Code, string HostToken, DateTimeOffset ExpiresAt, int RoundCount = 5, int RoundDurationSeconds = 120);

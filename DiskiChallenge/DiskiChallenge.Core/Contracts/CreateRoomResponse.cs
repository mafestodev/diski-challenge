namespace DiskiChallenge.Core.Contracts;

public sealed record CreateRoomResponse(
    Guid RoomId, string Code, string JoinPath, string HostToken, DateTimeOffset ExpiresAt, int RoundCount = 5, int RoundDurationSeconds = 120);

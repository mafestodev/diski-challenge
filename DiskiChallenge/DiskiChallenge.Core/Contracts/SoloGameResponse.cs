namespace DiskiChallenge.Core.Contracts;

public sealed record SoloGameResponse(
    Guid RoomId, string Code, string HostToken, string PlayerToken, Guid PlayerId, Lobby Lobby);

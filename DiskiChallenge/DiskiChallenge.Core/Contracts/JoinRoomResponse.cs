
namespace DiskiChallenge.Core.Contracts;

public sealed record JoinRoomResponse(Guid PlayerId, string PlayerToken, Lobby Lobby);

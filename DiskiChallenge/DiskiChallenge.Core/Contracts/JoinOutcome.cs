namespace DiskiChallenge.Core.Contracts;

public sealed record JoinOutcome(JoinStatus Status, Guid? PlayerId = null, string? PlayerToken = null, Lobby? Lobby = null);

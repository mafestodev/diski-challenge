namespace DiskiChallenge.Core.Entities;

public sealed record Room(Guid Id, string Code, string HostTokenHash, DateTimeOffset ExpiresAt)
{
    public bool IsSinglePlayer { get; init; }
    public int RoundCount { get; set; } = 5;
    public int RoundDurationSeconds { get; set; } = 120;
}

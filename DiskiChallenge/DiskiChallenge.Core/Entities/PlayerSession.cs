namespace DiskiChallenge.Core.Entities;

public sealed record PlayerSession(Guid Id, string Nickname, string TokenHash)
{
    public Guid RoomId { get; init; }
    public string NormalizedNickname { get; init; } = Nickname.ToUpperInvariant();
}

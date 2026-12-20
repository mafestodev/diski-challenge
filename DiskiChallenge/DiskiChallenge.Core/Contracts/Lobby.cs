namespace DiskiChallenge.Core.Contracts;

public sealed record LobbyPlayer(Guid Id, string Nickname, int Score = 0, int RoundPoints = 0);
public sealed record Lobby(Guid RoomId, string Code, DateTimeOffset ExpiresAt, IReadOnlyList<LobbyPlayer> Players,
    DateTimeOffset ServerNow = default, GameView? Game = null, int RoundCount = 5, bool IsSinglePlayer = false, int RoundDurationSeconds = 120);

public enum JoinStatus { Joined, InvalidNickname, RoomUnavailable, NicknameTaken, RoomFull }

public sealed record JoinResult(JoinStatus Status, Lobby? Lobby = null);

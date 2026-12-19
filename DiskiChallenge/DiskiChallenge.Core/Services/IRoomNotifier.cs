namespace DiskiChallenge.Core.Services;

public interface IRoomNotifier
{
    Task LobbyChangedAsync(Guid roomId);
    Task RoundStartedAsync(Guid roomId);
    Task GuessSubmittedAsync(Guid roomId);
}

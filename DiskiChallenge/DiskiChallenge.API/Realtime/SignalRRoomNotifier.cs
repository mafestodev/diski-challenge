using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Services;
using Microsoft.AspNetCore.SignalR;

namespace DiskiChallenge.API.Realtime;

public sealed class SignalRRoomNotifier(
    IHubContext<LobbyHub> hub,
    ILogger<SignalRRoomNotifier> logger) : IRoomNotifier
{
    public Task LobbyChangedAsync(Guid roomId) => SendAsync("LobbyChanged", roomId);
    public Task RoundStartedAsync(Guid roomId) => SendAsync("RoundStarted", roomId);

    public Task GuessSubmittedAsync(Guid roomId) => SendAsync("GuessSubmitted", roomId);

    private async Task SendAsync(string eventName, Guid roomId)
    {
        // A failed notification must not turn an already committed join into an HTTP error.
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        try
        {
            await hub.Clients.Group(LobbyHub.GroupName(roomId))
                .SendAsync(eventName, new LobbyChanged(roomId), timeout.Token);
        }
        catch (Exception error)
        {
            logger.LogWarning(error, "Lobby notification failed for room {RoomId}", roomId);
        }
    }
}

using DiskiChallenge.Core.Services;
using Microsoft.AspNetCore.SignalR;

namespace DiskiChallenge.API.Realtime;

public sealed class LobbyHub(GetLobby getLobby) : Hub
{
    private const string SubscriptionKey = "LobbyGroup";

    public async Task Subscribe(string code, string token)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(token) ||
            RoomToken.Hash(token) is not { } tokenHash)
            throw new HubException("A valid room session is required.");

        var lobby = await getLobby.ExecuteAsync(code, tokenHash, Context.ConnectionAborted);
        if (lobby is null)
            throw new HubException("Room access denied or room expired.");

        var group = GroupName(lobby.RoomId);
        if (Context.Items.TryGetValue(SubscriptionKey, out var value) && value is string previous && previous != group)
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, previous, Context.ConnectionAborted);

        await Groups.AddToGroupAsync(Context.ConnectionId, group, Context.ConnectionAborted);
        Context.Items[SubscriptionKey] = group;
    }

    public async Task Unsubscribe()
    {
        if (Context.Items.Remove(SubscriptionKey, out var group) && group is string name)
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, name, Context.ConnectionAborted);
    }

    internal static string GroupName(Guid roomId) => $"room:{roomId:N}";
}

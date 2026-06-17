using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace MessengerApp.Api.Hubs;

[Authorize]
public class VoiceHub : Hub
{
    public async Task JoinVoiceChannel(int channelId)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var userName = Context.User?.FindFirst(ClaimTypes.Name)?.Value ?? "Пользователь";

        await Groups.AddToGroupAsync(Context.ConnectionId, $"voice_{channelId}");

        await Clients.Group($"voice_{channelId}")
            .SendAsync("UserJoined", userId, userName);
    }

    public async Task LeaveVoiceChannel(int channelId)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"voice_{channelId}");

        await Clients.Group($"voice_{channelId}")
            .SendAsync("UserLeft", userId);
    }

    public async Task ToggleMute(int channelId, bool isMuted)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        await Clients.Group($"voice_{channelId}")
            .SendAsync("UserMuteChanged", userId, isMuted);
    }

    public async Task StartScreenShare(int channelId)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        await Clients.Group($"voice_{channelId}")
            .SendAsync("UserStartedScreenShare", userId);
    }

    public async Task StopScreenShare(int channelId)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        await Clients.Group($"voice_{channelId}")
            .SendAsync("UserStoppedScreenShare", userId);
    }

    public async Task SendVoiceChatMessage(int channelId, string message)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var userName = Context.User?.FindFirst(ClaimTypes.Name)?.Value ?? "Пользователь";

        await Clients.Group($"voice_{channelId}")
            .SendAsync("ReceiveVoiceChatMessage", userId, userName, message, DateTime.UtcNow.ToString("HH:mm"));
    }
}
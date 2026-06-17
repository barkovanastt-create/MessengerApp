using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace MessengerApp.Api.Hubs;

[Authorize]
public class CallHub : Hub
{
    public async Task StartCall(string targetUserId, bool withVideo)
    {
        var callerId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var callerName = Context.User?.FindFirst(ClaimTypes.Name)?.Value ?? "Пользователь";

        // Уведомляем целевого пользователя
        await Clients.User(targetUserId).SendAsync("IncomingCall",
            callerId, callerName, withVideo, Context.ConnectionId);
    }

    public async Task AcceptCall(string callerConnectionId)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        await Clients.Client(callerConnectionId).SendAsync("CallAccepted", userId);
    }

    public async Task RejectCall(string callerConnectionId)
    {
        await Clients.Client(callerConnectionId).SendAsync("CallRejected");
    }

    public async Task EndCall(string targetUserId)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        await Clients.User(targetUserId).SendAsync("CallEnded", userId);
    }
}
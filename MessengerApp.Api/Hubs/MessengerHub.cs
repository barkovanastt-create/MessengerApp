using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using System.Security.Claims;

namespace MessengerApp.Api.Hubs;

[Authorize]
public class MessengerHub : Hub
{
    private static readonly ConcurrentDictionary<string, string> OnlineUsers = new();

    // ✅ Вспомогательный метод для получения UserId
    private string? GetUserId() => Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    public override async Task OnConnectedAsync()
    {
        var userId = GetUserId();
        if (!string.IsNullOrEmpty(userId))
        {
            OnlineUsers[userId] = Context.ConnectionId;
            Console.WriteLine($"🟢 [MessengerHub] User connected: {userId}");

            // Уведомляем всех, что этот пользователь онлайн
            await Clients.All.SendAsync("UserStatusChanged", userId, true);
        }
        else
        {
            Console.WriteLine("⚠️ [MessengerHub] Connected without userId!");
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = GetUserId();
        if (!string.IsNullOrEmpty(userId) && OnlineUsers.TryRemove(userId, out _))
        {
            Console.WriteLine($"🔴 [MessengerHub] User disconnected: {userId}");

            // Уведомляем всех, что пользователь офлайн
            await Clients.All.SendAsync("UserStatusChanged", userId, false);
        }
        await base.OnDisconnectedAsync(exception);
    }

    // === СООБЩЕНИЯ ===
    public async Task SendMessage(string receiverId, string content)
    {
        var senderId = GetUserId();
        var senderName = Context.User?.FindFirst(ClaimTypes.Name)?.Value ?? "Я";

        if (string.IsNullOrEmpty(senderId)) return;

        if (OnlineUsers.TryGetValue(receiverId, out var receiverConnectionId))
        {
            await Clients.Client(receiverConnectionId).SendAsync("ReceiveMessage", senderId, senderName, content, DateTime.UtcNow);
        }
    }

    // === WebRTC СИГНАЛИЗАЦИЯ ===
    public async Task SendCallOffer(string targetUserId, string offer)
    {
        var callerId = GetUserId();
        if (string.IsNullOrEmpty(callerId)) return;

        if (OnlineUsers.TryGetValue(targetUserId, out var connId))
        {
            await Clients.Client(connId).SendAsync("OnCallOffer", callerId, offer);
        }
    }

    public async Task SendCallAnswer(string targetUserId, string answer)
    {
        var callerId = GetUserId();
        if (string.IsNullOrEmpty(callerId)) return;

        if (OnlineUsers.TryGetValue(targetUserId, out var connId))
        {
            await Clients.Client(connId).SendAsync("OnCallAnswer", callerId, answer);
        }
    }

    public async Task SendIceCandidate(string targetUserId, string candidate)
    {
        var callerId = GetUserId();
        if (string.IsNullOrEmpty(callerId)) return;

        if (OnlineUsers.TryGetValue(targetUserId, out var connId))
        {
            await Clients.Client(connId).SendAsync("OnIceCandidate", callerId, candidate);
        }
    }

    public async Task EndCallSignal(string targetUserId)
    {
        var callerId = GetUserId();
        if (string.IsNullOrEmpty(callerId)) return;

        if (OnlineUsers.TryGetValue(targetUserId, out var connId))
        {
            await Clients.Client(connId).SendAsync("OnCallEndedSignal", callerId);
        }
    }

    public async Task RejectCall(string targetUserId)
    {
        var callerId = GetUserId();
        if (string.IsNullOrEmpty(callerId)) return;

        if (OnlineUsers.TryGetValue(targetUserId, out var connId))
        {
            await Clients.Client(connId).SendAsync("OnCallRejected", callerId);
        }
    }
}
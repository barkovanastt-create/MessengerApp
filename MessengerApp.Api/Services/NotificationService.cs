using Microsoft.AspNetCore.SignalR;
using MessengerApp.Api.Hubs;

namespace MessengerApp.Api.Services;

public class NotificationService
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public NotificationService(IHubContext<NotificationHub> hubContext)
    {
        _hubContext = hubContext;
    }

    // Уведомление о входящей заявке в друзья
    public async Task SendFriendRequestAsync(string receiverId, string senderName, string senderUsername)
    {
        await _hubContext.Clients.Group($"user_{receiverId}").SendAsync("FriendRequest", new
        {
            type = "friend_request",
            senderName,
            senderUsername,
            message = $"{senderName} хочет добавить вас в друзья",
            timestamp = DateTime.UtcNow
        });
    }

    // Уведомление о принятии заявки
    public async Task SendFriendAcceptedAsync(string receiverId, string accepterName)
    {
        await _hubContext.Clients.Group($"user_{receiverId}").SendAsync("FriendAccepted", new
        {
            type = "friend_accepted",
            friendName = accepterName,
            message = $"{accepterName} принял вашу заявку в друзья",
            timestamp = DateTime.UtcNow
        });
    }

    // Уведомление об отклонении заявки
    public async Task SendFriendDeclinedAsync(string receiverId, string declinerName)
    {
        await _hubContext.Clients.Group($"user_{receiverId}").SendAsync("FriendDeclined", new
        {
            type = "friend_declined",
            friendName = declinerName,
            message = $"{declinerName} отклонил вашу заявку",
            timestamp = DateTime.UtcNow
        });
    }

    // Уведомление о новом личном сообщении
    public async Task SendDirectMessageAsync(string receiverId, string senderName, string content)
    {
        await _hubContext.Clients.Group($"user_{receiverId}").SendAsync("NewDirectMessage", new
        {
            type = "new_message",
            senderName,
            preview = content.Length > 50 ? content.Substring(0, 50) + "..." : content,
            timestamp = DateTime.UtcNow
        });
    }
}
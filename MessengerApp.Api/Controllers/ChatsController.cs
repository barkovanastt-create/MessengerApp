using MessengerApp.Api.Data;
using MessengerApp.Api.Hubs;
using MessengerApp.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MessengerApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ChatsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ChatsController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string GetUserId() => User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";

    [HttpGet]
    public async Task<ActionResult> GetChats()
    {
        var userId = GetUserId();
        Console.WriteLine($"🟢 [API GetChats] userId: {userId}");

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new { error = "User not authenticated" });
        }

        // Получаем все DirectMessages где участвует пользователь
        var allMessages = await _context.DirectMessages
            .Where(dm => dm.SenderId == userId || dm.ReceiverId == userId)
            .Include(dm => dm.Sender)
            .Include(dm => dm.Receiver)
            .OrderByDescending(dm => dm.CreatedAt)
            .ToListAsync();

        Console.WriteLine($"🟢 [API GetChats] Found {allMessages.Count} messages in DB");

        var result = new List<object>();

        // Группируем в памяти
        var grouped = allMessages
            .GroupBy(dm => dm.SenderId == userId ? dm.ReceiverId : dm.SenderId);

        foreach (var g in grouped)
        {
            var otherUserId = g.Key;
            var firstMsg = g.First();

            // Для self-chat: Sender == Receiver == user
            var otherUser = firstMsg.SenderId == userId
                ? firstMsg.Receiver
                : firstMsg.Sender;

            Console.WriteLine($"🟢 [API GetChats] Chat: otherUserId={otherUserId}, name={otherUser?.DisplayName}, isSelf={otherUserId == userId}");

            result.Add(new
            {
                type = "direct",
                id = otherUserId,
                name = otherUser?.DisplayName ?? "Пользователь",
                username = otherUser?.Username ?? "",
                lastMessage = firstMsg.Content,
                lastMessageTime = firstMsg.CreatedAt,
                unreadCount = otherUserId == userId
                    ? 0
                    : g.Count(dm => dm.ReceiverId == userId && !dm.IsRead && dm.SenderId != userId)
            });
        }

        // Серверы пользователя
        var servers = await _context.ServerMembers
            .Where(sm => sm.UserId == userId)
            .Include(sm => sm.Server)
            .Select(sm => new
            {
                type = "server",
                id = sm.Server.Id.ToString(),
                name = sm.Server.Name,
                username = "",
                lastMessage = (string?)null,
                lastMessageTime = (DateTime?)null,
                unreadCount = 0
            })
            .ToListAsync();

        foreach (var s in servers) result.Add(s);

        Console.WriteLine($"🟢 [API GetChats] Returning {result.Count} chats total");
        return Ok(result);
    }

    [HttpGet("direct/{otherUserId}")]
    public async Task<ActionResult> GetDirectMessages(string otherUserId, [FromQuery] int limit = 50)
    {
        var userId = GetUserId();

        var messages = await _context.DirectMessages
            .Where(dm =>
                (dm.SenderId == userId && dm.ReceiverId == otherUserId) ||
                (dm.SenderId == otherUserId && dm.ReceiverId == userId))
            .OrderByDescending(dm => dm.CreatedAt)
            .Take(limit)
            .Include(dm => dm.Sender)
            .Select(dm => new
            {
                id = dm.Id,
                content = dm.IsDeleted ? "Сообщение удалено" : dm.Content,
                authorId = dm.SenderId,
                authorName = dm.Sender.DisplayName,
                createdAt = dm.CreatedAt,
                editedAt = dm.EditedAt,
                isRead = dm.IsRead,
                isDeleted = dm.IsDeleted
            })
            .ToListAsync();

        messages.Reverse();
        return Ok(messages);
    }

    [HttpPost("direct")]
    public async Task<ActionResult> SendDirectMessage([FromBody] SendDirectMessageRequest request)
    {
        var userId = GetUserId();
        var isSelfMessage = userId == request.ReceiverId;

        var message = new DirectMessage
        {
            SenderId = userId,
            ReceiverId = request.ReceiverId,
            Content = request.Content,
            CreatedAt = DateTime.UtcNow,
            IsRead = isSelfMessage
        };

        _context.DirectMessages.Add(message);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            id = message.Id,
            content = message.Content,
            authorId = userId,
            createdAt = message.CreatedAt,
            isRead = message.IsRead
        });
    }

    [HttpPost("direct/{otherUserId}/read")]
    public async Task<IActionResult> MarkAsRead(string otherUserId)
    {
        var userId = GetUserId();

        var messages = await _context.DirectMessages
            .Where(dm => dm.SenderId == otherUserId
                      && dm.ReceiverId == userId
                      && !dm.IsRead)
            .ToListAsync();

        if (!messages.Any()) return Ok();

        var now = DateTime.UtcNow;
        foreach (var msg in messages)
        {
            msg.IsRead = true;
            msg.ReadAt = now;
        }

        await _context.SaveChangesAsync();

        // Уведомляем отправителя через SignalR
        var hubContext = HttpContext.RequestServices.GetRequiredService<IHubContext<ChatHub>>();
        await hubContext.Clients.User(otherUserId)
            .SendAsync("MessageRead", messages.Select(m => m.Id).ToList());

        return Ok();
    }
    // Редактирование сообщения
    [HttpPut("direct/message/{messageId}")]
    public async Task<IActionResult> EditDirectMessage(int messageId, [FromBody] EditMessageRequest request)
    {
        var userId = GetUserId();

        var message = await _context.DirectMessages
            .FirstOrDefaultAsync(m => m.Id == messageId && m.SenderId == userId);

        if (message == null) return NotFound();
        if (message.IsDeleted) return BadRequest("Сообщение удалено");

        message.Content = request.Content;
        message.EditedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return Ok();
    }

    // Удаление сообщения
    [HttpDelete("direct/message/{messageId}")]
    public async Task<IActionResult> DeleteDirectMessage(int messageId)
    {
        var userId = GetUserId();

        var message = await _context.DirectMessages
            .FirstOrDefaultAsync(m => m.Id == messageId && m.SenderId == userId);

        if (message == null) return NotFound();

        message.IsDeleted = true;
        await _context.SaveChangesAsync();
        return Ok();
    }
}

public record SendDirectMessageRequest(string ReceiverId, string Content);
public record EditMessageRequest(string Content);
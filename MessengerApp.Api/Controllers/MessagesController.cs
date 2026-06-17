using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using MessengerApp.Api.Data;
using MessengerApp.Api.DTOs;
using MessengerApp.Api.Models;

namespace MessengerApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MessagesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public MessagesController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string GetUserId() => User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";

    // GET: api/messages/channel/5
    [HttpGet("channel/{channelId}")]
    public async Task<ActionResult<IEnumerable<MessageDto>>> GetChannelMessages(int channelId, [FromQuery] int limit = 50)
    {
        var userId = GetUserId();

        var messages = await _context.Messages
            .Where(m => m.ChannelId == channelId)
            .OrderByDescending(m => m.CreatedAt)
            .Take(limit)
            .Include(m => m.Author)
            .Select(m => new MessageDto(
                m.Id,
                m.Content,
                m.Author.DisplayName,
                m.CreatedAt,
                m.ReplyToId
            ))
            .ToListAsync();

        messages.Reverse(); // Возвращаем в хронологическом порядке
        return Ok(messages);
    }

    // POST: api/messages
    [HttpPost]
    public async Task<ActionResult<MessageDto>> SendMessage([FromBody] SendMessageRequest request, [FromQuery] int channelId)
    {
        var userId = GetUserId();

        var message = new Message
        {
            Content = request.Content,
            AuthorId = userId,
            ChannelId = channelId,
            ReplyToId = request.ReplyToId
        };

        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        var user = await _context.Users.FindAsync(userId);

        return Ok(new MessageDto(
            message.Id,
            message.Content,
            user?.DisplayName ?? "Unknown",
            message.CreatedAt,
            message.ReplyToId
        ));
    }

    // DELETE: api/messages/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteMessage(int id)
    {
        var userId = GetUserId();
        var message = await _context.Messages.FindAsync(id);

        if (message == null) return NotFound();
        if (message.AuthorId != userId) return Forbid();

        _context.Messages.Remove(message);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
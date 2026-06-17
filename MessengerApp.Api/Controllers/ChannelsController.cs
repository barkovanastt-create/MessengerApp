using MessengerApp.Api.Data;
using MessengerApp.Api.DTOs;
using MessengerApp.Api.Models;
using MessengerApp.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MessengerApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ChannelsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ChannelsController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string GetUserId() => User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";

    // GET: api/channels/server/5
    [HttpGet("server/{serverId}")]
    public async Task<ActionResult<IEnumerable<DTOs.ChannelDto>>> GetServerChannels(int serverId)
    {
        var userId = GetUserId();

        // Проверяем, что пользователь является участником сервера
        var isMember = await _context.ServerMembers
            .AnyAsync(m => m.ServerId == serverId && m.UserId == userId);

        if (!isMember) return Forbid();

        var channels = await _context.Channels
            .Where(c => c.ServerId == serverId)
            .Select(c => new Shared.DTOs.ChannelDto(
                c.Id,
                c.Name,
                c.Type,
                c.ServerId,
                c.FolderId
            ))
            .ToListAsync();

        return Ok(channels);
    }

    // POST: api/channels
    [HttpPost]
    public async Task<ActionResult<DTOs.ChannelDto>> CreateChannel([FromBody] CreateChannelRequest request, [FromQuery] int serverId)
    {
        var userId = GetUserId();
        var server = await _context.Servers.FindAsync(serverId);

        if (server == null) return NotFound();
        if (server.OwnerId != userId) return Forbid();

        var channel = new Channel
        {
            Name = request.Name,
            Type = request.Type,
            ServerId = serverId,
            FolderId = request.FolderId
        };

        _context.Channels.Add(channel);
        await _context.SaveChangesAsync();

        return Ok(new Shared.DTOs.ChannelDto(
            channel.Id,
            channel.Name,
            channel.Type,
            channel.ServerId,
            channel.FolderId
        ));
    }

    // DELETE: api/channels/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteChannel(int id)
    {
        var userId = GetUserId();
        var channel = await _context.Channels.FindAsync(id);

        if (channel == null) return NotFound();

        var server = await _context.Servers.FindAsync(channel.ServerId);
        if (server == null) return NotFound();
        if (server.OwnerId != userId) return Forbid();

        _context.Channels.Remove(channel);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
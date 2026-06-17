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
public class ServersController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ServersController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string GetUserId() => User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";

    // GET: api/servers
    [HttpGet]
    public async Task<ActionResult<IEnumerable<DTOs.ServerDto>>> GetMyServers()
    {
        var userId = GetUserId();

        var servers = await _context.Servers
            .Where(s => s.OwnerId == userId || s.Members.Any(m => m.UserId == userId))
            .Select(s => new Shared.DTOs.ServerDto(
                s.Id,
                s.Name,
                s.OwnerId,
                s.CreatedAt,
                s.Channels.Count,
                s.Members.Count
            ))
            .ToListAsync();

        return Ok(servers);
    }

    // GET: api/servers/5
    [HttpGet("{id}")]
    public async Task<ActionResult<DTOs.ServerDto>> GetServer(int id)
    {
        var userId = GetUserId();

        var server = await _context.Servers
            .Where(s => s.Id == id && (s.OwnerId == userId || s.Members.Any(m => m.UserId == userId)))
            .Select(s => new Shared.DTOs.ServerDto(
                s.Id,
                s.Name,
                s.OwnerId,
                s.CreatedAt,
                s.Channels.Count,
                s.Members.Count
            ))
            .FirstOrDefaultAsync();

        if (server == null) return NotFound();

        return Ok(server);
    }

    // POST: api/servers
    [HttpPost]
    public async Task<ActionResult<DTOs.ServerDto>> CreateServer([FromBody] CreateServerRequest request)
    {
        var userId = GetUserId();

        var server = new Server
        {
            Name = request.Name,
            OwnerId = userId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Servers.Add(server);

        // Добавляем владельца как участника
        _context.ServerMembers.Add(new ServerMember
        {
            ServerId = server.Id,
            UserId = userId,
            JoinedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();

        return Ok(new Shared.DTOs.ServerDto(
            server.Id,
            server.Name,
            server.OwnerId,
            server.CreatedAt,
            0,
            1
        ));
    }

    // DELETE: api/servers/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteServer(int id)
    {
        var userId = GetUserId();
        var server = await _context.Servers.FindAsync(id);

        if (server == null) return NotFound();
        if (server.OwnerId != userId) return Forbid();

        _context.Servers.Remove(server);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
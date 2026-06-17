using MessengerApp.Api.Data;
using MessengerApp.Api.DTOs;  // ← ДОЛЖНО БЫТЬ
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
public class FoldersController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public FoldersController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string GetUserId() => User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";

    // GET: api/folders/server/5
    [HttpGet("server/{serverId}")]
    public async Task<ActionResult<IEnumerable<DTOs.FolderDto>>> GetServerFolders(int serverId)
    {
        var folders = await _context.Folders
            .Where(f => f.ServerId == serverId)
            .OrderBy(f => f.Position)
            .Select(f => new Shared.DTOs.FolderDto(f.Id, f.Name, f.Position))
            .ToListAsync();

        return Ok(folders);
    }

    // POST: api/folders
    [HttpPost]
    public async Task<ActionResult<DTOs.FolderDto>> CreateFolder([FromBody] CreateFolderRequest request, [FromQuery] int serverId)
    {
        var userId = GetUserId();
        var server = await _context.Servers.FindAsync(serverId);

        if (server == null) return NotFound();
        if (server.OwnerId != userId) return Forbid();

        var folder = new Folder
        {
            Name = request.Name,
            ServerId = serverId,
            Position = await _context.Folders.CountAsync(f => f.ServerId == serverId)
        };

        _context.Folders.Add(folder);
        await _context.SaveChangesAsync();

        return Ok(new Shared.DTOs.FolderDto(folder.Id, folder.Name, folder.Position));
    }
}
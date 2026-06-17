using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using MessengerApp.Api.Data;
using MessengerApp.Api.Models;
using MessengerApp.Api.Models.Requests; // ← добавлен using

namespace MessengerApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<User> _userManager;

    public UsersController(ApplicationDbContext context, UserManager<User> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    private string GetUserId() => User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";

    [HttpGet("search")]
    public async Task<ActionResult> SearchUsers([FromQuery] string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return Ok(new List<object>());
        }

        var currentUserId = GetUserId();

        var users = await _context.Users
            .Where(u => (u.Username != null && u.Username.Contains(query)) ||
                        (u.Email != null && u.Email.Contains(query)) ||
                        u.DisplayName.Contains(query))
            .Where(u => u.Id != currentUserId)
            .Take(10)
            .Select(u => new
            {
                u.Id,
                u.DisplayName,
                u.Username,
                u.Email,
                IsAlreadyContact = _context.Contacts.Any(c =>
                    ((c.UserId == currentUserId && c.ContactUserId == u.Id) ||
                     (c.UserId == u.Id && c.ContactUserId == currentUserId)) &&
                    c.Status == ContactStatus.Accepted)
            })
            .ToListAsync();

        return Ok(users);
    }

    [HttpPost("contacts/by-id")]
    public async Task<IActionResult> AddContactByUserId([FromBody] AddContactByIdRequest request)
    {
        var userId = GetUserId();

        if (userId == request.UserId)
        {
            return BadRequest(new { error = "Нельзя добавить себя в контакты" });
        }

        var targetUser = await _userManager.FindByIdAsync(request.UserId);
        if (targetUser == null)
        {
            return NotFound(new { error = "Пользователь не найден" });
        }

        var existing = await _context.Contacts
            .FirstOrDefaultAsync(c =>
                (c.UserId == userId && c.ContactUserId == request.UserId) ||
                (c.UserId == request.UserId && c.ContactUserId == userId));

        if (existing != null)
        {
            if (existing.Status == ContactStatus.Accepted)
            {
                return BadRequest(new { error = "Пользователь уже в контактах" });
            }
            return BadRequest(new { error = "Заявка уже отправлена" });
        }

        var contact = new Contact
        {
            UserId = userId,
            ContactUserId = request.UserId,
            Status = ContactStatus.Pending
        };

        _context.Contacts.Add(contact);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Заявка отправлена" });
    }
}
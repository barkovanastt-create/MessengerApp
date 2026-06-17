using MessengerApp.Api.Data;
using MessengerApp.Api.Models;
using MessengerApp.Api.Models.Requests; // ← добавлен using на общие DTO
using MessengerApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MessengerApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ContactsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<User> _userManager;
    private readonly NotificationService _notificationService;

    public ContactsController(
        ApplicationDbContext context,
        UserManager<User> userManager,
        NotificationService notificationService)
    {
        _context = context;
        _userManager = userManager;
        _notificationService = notificationService;
    }

    private string GetUserId() => User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";

    [HttpGet]
    public async Task<ActionResult> GetContacts([FromQuery] string? status = null)
    {
        var userId = GetUserId();

        // ✅ Исправлено: фильтрация ДО Include, чтобы сохранить IIncludableQueryable
        IQueryable<Contact> baseQuery = _context.Contacts
            .Where(c => c.UserId == userId || c.ContactUserId == userId);

        if (status != null && Enum.TryParse<ContactStatus>(status, true, out var contactStatus))
        {
            baseQuery = baseQuery.Where(c => c.Status == contactStatus);
        }

        var contacts = await baseQuery
            .Include(c => c.User)
            .Include(c => c.ContactUser)
            .Select(c => new
            {
                id = c.Id,
                userId = c.UserId == userId ? c.ContactUserId : c.UserId,
                displayName = c.UserId == userId ? c.ContactUser!.DisplayName : c.User!.DisplayName,
                username = c.UserId == userId ? c.ContactUser!.Username : c.User!.Username,
                status = c.Status.ToString(),
                createdAt = c.CreatedAt,
                isIncoming = c.ContactUserId == userId,
                isOutgoing = c.UserId == userId
            })
            .ToListAsync();

        return Ok(contacts);
    }

    [HttpPost]
    public async Task<ActionResult> AddContact([FromBody] AddContactRequest request)
    {
        var userId = GetUserId();

        var targetUser = await _userManager.Users
            .FirstOrDefaultAsync(u => u.Username == request.UsernameOrEmail || u.Email == request.UsernameOrEmail);

        if (targetUser == null)
        {
            return NotFound(new { error = "Пользователь не найден" });
        }

        if (targetUser.Id == userId)
        {
            return BadRequest(new { error = "Нельзя добавить себя в контакты" });
        }

        var existing = await _context.Contacts
            .FirstOrDefaultAsync(c =>
                (c.UserId == userId && c.ContactUserId == targetUser.Id) ||
                (c.UserId == targetUser.Id && c.ContactUserId == userId));

        if (existing != null)
        {
            if (existing.Status == ContactStatus.Accepted)
                return BadRequest(new { error = "Пользователь уже в контактах" });
            return BadRequest(new { error = "Заявка уже отправлена" });
        }

        var currentUser = await _userManager.FindByIdAsync(userId);

        var contact = new Contact
        {
            UserId = userId,
            ContactUserId = targetUser.Id,
            Status = ContactStatus.Pending
        };

        _context.Contacts.Add(contact);
        await _context.SaveChangesAsync();

        // Уведомляем получателя
        try
        {
            await _notificationService.SendFriendRequestAsync(
                targetUser.Id,
                currentUser?.DisplayName ?? "Пользователь",
                currentUser?.Username ?? "");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Notification error: {ex.Message}");
        }

        return Ok(new { message = "Заявка отправлена" });
    }

    [HttpPost("by-id")]
    public async Task<IActionResult> AddContactById([FromBody] AddContactByIdRequest request)
    {
        var userId = GetUserId();

        if (userId == request.UserId)
            return BadRequest(new { error = "Нельзя добавить себя в контакты" });

        var targetUser = await _userManager.FindByIdAsync(request.UserId);
        if (targetUser == null)
            return NotFound(new { error = "Пользователь не найден" });

        var existing = await _context.Contacts
            .FirstOrDefaultAsync(c =>
                (c.UserId == userId && c.ContactUserId == request.UserId) ||
                (c.UserId == request.UserId && c.ContactUserId == userId));

        if (existing != null)
        {
            if (existing.Status == ContactStatus.Accepted)
                return BadRequest(new { error = "Пользователь уже в контактах" });
            return BadRequest(new { error = "Заявка уже отправлена" });
        }

        var currentUser = await _userManager.FindByIdAsync(userId);

        var contact = new Contact
        {
            UserId = userId,
            ContactUserId = request.UserId,
            Status = ContactStatus.Pending
        };

        _context.Contacts.Add(contact);
        await _context.SaveChangesAsync();

        // Уведомляем получателя
        try
        {
            await _notificationService.SendFriendRequestAsync(
                request.UserId,
                currentUser?.DisplayName ?? "Пользователь",
                currentUser?.Username ?? "");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Notification error: {ex.Message}");
        }

        return Ok(new { message = "Заявка отправлена" });
    }

    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateContactStatus(int id, [FromBody] UpdateContactStatusRequest request)
    {
        var userId = GetUserId();

        var contact = await _context.Contacts
            .Include(c => c.User)
            .Include(c => c.ContactUser)
            .FirstOrDefaultAsync(c => c.Id == id && (c.UserId == userId || c.ContactUserId == userId));

        if (contact == null) return NotFound();

        var currentUser = userId == contact.UserId ? contact.ContactUser : contact.User;
        var originalSender = contact.UserId;

        if (request.Status == "accepted")
        {
            contact.Status = ContactStatus.Accepted;

            var reverseContact = new Contact
            {
                UserId = contact.ContactUserId,
                ContactUserId = contact.UserId,
                Status = ContactStatus.Accepted
            };
            _context.Contacts.Add(reverseContact);

            await _context.SaveChangesAsync();

            // Уведомляем отправителя что заявку приняли
            try
            {
                await _notificationService.SendFriendAcceptedAsync(
                    originalSender,
                    currentUser?.DisplayName ?? "Пользователь");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Notification error: {ex.Message}");
            }
        }
        else if (request.Status == "declined")
        {
            contact.Status = ContactStatus.Declined;
            await _context.SaveChangesAsync();

            // Уведомляем отправителя что заявку отклонили
            try
            {
                await _notificationService.SendFriendDeclinedAsync(
                    originalSender,
                    currentUser?.DisplayName ?? "Пользователь");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Notification error: {ex.Message}");
            }
        }

        return Ok();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteContact(int id)
    {
        var userId = GetUserId();

        var contact = await _context.Contacts
            .FirstOrDefaultAsync(c => c.Id == id && (c.UserId == userId || c.ContactUserId == userId));

        if (contact == null) return NotFound();

        _context.Contacts.Remove(contact);
        await _context.SaveChangesAsync();
        return Ok();
    }
}
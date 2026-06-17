using Microsoft.AspNetCore.Identity;

namespace MessengerApp.Api.Models;

public class User : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
    public string? Username { get; set; }
    public string? AvatarUrl { get; set; }
    public string? Bio { get; set; }
    public string Status { get; set; } = "online";
    public string? StatusText { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastSeenAt { get; set; }

    // Email confirmation - УДАЛИ EmailConfirmed, он уже есть в IdentityUser!
    public string? ConfirmationCode { get; set; }
    public DateTime? ConfirmationCodeExpiresAt { get; set; }

    public ICollection<ServerMember> ServerMembers { get; set; } = new List<ServerMember>();
    public ICollection<Contact> Contacts { get; set; } = new List<Contact>();
    public ICollection<Message> Messages { get; set; } = new List<Message>();
}
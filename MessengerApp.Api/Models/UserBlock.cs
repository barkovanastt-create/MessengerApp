namespace MessengerApp.Api.Models;

public class UserBlock
{
    public int Id { get; set; }
    public string BlockerId { get; set; } = string.Empty;  // Кто заблокировал
    public string BlockedId { get; set; } = string.Empty;  // Кого заблокировали
    public string? Reason { get; set; }
    public DateTime BlockedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public User Blocker { get; set; } = null!;
    public User Blocked { get; set; } = null!;
}
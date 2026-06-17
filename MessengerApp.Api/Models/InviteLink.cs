namespace MessengerApp.Api.Models;

public class InviteLink
{
    public int Id { get; set; }
    public string Code { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public int ServerId { get; set; }
    public string CreatedById { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
    public int? MaxUses { get; set; }
    public int UsesCount { get; set; }

    public Server Server { get; set; } = null!;
    public User CreatedBy { get; set; } = null!;
}
using System.Data;

namespace MessengerApp.Api.Models;

public class ServerMember
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int ServerId { get; set; }
    public int? RoleId { get; set; }
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User User { get; set; } = null!;
    public Server Server { get; set; } = null!;
    public Role? Role { get; set; }
}
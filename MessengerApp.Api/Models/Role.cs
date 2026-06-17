using Microsoft.AspNetCore.Identity;

namespace MessengerApp.Api.Models;

public class Role : IdentityRole
{
    public int ServerId { get; set; }
    public int Position { get; set; }
    public bool IsDefault { get; set; }
    public string Color { get; set; } = "#4a6cf7";

    // Navigation
    public Server Server { get; set; } = null!;
    public ICollection<ServerMember> Members { get; set; } = new List<ServerMember>();
    public ICollection<RolePermission> Permissions { get; set; } = new List<RolePermission>();
}
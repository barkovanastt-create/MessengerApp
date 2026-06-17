using System.Data;
using System.Threading.Channels;

namespace MessengerApp.Api.Models;

public class Server
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? IconUrl { get; set; }
    public string Abbreviation { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User Owner { get; set; } = null!;
    public ICollection<ServerMember> Members { get; set; } = new List<ServerMember>();
    public ICollection<Channel> Channels { get; set; } = new List<Channel>();
    public ICollection<Role> Roles { get; set; } = new List<Role>();
    public ICollection<Folder> Folders { get; set; } = new List<Folder>();
    public ICollection<InviteLink> InviteLinks { get; set; } = new List<InviteLink>();
}
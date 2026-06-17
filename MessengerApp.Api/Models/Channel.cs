namespace MessengerApp.Api.Models;

public class Channel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ChannelType Type { get; set; }
    public int ServerId { get; set; }
    public int? FolderId { get; set; }
    public int Position { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Server Server { get; set; } = null!;
    public Folder? Folder { get; set; }
    public ICollection<Message> Messages { get; set; } = new List<Message>();
    public ICollection<ChannelPermission> Permissions { get; set; } = new List<ChannelPermission>();
}

public enum ChannelType
{
    Text,
    Voice
}
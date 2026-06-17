using System.Net.Mail;

namespace MessengerApp.Api.Models;

public class Message
{
    public int Id { get; set; }
    public string Content { get; set; } = string.Empty;
    public string AuthorId { get; set; } = string.Empty;
    public int ChannelId { get; set; }
    public int? ReplyToId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EditedAt { get; set; }

    // Navigation properties
    public User Author { get; set; } = null!;
    public Channel Channel { get; set; } = null!;
    public Message? ReplyTo { get; set; }
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
}
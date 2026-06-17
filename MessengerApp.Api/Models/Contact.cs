using System.ComponentModel.DataAnnotations.Schema;

namespace MessengerApp.Api.Models;

public class Contact
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public string ContactUserId { get; set; } = string.Empty;

    public ContactStatus Status { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("UserId")]
    public User User { get; set; } = null!;

    [ForeignKey("ContactUserId")]
    public User ContactUser { get; set; } = null!;
}

public enum ContactStatus
{
    Pending,
    Accepted,
    Declined
}
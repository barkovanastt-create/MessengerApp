namespace MessengerApp.Api.Models;

public class UserStatus
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public UserPresence Presence { get; set; } = UserPresence.Online;
    public string? CustomStatus { get; set; }  // "На работе", "Играю"
    public string? Activity { get; set; }  // "Слушает Spotify"
    public DateTime LastActivityAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public User User { get; set; } = null!;
}

public enum UserPresence
{
    Online,
    Idle,
    DoNotDisturb,
    Invisible,
    Offline
}
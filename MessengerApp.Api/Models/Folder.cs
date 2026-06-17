namespace MessengerApp.Api.Models;

public class Folder
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int ServerId { get; set; }
    public int Position { get; set; }

    // Navigation properties
    public Server Server { get; set; } = null!;
    public ICollection<Channel> Channels { get; set; } = new List<Channel>();
}
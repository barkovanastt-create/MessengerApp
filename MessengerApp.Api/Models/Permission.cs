namespace MessengerApp.Api.Models;

public class RolePermission
{
    public int Id { get; set; }
    public int RoleId { get; set; }
    public PermissionType Permission { get; set; }

    public Role Role { get; set; } = null!;
}

public class ChannelPermission
{
    public int Id { get; set; }
    public int ChannelId { get; set; }
    public int RoleId { get; set; }
    public bool CanView { get; set; } = true;
    public bool CanSendMessages { get; set; } = true;
    public bool CanSpeak { get; set; } = true;

    public Channel Channel { get; set; } = null!;
    public Role Role { get; set; } = null!;
}

public enum PermissionType
{
    ManageServer,
    ManageChannels,
    ManageRoles,
    BanMembers,
    KickMembers,
    ManageMessages,
    PinMessages,
    MentionAll,
    ConnectVoice,
    Speak,
    Stream,
    Video
}
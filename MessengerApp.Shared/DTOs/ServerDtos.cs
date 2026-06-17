namespace MessengerApp.Api.DTOs;

public class ServerDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public List<ChannelDto> Channels { get; set; } = new();
    public List<FolderDto> Folders { get; set; } = new();
    public List<RoleDto> Roles { get; set; } = new();
    public List<MemberDto> Members { get; set; } = new();
}

public class ChannelDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Type { get; set; } = "text"; // text, voice
    public int? FolderId { get; set; }
    public string Description { get; set; } = "";
    public int ServerId { get; set; }
}

public class FolderDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int ServerId { get; set; }
    public List<ChannelDto> Channels { get; set; } = new();
}

public class RoleDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Color { get; set; } = "#4a6cf7";
    public int MembersCount { get; set; }
    public bool IsDefault { get; set; }
    public List<string> Permissions { get; set; } = new();
}

public class MemberDto
{
    public string UserId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Username { get; set; } = "";
    public string Role { get; set; } = "Участник";
    public bool IsOnline { get; set; }
    public bool IsOwner { get; set; }
    public string LastSeen { get; set; } = "";
}

public class ServerMessageDto
{
    public int Id { get; set; }
    public string AuthorId { get; set; } = "";
    public string AuthorName { get; set; } = "";
    public string Content { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public int ChannelId { get; set; }
    public string? ReplyTo { get; set; }
}

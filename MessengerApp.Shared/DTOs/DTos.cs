using System;
using System.Collections.Generic;
using System.Text;

namespace MessengerApp.Shared.DTOs
{

    public record ServerDto(
        int Id,
        string Name,
        string OwnerId,
        DateTime CreatedAt,
        int ChannelsCount,
        int MembersCount
    );

    public record CreateServerRequest(string Name, string? Description);

    public record ChannelDto(
        int Id,
        string Name,
        string Type,
        int ServerId,
        int? FolderId
    );

    public record CreateChannelRequest(string Name, string Type, int? FolderId);


    public record FolderDto(
        int Id,
        string Name,
        int Position
    );

    public record CreateFolderRequest(string Name);
}

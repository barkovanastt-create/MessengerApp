namespace MessengerApp.Api.DTOs;

public record MessageDto(int Id, string Content, string AuthorName, DateTime CreatedAt, int? ReplyToId);
public record SendMessageRequest(string Content, int? ReplyToId);
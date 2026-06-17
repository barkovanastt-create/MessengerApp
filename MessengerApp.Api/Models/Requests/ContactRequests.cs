namespace MessengerApp.Api.Models.Requests;

/// <summary>
/// Общие DTO-записи для работы с контактами.
/// Вынесены из контроллеров, чтобы избежать дублирования и конфликтов partial-типов.
/// </summary>

public record AddContactRequest(string UsernameOrEmail);

public record AddContactByIdRequest(string UserId);

public record UpdateContactStatusRequest(string Status);
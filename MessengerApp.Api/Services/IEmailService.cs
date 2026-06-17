namespace MessengerApp.Api.Services;

public interface IEmailService
{
    Task SendConfirmationCodeAsync(string email, string code);
}
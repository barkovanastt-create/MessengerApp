namespace MessengerApp.Api.Services;

public class DebugEmailService : IEmailService
{
    private readonly ILogger<DebugEmailService> _logger;

    public DebugEmailService(ILogger<DebugEmailService> logger)
    {
        _logger = logger;
    }

    public Task SendConfirmationCodeAsync(string email, string code)
    {
        _logger.LogInformation($"🔐 Код подтверждения для {email}: {code}");
        Console.WriteLine($"🔐 Код подтверждения для {email}: {code}");
        return Task.CompletedTask;
    }
}
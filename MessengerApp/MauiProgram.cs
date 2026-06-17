using Microsoft.Extensions.Logging;
using MessengerApp.Services;

namespace MessengerApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("bootstrap-icons.woff2", "BootstrapIcons");
            });

        builder.Services.AddMauiBlazorWebView();

        // ✅ HTTP клиент с игнорированием SSL
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (msg, cert, chain, errors) => true,
            AllowAutoRedirect = true,
            AutomaticDecompression = System.Net.DecompressionMethods.All
        };

        builder.Services.AddScoped(sp => new HttpClient(handler)
        {
            BaseAddress = new Uri("https://localhost:7081/"),
            Timeout = TimeSpan.FromSeconds(60)
        });

        // ✅ Регистрируем сервисы
        builder.Services.AddScoped<ApiService>();
        builder.Services.AddScoped<PermissionService>(); // ← ДОБАВЛЕНО

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
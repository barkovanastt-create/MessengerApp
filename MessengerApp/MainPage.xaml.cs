#if WINDOWS
using Microsoft.Web.WebView2.Core;
#endif

namespace MessengerApp;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();

#if WINDOWS
        // Этот код выполнится ТОЛЬКО при запуске на Windows
        blazorWebView.BlazorWebViewInitialized += (sender, args) =>
        {
            var webView = args.WebView;
            
            webView.CoreWebView2.PermissionRequested += (s, e) =>
            {
                // Автоматически разрешаем микрофон и камеру для этого приложения
                if (e.PermissionKind == CoreWebView2PermissionKind.Microphone || 
                    e.PermissionKind == CoreWebView2PermissionKind.Camera)
                {
                    e.State = CoreWebView2PermissionState.Allow;
                    e.Handled = true;
                }
            };
        };
#endif
    }
}
using Microsoft.Extensions.Logging;
using NammaKalugumalai.Mobile.Services;
using NammaKalugumalai.Mobile.ViewModels;

namespace NammaKalugumalai.Mobile;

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
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
        };

        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(PostApiService.ApiBaseUrl),
            Timeout = TimeSpan.FromSeconds(5)
        };

        builder.Services.AddSingleton(httpClient);
        builder.Services.AddSingleton<PostApiService>();
        builder.Services.AddSingleton<FeedViewModel>();
        builder.Services.AddSingleton<MainPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}

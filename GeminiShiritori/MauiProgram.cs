using Microsoft.Maui.Hosting;
using Microsoft.Extensions.Logging;

namespace GeminiShiritori;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts => { });

#if DEBUG
        //builder.Logging.AddDebug();
#endif
        builder.Services.AddSingleton<ViewModels.MainViewModel>();
        builder.Services.AddSingleton<MainPage>();
        return builder.Build();
    }
}

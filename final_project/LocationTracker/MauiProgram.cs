using LocationTracker.Services;
using LocationTracker.ViewModels;
using LocationTracker.Views;
using Microsoft.Maui.Controls.Compatibility.Hosting;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Hosting;

namespace LocationTracker;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiMaps()
            .UseMauiCompatibility()
            .ConfigureFonts(fonts =>
            {
                // Add custom fonts here if desired.
            });

        builder.Services.AddSingleton<ILocationRepository, SqliteLocationRepository>();
        builder.Services.AddSingleton<LocationTrackingService>();
        builder.Services.AddSingleton<MainViewModel>();
        builder.Services.AddSingleton<MainPage>();

        return builder.Build();
    }
}

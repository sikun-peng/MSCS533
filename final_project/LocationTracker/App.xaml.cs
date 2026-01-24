using LocationTracker.Views;
using Microsoft.Extensions.DependencyInjection;

namespace LocationTracker;

public partial class App : Application
{
    private readonly IServiceProvider _services;

    public App(IServiceProvider services)
    {
        _services = services;
        InitializeComponent();
        // Resolve pages after resources are loaded so StaticResource lookups succeed.
        var root = _services.GetRequiredService<MainPage>();
        MainPage = new NavigationPage(root);
    }
}

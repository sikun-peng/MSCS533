using System.Collections.Specialized;
using System.Linq;
using LocationTracker.Models;
using LocationTracker.Services;
using LocationTracker.ViewModels;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Maps;
using Microsoft.Maui.Graphics;

namespace LocationTracker.Views;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _viewModel;

    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        _viewModel.Points.CollectionChanged += OnPointsChanged;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            // Ensure we have location permission before the Map tries to show the user dot.
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            }

            if (status != PermissionStatus.Granted)
            {
                await DisplayAlert("Permission needed",
                    "Location permission is required to show your position on the map.",
                    "OK");
                return;
            }

            await _viewModel.InitializeAsync();
            RenderMap();
        }
        catch (Exception ex)
        {
            // Surface any startup error instead of crashing.
            await DisplayAlert("Startup error", ex.Message, "OK");
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    private void OnPointsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RenderMap();
    }

    private void RenderMap()
    {
        var points = _viewModel.Points.ToList();
        MainMap.MapElements.Clear();

        // Draw route polyline for visual context.
        if (points.Count > 1)
        {
            var polyline = new Polyline
            {
                StrokeColor = Colors.DeepSkyBlue,
                StrokeWidth = 6,
            };

            foreach (var p in points)
            {
                polyline.Geopath.Add(new Location(p.Latitude, p.Longitude));
            }
            MainMap.MapElements.Add(polyline);
        }

        // Heat circles
        foreach (var element in HeatMapHelper.BuildHeatLayer(points))
        {
            MainMap.MapElements.Add(element);
        }

        if (points.Count > 0)
        {
            var last = points[^1];
            var span = Microsoft.Maui.Maps.MapSpan.FromCenterAndRadius(
                new Location(last.Latitude, last.Longitude),
                Microsoft.Maui.Maps.Distance.FromKilometers(0.8));
            MainMap.MoveToRegion(span);
        }
    }

    private async void OnStartClicked(object sender, EventArgs e)
    {
        System.Diagnostics.Debug.WriteLine("Start button clicked (code-behind)");
        if (_viewModel.StartCommand.CanExecute(null))
            await _viewModel.StartCommand.ExecuteAsync(null);
    }

    private async void OnStopClicked(object sender, EventArgs e)
    {
        System.Diagnostics.Debug.WriteLine("Stop button clicked (code-behind)");
        if (_viewModel.StopCommand.CanExecute(null))
            await _viewModel.StopCommand.ExecuteAsync(null);
    }

    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        System.Diagnostics.Debug.WriteLine("Refresh button clicked (code-behind)");
        if (_viewModel.RefreshCommand.CanExecute(null))
            await _viewModel.RefreshCommand.ExecuteAsync(null);
    }

    private async void OnDemoClicked(object sender, EventArgs e)
    {
        System.Diagnostics.Debug.WriteLine("Demo button clicked (code-behind)");
        if (_viewModel.SeedCommand.CanExecute(null))
            await _viewModel.SeedCommand.ExecuteAsync(null);
    }

    private async void OnClearClicked(object sender, EventArgs e)
    {
        System.Diagnostics.Debug.WriteLine("Clear button clicked (code-behind)");
        if (_viewModel.ClearCommand.CanExecute(null))
            await _viewModel.ClearCommand.ExecuteAsync(null);
    }
}

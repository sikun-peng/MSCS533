using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocationTracker.Models;
using LocationTracker.Services;

namespace LocationTracker.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly ILocationRepository _repository;
    private readonly LocationTrackingService _trackingService;

    public ObservableCollection<LocationPoint> Points { get; } = new();

    [ObservableProperty]
    private bool _isTracking;

    [ObservableProperty]
    private string _status = "Idle";

    [ObservableProperty]
    private double _totalDistanceKm;

    public IAsyncRelayCommand StartCommand { get; }
    public IAsyncRelayCommand StopCommand { get; }
    public IAsyncRelayCommand ClearCommand { get; }
    public IAsyncRelayCommand RefreshCommand { get; }
    public IAsyncRelayCommand SeedCommand { get; }

    public MainViewModel(ILocationRepository repository, LocationTrackingService trackingService)
    {
        _repository = repository;
        _trackingService = trackingService;

        StartCommand = new AsyncRelayCommand(StartAsync);
        StopCommand = new AsyncRelayCommand(StopAsync);
        ClearCommand = new AsyncRelayCommand(ClearAsync);
        RefreshCommand = new AsyncRelayCommand(LoadHistoryAsync);
        SeedCommand = new AsyncRelayCommand(SeedAsync);

        _trackingService.LocationRecorded += OnLocationRecorded;
    }

    public async Task InitializeAsync()
    {
        await LoadHistoryAsync().ConfigureAwait(false);
    }

    private async Task StartAsync()
    {
        if (IsTracking)
            return;
        Status = "Tracking…";
        System.Diagnostics.Debug.WriteLine("Start tapped");
        try
        {
            await _trackingService.StartAsync().ConfigureAwait(false);
            IsTracking = true;
        }
        catch (PermissionException)
        {
            Status = "Location permission denied";
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                var page = Application.Current?.MainPage;
                if (page != null)
                {
                    await page.DisplayAlert(
                        "Permission needed",
                        "Allow location access to start tracking.",
                        "OK");
                }
            });
        }
        catch (Exception ex)
        {
            Status = "Error starting";
            System.Diagnostics.Debug.WriteLine(ex);
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                var page = Application.Current?.MainPage;
                if (page != null)
                {
                    await page.DisplayAlert(
                        "Error starting",
                        ex.Message,
                        "OK");
                }
            });
        }
    }

    private async Task StopAsync()
    {
        if (!IsTracking)
            return;
        System.Diagnostics.Debug.WriteLine("Stop tapped");
        await _trackingService.StopAsync().ConfigureAwait(false);
        Status = "Paused";
        IsTracking = false;
    }

    private async Task ClearAsync()
    {
        System.Diagnostics.Debug.WriteLine("Clear tapped");
        await _trackingService.StopAsync().ConfigureAwait(false);
        await _repository.DeleteAllAsync().ConfigureAwait(false);
        MainThread.BeginInvokeOnMainThread(() =>
        {
            Points.Clear();
            TotalDistanceKm = 0;
            Status = "Cleared";
            IsTracking = false;
        });
    }

    private async Task LoadHistoryAsync()
    {
        System.Diagnostics.Debug.WriteLine("Refresh tapped");
        var points = await _repository.GetAllAsync().ConfigureAwait(false);
        MainThread.BeginInvokeOnMainThread(() =>
        {
            Points.Clear();
            foreach (var point in points)
            {
                Points.Add(point);
            }
            TotalDistanceKm = ComputeDistanceKm(points);
            Status = Points.Count > 0 ? "History loaded" : "No history";
        });
    }

    private void OnLocationRecorded(LocationPoint point)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            Points.Add(point);
            TotalDistanceKm = ComputeDistanceKm(Points);
            Status = $"Points: {Points.Count}";
        });
    }

    private async Task SeedAsync()
    {
        System.Diagnostics.Debug.WriteLine("Demo tapped");
        // Generate demo data around Maui for simulator testing.
        var random = new Random();
        const double baseLat = 20.88;   // Maui center-ish
        const double baseLon = -156.45;
        var now = DateTimeOffset.UtcNow;

        var batch = new List<LocationPoint>();
        for (int i = 0; i < 20; i++)
        {
            var lat = baseLat + (random.NextDouble() - 0.5) * 0.08; // ~8–9 km spread
            var lon = baseLon + (random.NextDouble() - 0.5) * 0.08;
            batch.Add(new LocationPoint
            {
                Latitude = lat,
                Longitude = lon,
                Accuracy = 5,
                Timestamp = now.AddSeconds(-i * 10)
            });
        }

        foreach (var p in batch)
            await _repository.SaveAsync(p).ConfigureAwait(false);

        await LoadHistoryAsync().ConfigureAwait(false);
        Status = "Demo data added";
    }

    private static double ComputeDistanceKm(IReadOnlyList<LocationPoint> points)
    {
        if (points.Count < 2)
            return 0;

        double distance = 0;
        for (var i = 1; i < points.Count; i++)
        {
            distance += HaversineDistanceKm(points[i - 1], points[i]);
        }
        return Math.Round(distance, 3);
    }

    private static double HaversineDistanceKm(LocationPoint a, LocationPoint b)
    {
        const double R = 6371;
        double dLat = DegreesToRadians(b.Latitude - a.Latitude);
        double dLon = DegreesToRadians(b.Longitude - a.Longitude);
        double lat1 = DegreesToRadians(a.Latitude);
        double lat2 = DegreesToRadians(b.Latitude);

        double h = Math.Pow(Math.Sin(dLat / 2), 2) +
                   Math.Pow(Math.Sin(dLon / 2), 2) * Math.Cos(lat1) * Math.Cos(lat2);
        double c = 2 * Math.Asin(Math.Min(1, Math.Sqrt(h)));
        return R * c;
    }

    private static double DegreesToRadians(double degrees) => degrees * (Math.PI / 180);
}

using System.Threading;
using LocationTracker.Models;
using Microsoft.Maui.Devices.Sensors;

namespace LocationTracker.Services;

public class LocationTrackingService : IAsyncDisposable
{
    private readonly ILocationRepository _repository;
    private CancellationTokenSource? _cts;
    private Task? _loopTask;

    public event Action<LocationPoint>? LocationRecorded;

    public bool IsRunning => _cts is { IsCancellationRequested: false };

    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(5);

    public LocationTrackingService(ILocationRepository repository)
    {
        _repository = repository;
    }

    public async Task StartAsync()
    {
        if (IsRunning)
            return;

        var status = await EnsurePermissionAsync().ConfigureAwait(false);
        if (status != PermissionStatus.Granted)
            throw new PermissionException("Location permission denied.");

        _cts = new CancellationTokenSource();
        _loopTask = Task.Run(() => RunLoopAsync(_cts.Token));
    }

    public async Task StopAsync()
    {
        if (_cts is null)
            return;

        _cts.Cancel();
        if (_loopTask is not null)
            await _loopTask.ConfigureAwait(false);
        _cts.Dispose();
        _cts = null;
    }

    public async Task CaptureOnceAsync()
    {
        await CaptureAsync(CancellationToken.None).ConfigureAwait(false);
    }

    private async Task RunLoopAsync(CancellationToken token)
    {
        var timer = new PeriodicTimer(Interval);
        try
        {
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                await CaptureAsync(token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // Swallow cancellation.
        }
        finally
        {
            timer.Dispose();
        }
    }

    private async Task CaptureAsync(CancellationToken token)
    {
        var request = new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(10));
        var location = await Geolocation.GetLocationAsync(request, token).ConfigureAwait(false);
        if (location is null)
            return;

        var point = new LocationPoint
        {
            Latitude = location.Latitude,
            Longitude = location.Longitude,
            Accuracy = location.Accuracy ?? 0,
            Timestamp = location.Timestamp
        };

        await _repository.SaveAsync(point).ConfigureAwait(false);
        LocationRecorded?.Invoke(point);
    }

    private static async Task<PermissionStatus> EnsurePermissionAsync()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>().ConfigureAwait(false);
        if (status == PermissionStatus.Granted)
            return status;

        return await Permissions.RequestAsync<Permissions.LocationWhenInUse>().ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync().ConfigureAwait(false);
    }
}

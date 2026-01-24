using LocationTracker.Models;

namespace LocationTracker.Services;

public interface ILocationRepository
{
    Task InitializeAsync();
    Task SaveAsync(LocationPoint point);
    Task<IReadOnlyList<LocationPoint>> GetAllAsync();
    Task DeleteAllAsync();
}

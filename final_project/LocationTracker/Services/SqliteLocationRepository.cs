using LocationTracker.Models;
using SQLite;
using SQLitePCL;

namespace LocationTracker.Services;

public class SqliteLocationRepository : ILocationRepository
{
    private readonly Lazy<SQLiteAsyncConnection> _lazyConnection;
    private bool _initialized;

    public SqliteLocationRepository()
    {
        // Ensure SQLite native bits are wired up on iOS/Android.
        Batteries_V2.Init();
        _lazyConnection = new Lazy<SQLiteAsyncConnection>(CreateConnection);
    }

    public async Task InitializeAsync()
    {
        if (_initialized)
            return;

        await _lazyConnection.Value.CreateTableAsync<LocationPoint>().ConfigureAwait(false);
        _initialized = true;
    }

    public async Task SaveAsync(LocationPoint point)
    {
        await InitializeAsync().ConfigureAwait(false);
        await _lazyConnection.Value.InsertAsync(point).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<LocationPoint>> GetAllAsync()
    {
        await InitializeAsync().ConfigureAwait(false);
        var items = await _lazyConnection.Value.Table<LocationPoint>()
            .OrderBy(x => x.Timestamp)
            .ToListAsync()
            .ConfigureAwait(false);

        return items;
    }

    public async Task DeleteAllAsync()
    {
        await InitializeAsync().ConfigureAwait(false);
        await _lazyConnection.Value.DeleteAllAsync<LocationPoint>().ConfigureAwait(false);
    }

    private SQLiteAsyncConnection CreateConnection()
    {
        var databasePath = Path.Combine(FileSystem.AppDataDirectory, "locations.db3");
        return new SQLiteAsyncConnection(databasePath);
    }
}

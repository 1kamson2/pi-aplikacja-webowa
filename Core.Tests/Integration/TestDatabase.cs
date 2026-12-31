using Core.Database;
using Core.Utility;
using Microsoft.Data.Sqlite;

namespace Tests;

public class TestDatabase : IDisposable
{
    private readonly string _previous = ApplicationPaths.ApplicationDatabasePath;
    protected string Filename { get; } = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");

    public TestDatabase()
    {
        ApplicationPaths.ApplicationDatabasePath = Filename;
        new AppRepository();
    }

    public void Dispose()
    {
        using var connection = new SqliteConnection(AppRepository.ConnString);
        SqliteConnection.ClearPool(connection);
        ApplicationPaths.ApplicationDatabasePath = _previous;
        File.Delete(Filename);
    }
}

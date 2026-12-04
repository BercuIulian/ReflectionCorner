using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ReflectionCorner.Infrastructure.Data;

namespace ReflectionCorner.Tests.TestSupport;

/// <summary>
/// In-memory SQLite database shared by every context created from this factory.
/// The connection stays open for the lifetime of the factory, so data survives
/// between contexts exactly like a real database would.
/// </summary>
public sealed class SqliteDbContextFactory : IDbContextFactory<ApplicationDbContext>, IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<ApplicationDbContext> _options;

    public SqliteDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = new ApplicationDbContext(_options);
        context.Database.EnsureCreated();
    }

    public ApplicationDbContext CreateDbContext() => new(_options);

    public void Dispose() => _connection.Dispose();
}

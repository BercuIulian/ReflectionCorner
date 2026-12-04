[← Configuration](configuration.md) · [Back to README](../README.md)

# Testing

## Running the Tests

```bash
dotnet test ReflectionCorner.sln
```

The suite needs no PostgreSQL instance. Each test class uses its own in-memory SQLite database.

## What Is Covered

| Test class | Focus |
|------------|-------|
| `Accounts/AccountServiceTests` | Registration messages and check order, hashed and legacy logins, profile updates, account deletion |
| `ReviewTypes/ReviewTypeServiceTests` | Duplicate names, ownership, "in use" protection, isolation after a failed operation |
| `Reviews/ReviewServiceTests` | Validation per review type, episode title/number, ownership, TV show deletion, Latest feed filters and sorts |
| `Search/SearchServiceTests` | Visibility rules, case-insensitive matching, review-type matching rules |
| `Infrastructure/CurrentUserTests` | Claim parsing in `ICurrentUser` |

## Test Helpers

| Helper | Purpose |
|--------|---------|
| `TestSupport/SqliteDbContextFactory` | `IDbContextFactory<ApplicationDbContext>` over one open in-memory SQLite connection; schema created with `EnsureCreated()` |
| `TestSupport/TestData` | Seed users, reviews and review types with sensible defaults |
| `TestSupport/TestCurrentUser` | Settable `ICurrentUser` |

Service implementations are `internal`; the web project exposes them to the test assembly with `InternalsVisibleTo`.

## Writing a New Test

```csharp
public sealed class MyServiceTests : IDisposable
{
    private readonly SqliteDbContextFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Example()
    {
        using (var db = _factory.CreateDbContext())
            TestData.AddUser(db, "alice");

        var service = new ReviewTypeService(_factory, NullLogger<ReviewTypeService>.Instance);
        // act + assert through the service, then verify with a fresh context
    }
}
```

SQLite differs from PostgreSQL in some SQL details. Migrations (including the PostgreSQL backfill SQL) are not exercised by these tests. Verify them with `dotnet ef database update` against a local database.

## See Also

- [Architecture](architecture.md) — the services under test
- [Getting Started](getting-started.md) — local database for migration checks

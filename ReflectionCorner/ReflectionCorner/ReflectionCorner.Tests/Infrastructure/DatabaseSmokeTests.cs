using Microsoft.EntityFrameworkCore;
using ReflectionCorner.Tests.TestSupport;

namespace ReflectionCorner.Tests.Infrastructure;

public class DatabaseSmokeTests
{
    [Fact]
    public async Task Users_CanBeInsertedAndReadBack_FromSeparateContexts()
    {
        using var factory = new SqliteDbContextFactory();

        using (var db = factory.CreateDbContext())
        {
            TestData.AddUser(db, "alice");
        }

        await using var readDb = factory.CreateDbContext();
        var user = await readDb.Users.SingleAsync();
        Assert.Equal("alice", user.Username);
        Assert.True(user.IsPublic);
    }
}

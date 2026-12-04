using ReflectionCorner.Modules.Reviews.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ReflectionCorner.Modules.Accounts.Models;
using ReflectionCorner.Modules.Accounts.Services;
using ReflectionCorner.Models;
using ReflectionCorner.Tests.TestSupport;

namespace ReflectionCorner.Tests.Accounts;

public sealed class AccountServiceTests : IDisposable
{
    private readonly SqliteDbContextFactory _factory = new();
    private readonly AccountService _service;

    public AccountServiceTests()
    {
        _service = new AccountService(_factory, new PasswordHasher<User>(), NullLogger<AccountService>.Instance);
    }

    public void Dispose() => _factory.Dispose();

    private static RegisterRequest Request(string username = "alice", string email = "alice@example.com", string password = "secret123") =>
        new() { Username = username, Email = email, Password = password, ConfirmPassword = password };

    [Fact]
    public async Task Register_StoresHashedPassword()
    {
        var result = await _service.RegisterAsync(Request());

        Assert.True(result.Succeeded);
        await using var db = _factory.CreateDbContext();
        var user = await db.Users.SingleAsync();
        Assert.NotEqual("secret123", user.Password);
        Assert.True(AccountService.IsHashed(user.Password));
        Assert.True(user.IsPublic);
    }

    [Fact]
    public async Task Register_DuplicateUsername_ReturnsUsernameMessage_BeforeEmailCheck()
    {
        await _service.RegisterAsync(Request());

        // Same username AND same email: the username message wins (original check order).
        var result = await _service.RegisterAsync(Request());

        Assert.False(result.Succeeded);
        Assert.Equal(AccountService.UsernameTaken, result.Error);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsEmailMessage()
    {
        await _service.RegisterAsync(Request());

        var result = await _service.RegisterAsync(Request(username: "bob"));

        Assert.False(result.Succeeded);
        Assert.Equal(AccountService.EmailTaken, result.Error);
    }

    [Fact]
    public async Task Login_WithHashedPassword_Succeeds()
    {
        await _service.RegisterAsync(Request());

        var user = await _service.ValidateCredentialsAsync("alice", "secret123");

        Assert.NotNull(user);
        Assert.Equal("alice", user!.Username);
    }

    [Fact]
    public async Task Login_WithLegacyPlainTextPassword_SucceedsAndRehashes()
    {
        using (var db = _factory.CreateDbContext())
            TestData.AddUser(db, "legacy", password: "plain-pass");

        var user = await _service.ValidateCredentialsAsync("legacy", "plain-pass");

        Assert.NotNull(user);
        await using var check = _factory.CreateDbContext();
        var stored = await check.Users.SingleAsync();
        Assert.True(AccountService.IsHashed(stored.Password));
        // Still works after migration to a hash.
        Assert.NotNull(await _service.ValidateCredentialsAsync("legacy", "plain-pass"));
    }

    [Theory]
    [InlineData("alice", "wrong-password")]
    [InlineData("Alice", "secret123")] // username match is case-sensitive, as before
    [InlineData("nobody", "secret123")]
    public async Task Login_WithBadCredentials_ReturnsNull(string username, string password)
    {
        await _service.RegisterAsync(Request());

        Assert.Null(await _service.ValidateCredentialsAsync(username, password));
    }

    [Fact]
    public async Task UpdateProfile_ChangesOnlyAllowedFields_AndStoresEmptyAsNull()
    {
        await _service.RegisterAsync(Request());
        await using var db = _factory.CreateDbContext();
        var userId = (await db.Users.SingleAsync()).Id;

        var result = await _service.UpdateProfileAsync(userId, new UpdateProfileRequest
        {
            FirstName = "Alice",
            LastName = "  ",
            Contact = "",
            IsPublic = false
        });

        Assert.True(result.Succeeded);
        var profile = await _service.GetProfileAsync(userId);
        Assert.Equal("Alice", profile!.FirstName);
        Assert.Null(profile.LastName);
        Assert.Null(profile.Contact);
        Assert.False(profile.IsPublic);
        Assert.Equal("alice", profile.Username);
        Assert.Equal("alice@example.com", profile.Email);
    }

    [Fact]
    public async Task DeleteAccount_WithWrongPassword_IsRejected()
    {
        await _service.RegisterAsync(Request());
        await using var db = _factory.CreateDbContext();
        var userId = (await db.Users.SingleAsync()).Id;

        var result = await _service.DeleteAccountAsync(userId, "wrong");

        Assert.False(result.Succeeded);
        Assert.Equal(AccountService.IncorrectPassword, result.Error);
        Assert.Equal(1, await db.Users.CountAsync());
    }

    [Fact]
    public async Task DeleteAccount_RemovesReviewsTypesAndUser_AndDetachesOtherUsersEpisodes()
    {
        await _service.RegisterAsync(Request());
        int aliceId, bobId, otherEpisodeId;
        using (var db = _factory.CreateDbContext())
        {
            aliceId = (await db.Users.SingleAsync()).Id;
            var bob = TestData.AddUser(db, "bob");
            bobId = bob.Id;

            var type = TestData.AddReviewType(db, aliceId, "Books");
            TestData.AddReview(db, aliceId, "My book", ReviewType.Custom, customReviewTypeId: type.Id);
            var show = TestData.AddReview(db, aliceId, "Alice's show", ReviewType.TVShow, rating: null, content: null);
            TestData.AddReview(db, aliceId, "Episode 1: Pilot", ReviewType.Episode, parentId: show.Id);
            otherEpisodeId = TestData.AddReview(db, bobId, "Episode 2: Bob", ReviewType.Episode, parentId: show.Id).Id;
        }

        var result = await _service.DeleteAccountAsync(aliceId, "secret123");

        Assert.True(result.Succeeded);
        await using var check = _factory.CreateDbContext();
        Assert.False(await check.Users.AnyAsync(u => u.Id == aliceId));
        Assert.False(await check.Reviews.AnyAsync(r => r.UserId == aliceId));
        Assert.False(await check.CustomReviewTypes.AnyAsync(t => t.UserId == aliceId));
        var bobsEpisode = await check.Reviews.SingleAsync(r => r.Id == otherEpisodeId);
        Assert.Null(bobsEpisode.ParentId);
    }
}

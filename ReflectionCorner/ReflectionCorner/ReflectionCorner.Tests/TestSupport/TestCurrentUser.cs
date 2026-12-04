using ReflectionCorner.Infrastructure.Auth;

namespace ReflectionCorner.Tests.TestSupport;

/// <summary>Settable <see cref="ICurrentUser"/> for service tests.</summary>
public sealed class TestCurrentUser(int? userId = null, string? username = null) : ICurrentUser
{
    public int? UserId { get; set; } = userId;
    public string? Username { get; set; } = username;

    public Task<int?> GetUserIdAsync() => Task.FromResult(UserId);

    public Task<int> GetRequiredUserIdAsync() =>
        UserId is int id ? Task.FromResult(id) : throw new UnauthorizedAccessException();

    public Task<string?> GetUsernameAsync() => Task.FromResult(Username);
}

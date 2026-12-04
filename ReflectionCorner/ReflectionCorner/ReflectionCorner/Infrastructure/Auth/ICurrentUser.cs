namespace ReflectionCorner.Infrastructure.Auth;

/// <summary>
/// The signed-in user of the current circuit/request. The only place that reads
/// identity claims; pages and services ask this instead of parsing claims themselves.
/// </summary>
public interface ICurrentUser
{
    /// <summary>The user's id, or <c>null</c> when anonymous or the claim is malformed.</summary>
    Task<int?> GetUserIdAsync();

    /// <summary>The user's id; throws <see cref="UnauthorizedAccessException"/> when anonymous.</summary>
    Task<int> GetRequiredUserIdAsync();

    /// <summary>The user's username (Name claim), or <c>null</c> when anonymous.</summary>
    Task<string?> GetUsernameAsync();
}

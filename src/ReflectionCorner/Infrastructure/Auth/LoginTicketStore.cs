using System.Security.Cryptography;
using Microsoft.Extensions.Caching.Memory;

namespace ReflectionCorner.Infrastructure.Auth;

/// <summary>
/// Bridges the Blazor login form (which runs over the SignalR circuit and cannot set
/// cookies) and the HTTP endpoint that signs the user in. A ticket is random,
/// single-use and expires after a minute.
/// </summary>
public sealed class LoginTicketStore(IMemoryCache cache, ILogger<LoginTicketStore> logger)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(60);

    public string Issue(int userId)
    {
        var ticket = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
        cache.Set(CacheKey(ticket), userId, Lifetime);
        logger.LogDebug("[LoginTicketStore.Issue] Ticket issued for user {UserId}", userId);
        return ticket;
    }

    public int? Redeem(string? ticket)
    {
        if (string.IsNullOrWhiteSpace(ticket))
            return null;

        var key = CacheKey(ticket);
        if (!cache.TryGetValue(key, out int userId))
            return null;

        cache.Remove(key);
        return userId;
    }

    private static string CacheKey(string ticket) => $"login-ticket:{ticket}";
}

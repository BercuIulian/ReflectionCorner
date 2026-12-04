using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace ReflectionCorner.Infrastructure.Auth;

internal sealed class CurrentUser(AuthenticationStateProvider authenticationStateProvider, ILogger<CurrentUser> logger)
    : ICurrentUser
{
    public async Task<int?> GetUserIdAsync()
    {
        var principal = await GetPrincipalAsync();
        if (principal is null)
            return null;

        var rawId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (int.TryParse(rawId, out var userId))
            return userId;

        logger.LogWarning("[CurrentUser.GetUserIdAsync] Malformed NameIdentifier claim");
        return null;
    }

    public async Task<int> GetRequiredUserIdAsync()
    {
        return await GetUserIdAsync()
            ?? throw new UnauthorizedAccessException("No authenticated user in the current context.");
    }

    public async Task<string?> GetUsernameAsync()
    {
        var principal = await GetPrincipalAsync();
        return principal?.Identity?.Name;
    }

    private async Task<ClaimsPrincipal?> GetPrincipalAsync()
    {
        var state = await authenticationStateProvider.GetAuthenticationStateAsync();
        return state.User.Identity?.IsAuthenticated == true ? state.User : null;
    }
}

using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Logging.Abstractions;
using ReflectionCorner.Infrastructure.Auth;

namespace ReflectionCorner.Tests.Infrastructure;

public class CurrentUserTests
{
    private sealed class FixedAuthStateProvider(ClaimsPrincipal principal) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(principal));
    }

    private static CurrentUser Create(ClaimsPrincipal principal) =>
        new(new FixedAuthStateProvider(principal), NullLogger<CurrentUser>.Instance);

    private static ClaimsPrincipal Authenticated(string id, string name = "alice") =>
        new(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Name, name)],
            authenticationType: "test"));

    [Fact]
    public async Task Anonymous_ReturnsNull()
    {
        var currentUser = Create(new ClaimsPrincipal(new ClaimsIdentity()));

        Assert.Null(await currentUser.GetUserIdAsync());
        Assert.Null(await currentUser.GetUsernameAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(currentUser.GetRequiredUserIdAsync);
    }

    [Fact]
    public async Task ValidClaim_ReturnsIdAndUsername()
    {
        var currentUser = Create(Authenticated("42", "bob"));

        Assert.Equal(42, await currentUser.GetUserIdAsync());
        Assert.Equal(42, await currentUser.GetRequiredUserIdAsync());
        Assert.Equal("bob", await currentUser.GetUsernameAsync());
    }

    [Fact]
    public async Task MalformedClaim_ReturnsNull()
    {
        var currentUser = Create(Authenticated("not-a-number"));

        Assert.Null(await currentUser.GetUserIdAsync());
    }
}

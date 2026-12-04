using ReflectionCorner.Modules.Accounts;

namespace ReflectionCorner.Tests.Accounts;

public class AuthEndpointsTests
{
    [Fact]
    public void SignIn_IssuesPersistentCookie()
    {
        // Without IsPersistent the browser drops the cookie on close, ignoring the 14-day lifetime.
        Assert.True(AuthEndpoints.CreateSignInProperties().IsPersistent);
    }
}

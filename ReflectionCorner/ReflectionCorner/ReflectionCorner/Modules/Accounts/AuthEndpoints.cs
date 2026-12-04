using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using ReflectionCorner.Infrastructure.Auth;
using ReflectionCorner.Modules.Accounts.Services;

namespace ReflectionCorner.Modules.Accounts;

/// <summary>
/// HTTP endpoints that set or clear the authentication cookie. They live in the Accounts module
/// because they need IAccountService; Infrastructure/Auth only provides the ticket store and ICurrentUser.
/// </summary>
public static class AuthEndpoints
{
    public const string CompleteLoginPath = "/account/complete-login";
    public const string LogoutPath = "/account/logout";
    public const string LogoutAfterDeletePath = "/account/logout-after-delete";

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(CompleteLoginPath, CompleteLoginAsync);
        endpoints.MapPost(LogoutPath, LogoutAsync);
        endpoints.MapGet(LogoutAfterDeletePath, LogoutAfterDeleteAsync);
        return endpoints;
    }

    private static async Task<IResult> CompleteLoginAsync(
        string? ticket,
        HttpContext http,
        LoginTicketStore tickets,
        IAccountService accounts,
        ILoggerFactory loggerFactory)
    {
        var logger = loggerFactory.CreateLogger(typeof(AuthEndpoints));

        var userId = tickets.Redeem(ticket);
        var user = userId is int id ? await accounts.GetUserSummaryAsync(id) : null;
        if (user is null)
        {
            logger.LogWarning("[AuthEndpoints.CompleteLogin] Invalid or expired login ticket");
            return Results.Redirect("/login");
        }

        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
            ],
            CookieAuthenticationDefaults.AuthenticationScheme);

        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), CreateSignInProperties());
        logger.LogInformation("[AuthEndpoints.CompleteLogin] User {UserId} signed in", user.Id);

        // The Home page shows the "Logged in successfully!" snackbar when this flag is present.
        return Results.Redirect("/home?loggedIn=true");
    }

    /// <summary>Persistent cookie: the session survives a browser restart until the cookie's ExpireTimeSpan.</summary>
    internal static AuthenticationProperties CreateSignInProperties() => new() { IsPersistent = true };

    private static async Task<IResult> LogoutAsync(HttpContext http, ILoggerFactory loggerFactory)
    {
        var userId = http.User.FindFirstValue(ClaimTypes.NameIdentifier);
        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        loggerFactory.CreateLogger(typeof(AuthEndpoints))
            .LogInformation("[AuthEndpoints.Logout] User {UserId} signed out", userId);
        return Results.Redirect("/");
    }

    /// <summary>
    /// Clears the cookie after account deletion. Only signs out when the account in the
    /// cookie no longer exists, so a forged link cannot log out an active user.
    /// </summary>
    private static async Task<IResult> LogoutAfterDeleteAsync(
        HttpContext http,
        IAccountService accounts,
        ILoggerFactory loggerFactory)
    {
        var logger = loggerFactory.CreateLogger(typeof(AuthEndpoints));
        if (int.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            && await accounts.GetUserSummaryAsync(userId) is not null)
        {
            logger.LogWarning("[AuthEndpoints.LogoutAfterDelete] Refused: user {UserId} still exists", userId);
            return Results.Redirect("/profile");
        }

        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        logger.LogInformation("[AuthEndpoints.LogoutAfterDelete] Signed out deleted user {UserId}", userId);
        return Results.Redirect("/");
    }
}

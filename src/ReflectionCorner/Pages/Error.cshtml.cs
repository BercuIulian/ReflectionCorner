using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ReflectionCorner.Pages;

/// <summary>Target of UseExceptionHandler("/Error") in Program.cs (non-Development environments).</summary>
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class ErrorModel(ILogger<ErrorModel> logger) : PageModel
{
    public string? RequestId { get; private set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

    public bool IsDarkMode { get; private set; }

    public void OnGet()
    {
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        IsDarkMode = Request.Cookies[Shared.Theme.ThemeState.CookieName] == "dark";
        logger.LogWarning("[Error.OnGet] Error page shown for request {RequestId}", RequestId);
    }
}

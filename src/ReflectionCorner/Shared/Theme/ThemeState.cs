using Microsoft.JSInterop;

namespace ReflectionCorner.Shared.Theme;

/// <summary>
/// Light/dark choice for the current circuit. The initial value comes from the "rc-theme" cookie
/// (read in _Host.cshtml) so prerendering already uses the right palette; changes are written back
/// to the cookie through wwwroot/js/theme.js.
/// </summary>
public sealed class ThemeState(IJSRuntime js, ILogger<ThemeState> logger)
{
    public const string CookieName = "rc-theme";

    private bool initialized;

    public bool IsDarkMode { get; private set; }

    public event Action? Changed;

    /// <summary>Sets the starting mode once per circuit; later calls are ignored.</summary>
    public void Initialize(bool isDarkMode)
    {
        if (initialized)
            return;

        IsDarkMode = isDarkMode;
        initialized = true;
    }

    public async Task SetDarkModeAsync(bool isDarkMode)
    {
        if (IsDarkMode == isDarkMode)
            return;

        IsDarkMode = isDarkMode;
        Changed?.Invoke();
        logger.LogInformation("[ThemeState.SetDarkModeAsync] Theme set to {Mode}", isDarkMode ? "dark" : "light");

        try
        {
            await js.InvokeVoidAsync("rcTheme.set", isDarkMode ? "dark" : "light");
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException)
        {
            // The switch still applies to this circuit; only persistence for the next visit is lost.
            logger.LogWarning(ex, "[ThemeState.SetDarkModeAsync] Could not persist theme cookie");
        }
    }
}

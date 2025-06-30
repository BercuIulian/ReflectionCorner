namespace ReflectionCorner.Services
{
    public class ThemeService
    {
        public bool IsDarkTheme {  get; set; }

        public event Action? OnThemeChanged;

        public void ToggleTheme()
        {
            IsDarkTheme = !IsDarkTheme;
            OnThemeChanged?.Invoke();
        }

        public void SetTheme(bool isDark)
        {
            IsDarkTheme = isDark;
            OnThemeChanged?.Invoke();
        }
    }
}

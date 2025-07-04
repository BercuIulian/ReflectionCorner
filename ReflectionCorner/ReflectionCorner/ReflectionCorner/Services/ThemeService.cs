namespace ReflectionCorner.Services
{
    public class ThemeService
    {
        private bool _isDarkTheme;

        public bool IsDarkTheme
        {
            get => _isDarkTheme;
            set
            {
                if (_isDarkTheme == value)
                    return;

                _isDarkTheme = value;
                NotifyThemeChanged();
            }
        }

        public event Action? OnThemeChanged;

        public void ToggleTheme()
        {
            IsDarkTheme = !_isDarkTheme;
        }

        private void NotifyThemeChanged()
        {
            OnThemeChanged?.Invoke();
        }
    }
}

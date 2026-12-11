using MudBlazor;

namespace ReflectionCorner.Shared.Theme;

/// <summary>
/// The "journal" design system: warm paper, ink and the gold accent of the logo.
/// Colors mirror the Figma collections "Theme · Light" and "Theme · Dark";
/// tokens without a MudBlazor palette slot live in wwwroot/css/app.css (.rc-light / .rc-dark).
/// </summary>
public static class AppTheme
{
    private static readonly string[] Serif = ["Fraunces", "Georgia", "Times New Roman", "serif"];
    private static readonly string[] Sans = ["DM Sans", "Segoe UI", "Arial", "sans-serif"];

    public static MudTheme Theme { get; } = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#1C1A17",
            PrimaryContrastText = "#FFFDF8",
            Secondary = "#A8812F",
            SecondaryContrastText = "#FFFDF8",
            Tertiary = "#7A5C1E",
            Background = "#F6F1E7",
            BackgroundGray = "#EFE8DA",
            Surface = "#FFFDF8",
            AppbarBackground = "#F6F1E7",
            AppbarText = "#1C1A17",
            DrawerBackground = "#FFFDF8",
            TextPrimary = "#1C1A17",
            TextSecondary = "#5E574C",
            TextDisabled = "#8C8374",
            ActionDefault = "#5E574C",
            LinesDefault = "#E2D8C6",
            LinesInputs = "#C9BBA2",
            Divider = "#E2D8C6",
            DividerLight = "#EFE8DA",
            TableLines = "#E2D8C6",
            Skeleton = "#EFE8DA",
            Error = "#B3412F",
            Success = "#4F7A4A",
            Warning = "#A8812F",
            Info = "#5E574C",
        },
        PaletteDark = new PaletteDark
        {
            Primary = "#F1EBDD",
            PrimaryContrastText = "#14130F",
            Secondary = "#D4AE62",
            SecondaryContrastText = "#14130F",
            Tertiary = "#E8CB8C",
            Background = "#14130F",
            BackgroundGray = "#26231E",
            Surface = "#1D1B17",
            AppbarBackground = "#14130F",
            AppbarText = "#F1EBDD",
            DrawerBackground = "#1D1B17",
            TextPrimary = "#F1EBDD",
            TextSecondary = "#BDB4A3",
            TextDisabled = "#8A8274",
            ActionDefault = "#BDB4A3",
            LinesDefault = "#34302A",
            LinesInputs = "#4A443A",
            Divider = "#34302A",
            DividerLight = "#26231E",
            TableLines = "#34302A",
            Skeleton = "#26231E",
            Error = "#E0715E",
            Success = "#8DB386",
            Warning = "#D4AE62",
            Info = "#BDB4A3",
        },
        Typography = new Typography
        {
            Default = new DefaultTypography { FontFamily = Sans, FontSize = "15px", LineHeight = "1.55", FontWeight = "400" },
            H1 = new H1Typography { FontFamily = Serif, FontSize = "64px", LineHeight = "1.05", FontWeight = "400", LetterSpacing = "-0.02em" },
            H2 = new H2Typography { FontFamily = Serif, FontSize = "44px", LineHeight = "1.1", FontWeight = "400", LetterSpacing = "-0.015em" },
            H3 = new H3Typography { FontFamily = Serif, FontSize = "32px", LineHeight = "1.2", FontWeight = "600", LetterSpacing = "-0.01em" },
            H4 = new H4Typography { FontFamily = Serif, FontSize = "24px", LineHeight = "1.25", FontWeight = "600", LetterSpacing = "-0.005em" },
            H5 = new H5Typography { FontFamily = Serif, FontSize = "19px", LineHeight = "1.3", FontWeight = "600", LetterSpacing = "0" },
            H6 = new H6Typography { FontFamily = Sans, FontSize = "15px", LineHeight = "1.4", FontWeight = "600", LetterSpacing = "0" },
            Subtitle1 = new Subtitle1Typography { FontFamily = Sans, FontSize = "17px", LineHeight = "1.6", FontWeight = "400" },
            Subtitle2 = new Subtitle2Typography { FontFamily = Sans, FontSize = "14px", LineHeight = "1.3", FontWeight = "500" },
            Body1 = new Body1Typography { FontFamily = Sans, FontSize = "15px", LineHeight = "1.55", FontWeight = "400" },
            Body2 = new Body2Typography { FontFamily = Sans, FontSize = "13px", LineHeight = "1.5", FontWeight = "400" },
            Button = new ButtonTypography { FontFamily = Sans, FontSize = "15px", LineHeight = "1.2", FontWeight = "600", TextTransform = "none", LetterSpacing = "0" },
            Caption = new CaptionTypography { FontFamily = Sans, FontSize = "12px", LineHeight = "1.4", FontWeight = "400" },
            Overline = new OverlineTypography { FontFamily = Sans, FontSize = "11px", LineHeight = "1.2", FontWeight = "600", LetterSpacing = "0.08em", TextTransform = "uppercase" },
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "6px",
            AppbarHeight = "72px",
        },
    };
}

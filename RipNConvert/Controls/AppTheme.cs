using System.Windows.Media;

namespace RipNConvert.Controls;

public enum AppThemeMode
{
    Dark,
    Light,
    HighContrast,
}

/// <summary>
/// Single source of truth for both C# and XAML (x:Static) colors. The brushes are deliberately NOT
/// frozen: WPF re-renders anything using a shared, unfrozen SolidColorBrush when its Color changes,
/// so switching themes just mutates these same brush instances in place - no XAML resource lookup
/// or DynamicResource plumbing needed anywhere else in the app.
/// </summary>
public static class AppTheme
{
    public static readonly SolidColorBrush SidebarBackground = new();
    public static readonly SolidColorBrush ContentBackground = new();
    public static readonly SolidColorBrush CardBackground = new();
    public static readonly SolidColorBrush FieldBackground = new();
    public static readonly SolidColorBrush SubtleBackground = new();

    public static readonly SolidColorBrush Border = new();
    public static readonly SolidColorBrush TextPrimary = new();
    public static readonly SolidColorBrush TextSecondary = new();
    public static readonly SolidColorBrush TextPlaceholder = new();

    public static readonly SolidColorBrush Accent = new();
    public static readonly SolidColorBrush AccentPressed = new();
    public static readonly SolidColorBrush AccentSelectedBg = new();

    /// <summary>Text/icon color for content drawn on top of <see cref="Accent"/> (buttons, selected items).</summary>
    public static readonly SolidColorBrush AccentText = new();

    public static readonly SolidColorBrush ErrorBackground = new();
    public static readonly SolidColorBrush ErrorText = new();

    public static readonly SolidColorBrush ScrollThumb = new();

    public static AppThemeMode CurrentMode { get; private set; } = AppThemeMode.Dark;

    static AppTheme() => Apply(AppThemeMode.Dark);

    public static void Apply(AppThemeMode mode)
    {
        CurrentMode = mode;
        switch (mode)
        {
            case AppThemeMode.Light:
                Set(SidebarBackground, 0xF2, 0xF2, 0xF5);
                Set(ContentBackground, 0xFF, 0xFF, 0xFF);
                Set(CardBackground, 0xF7, 0xF7, 0xF9);
                Set(FieldBackground, 0xEC, 0xEC, 0xF0);
                Set(SubtleBackground, 0xEF, 0xEF, 0xF2);
                Set(Border, 0xDD, 0xDD, 0xE2);
                Set(TextPrimary, 0x16, 0x16, 0x1A);
                Set(TextSecondary, 0x55, 0x55, 0x5E);
                Set(TextPlaceholder, 0x8C, 0x8C, 0x96);
                Set(Accent, 0x2F, 0x6D, 0xD6);
                Set(AccentPressed, 0x25, 0x57, 0xAD);
                Set(AccentSelectedBg, 0xDC, 0xE7, 0xFB);
                Set(AccentText, 0xFF, 0xFF, 0xFF);
                Set(ErrorBackground, 0xFC, 0xE3, 0xE1);
                Set(ErrorText, 0xC5, 0x2B, 0x1E);
                Set(ScrollThumb, 0xB0, 0xB0, 0xB8);
                break;

            case AppThemeMode.HighContrast:
                Set(SidebarBackground, 0x00, 0x00, 0x00);
                Set(ContentBackground, 0x00, 0x00, 0x00);
                Set(CardBackground, 0x0D, 0x0D, 0x0D);
                Set(FieldBackground, 0x00, 0x00, 0x00);
                Set(SubtleBackground, 0x1A, 0x1A, 0x1A);
                Set(Border, 0xFF, 0xFF, 0xFF);
                Set(TextPrimary, 0xFF, 0xFF, 0xFF);
                Set(TextSecondary, 0xFF, 0xFF, 0xFF);
                Set(TextPlaceholder, 0xC0, 0xC0, 0xC0);
                Set(Accent, 0xFF, 0xFF, 0x00);
                Set(AccentPressed, 0xE0, 0xE0, 0x00);
                Set(AccentSelectedBg, 0x33, 0x33, 0x00);
                Set(AccentText, 0x00, 0x00, 0x00);
                Set(ErrorBackground, 0x40, 0x00, 0x00);
                Set(ErrorText, 0xFF, 0x40, 0x40);
                Set(ScrollThumb, 0xFF, 0xFF, 0xFF);
                break;

            default:
                Set(SidebarBackground, 0x18, 0x18, 0x1B);
                Set(ContentBackground, 0x0F, 0x0F, 0x11);
                Set(CardBackground, 0x1F, 0x1F, 0x23);
                Set(FieldBackground, 0x27, 0x27, 0x2C);
                Set(SubtleBackground, 0x2A, 0x2A, 0x2F);
                Set(Border, 0x30, 0x30, 0x36);
                Set(TextPrimary, 0xF2, 0xF2, 0xF3);
                Set(TextSecondary, 0x9A, 0x9A, 0xA2);
                Set(TextPlaceholder, 0x6B, 0x6B, 0x74);
                Set(Accent, 0x3B, 0x82, 0xF6);
                Set(AccentPressed, 0x2F, 0x6D, 0xD6);
                Set(AccentSelectedBg, 0x27, 0x3A, 0x5F);
                Set(AccentText, 0xFF, 0xFF, 0xFF);
                Set(ErrorBackground, 0x3A, 0x1E, 0x1E);
                Set(ErrorText, 0xF8, 0x8A, 0x82);
                Set(ScrollThumb, 0x5A, 0x5A, 0x62);
                break;
        }
    }

    private static void Set(SolidColorBrush brush, byte r, byte g, byte b) => brush.Color = Color.FromRgb(r, g, b);
}

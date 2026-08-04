using System.Windows.Media;

namespace RipNConvert.Controls;

/// <summary>Dark palette with a sidebar (inspired by apps like OmniGet). Single source of truth for both C# and XAML (x:Static).</summary>
public static class AppTheme
{
    public static readonly Brush SidebarBackground = Freeze(0x18, 0x18, 0x1B);
    public static readonly Brush ContentBackground = Freeze(0x0F, 0x0F, 0x11);
    public static readonly Brush CardBackground = Freeze(0x1F, 0x1F, 0x23);
    public static readonly Brush FieldBackground = Freeze(0x27, 0x27, 0x2C);
    public static readonly Brush SubtleBackground = Freeze(0x2A, 0x2A, 0x2F);

    public static readonly Brush Border = Freeze(0x30, 0x30, 0x36);
    public static readonly Brush TextPrimary = Freeze(0xF2, 0xF2, 0xF3);
    public static readonly Brush TextSecondary = Freeze(0x9A, 0x9A, 0xA2);
    public static readonly Brush TextPlaceholder = Freeze(0x6B, 0x6B, 0x74);

    public static readonly Brush Accent = Freeze(0x3B, 0x82, 0xF6);
    public static readonly Brush AccentPressed = Freeze(0x2F, 0x6D, 0xD6);
    public static readonly Brush AccentSelectedBg = Freeze(0x27, 0x3A, 0x5F);

    public static readonly Brush ErrorBackground = Freeze(0x3A, 0x1E, 0x1E);
    public static readonly Brush ErrorText = Freeze(0xF8, 0x8A, 0x82);

    private static SolidColorBrush Freeze(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}

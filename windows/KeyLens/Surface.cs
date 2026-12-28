using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace KeyLens;

internal static class Surface
{
    private static readonly Lazy<BitmapSource> logo = new(() =>
    {
        using var stream = typeof(Surface).Assembly.GetManifestResourceStream("KeyLens.ico")!;
        var icon = new IconBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = icon.Frames.MaxBy(f => f.PixelWidth)!;
        frame.Freeze();
        return frame;
    });

    public static BitmapSource Logo => logo.Value;

    public static void Apply(Window window, Options options)
    {
        bool dark = options.Dark;
        if (options.FollowSystem)
        {
            try
            {
                dark = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                    "AppsUseLightTheme", 1) is 0;
            }
            catch (Exception) { /* Keep the saved theme if personalization is restricted. */ }
        }
        void Brush(string name, string light, string night)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(dark ? night : light));
            brush.Freeze();
            window.Resources[name] = brush;
        }
        Brush("Ink", "#172A36", "#F3F7FA");
        Brush("Muted", "#526776", "#ADC0CB");
        Brush("Tone", "#006E74", "#67DED2");
        Brush("Line", "#240F3048", "#28B4D8E8");
        Brush("Stripe", "#0B16445D", "#0FFFFFFF");
        Brush("Cap", "#FAFFFFFF", "#FF3C4953");
        Brush("CapEdge", "#4218354A", "#629AAEBC");
        Brush("Hover", "#1F00958D", "#3209BEAF");
        Brush("ButtonFill", "#FF007671", "#FF006F6B");
        Brush("Chrome", "#F1F7FA", "#1C262F");
        Brush("Paper", "#FDFEFF", "#242F38");
        Brush("Star", "#B86C00", "#FFD06B");
        var glass = new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString(dark ? "#FC202D37" : "#FCF2F8FB"),
            (Color)ColorConverter.ConvertFromString(dark ? "#FC171E27" : "#FCFCFDFE"), 65);
        glass.Freeze();
        window.Resources["Glass"] = glass;
    }
}

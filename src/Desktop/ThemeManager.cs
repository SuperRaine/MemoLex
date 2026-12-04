using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace MemoLex.Desktop;

internal static class ThemeManager
{
    internal static bool IsDark { get; private set; }
    internal static string CurrentMode { get; private set; } = "light";
    internal static event Action<bool>? ThemeChanged;

    internal static bool ResolveIsDark(string? mode) => mode switch
    {
        "dark" => true,
        "system" => IsSystemDark(),
        _ => false
    };

    private static bool IsSystemDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var value = key?.GetValue("AppsUseLightTheme");
            return value is int i && i == 0;
        }
        catch
        {
            return false;
        }
    }

    internal static void Apply(string? mode)
    {
        CurrentMode = mode is "dark" or "system" ? mode : "light";
        var dark = ResolveIsDark(CurrentMode);
        IsDark = dark;

        var resources = Application.Current?.Resources;
        if (resources != null)
        {
            SetBrush(resources, "CanvasBrush", dark ? "#161F28" : "#F2F7FC");
            SetBrush(resources, "SurfaceBrush", dark ? "#202C37" : "#FFFFFF");
            SetBrush(resources, "ChromeBrush", dark ? "#1D2934" : "#FFFFFF");
            SetBrush(resources, "SidebarBrush", dark ? "#192632" : "#F9FCFF");
            SetBrush(resources, "ControlBgBrush", dark ? "#263542" : "#FFFFFF");
            SetBrush(resources, "CardSoftBrush", dark ? "#1F2D3A" : "#F4FAFF");
            SetBrush(resources, "CardAltBrush", dark ? "#1C2834" : "#F9FCFF");
            SetBrush(resources, "AccentWashBrush", dark ? "#17394D" : "#EAF7FF");
            SetBrush(resources, "AccentDeepBrush", dark ? "#73D1FE" : "#0A7FB3");
            SetBrush(resources, "InkBrush", dark ? "#E6F1F8" : "#132C40");
            SetBrush(resources, "InkStrongBrush", dark ? "#F4FAFF" : "#0B2234");
            SetBrush(resources, "MutedBrush", dark ? "#ACC3D3" : "#607C93");
            SetBrush(resources, "SubtleBrush", dark ? "#8FA8BB" : "#8CA5B9");
            SetBrush(resources, "BorderBrush", dark ? "#344759" : "#D9E8F4");
            SetBrush(resources, "RuleBrush", dark ? "#2B3C4C" : "#EAF1F7");
            SetBrush(resources, "PillBgBrush", dark ? "#17394D" : "#EDF7FF");
            SetBrush(resources, "PillBorderBrush", dark ? "#2E5A78" : "#CEE7F9");
            SetBrush(resources, "HoverBgBrush", dark ? "#243B4F" : "#EDF7FF");
            SetBrush(resources, "SelectedBgBrush", dark ? "#1D445E" : "#E1F3FF");
            SetBrush(resources, "WarnBgBrush", dark ? "#332614" : "#FFF7E6");
            SetBrush(resources, "WarnBorderBrush", dark ? "#6E4F1D" : "#F4CF86");
            SetBrush(resources, "WarnFgBrush", dark ? "#F8C76A" : "#9A5207");
            foreach (var key in AutoKeys(resources))
            {
                var light = (Color)ColorConverter.ConvertFromString("#" + key[5..]);
                var brush = new SolidColorBrush(dark ? AdaptTo(light, true) : light);
                brush.Freeze();
                resources[key] = brush;
            }
        }
        RefreshLiveBrushes();

        if (Application.Current != null)
        {
            foreach (Window window in Application.Current.Windows)
                ApplyWindowFrame(window, dark);
        }

        ThemeChanged?.Invoke(dark);
    }

    internal static void ApplyWindowFrame(Window window, bool? darkOverride = null)
    {
        var dark = darkOverride ?? IsDark;
        try
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero) return;
            var useDark = dark ? 1 : 0;
            _ = DwmSetWindowAttribute(handle, 20, ref useDark, sizeof(int));
        }
        catch { }
    }

    /// <summary>
    /// Follows Windows when the theme setting is 「跟随系统」 and the system switches between light and dark.
    /// </summary>
    internal static void FollowSystem()
    {
        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            if (e.Category != UserPreferenceCategory.General || CurrentMode != "system") return;
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                if (CurrentMode == "system" && IsSystemDark() != IsDark) Apply(CurrentMode);
            });
        };
    }

    /// <summary>
    /// A brush for a colour picked for the light theme. In dark mode light surfaces, tints and hairlines become
    /// dark tinted surfaces of the same hue, dark text becomes light text, and mid tones are lifted a little,
    /// so content drawn in code stays readable on the dark background.
    /// </summary>
    internal static SolidColorBrush Themed(string lightHex) => Themed((Color)ColorConverter.ConvertFromString(lightHex));

    /// <summary>
    /// Like <see cref="Themed(string)"/>, and the brush keeps following the theme: switching between light and dark
    /// later recolours it, so windows that stay open (settings, dialogs) change with the theme.
    /// </summary>
    internal static SolidColorBrush Themed(Color light)
    {
        var brush = new SolidColorBrush(Adapt(light));
        LightColors.Add(brush, light);
        LiveBrushes.Add(new WeakReference<SolidColorBrush>(brush));
        if (LiveBrushes.Count % 512 == 0) LiveBrushes.RemoveAll(reference => !reference.TryGetTarget(out _));
        return brush;
    }

    private static readonly List<WeakReference<SolidColorBrush>> LiveBrushes = [];
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<SolidColorBrush, object> LightColors = new();

    private static void RefreshLiveBrushes()
    {
        LiveBrushes.RemoveAll(reference => !reference.TryGetTarget(out _));
        foreach (var reference in LiveBrushes)
        {
            if (!reference.TryGetTarget(out var brush) || !brush.CheckAccess() || brush.IsFrozen) continue;
            if (LightColors.TryGetValue(brush, out var light)) brush.Color = Adapt((Color)light);
        }
    }

    // Keys named Auto.RRGGBB hold fixed light-theme colours used by XAML templates (see Theme.xaml).
    private static string[]? _autoKeys;
    private static string[] AutoKeys(ResourceDictionary resources)
    {
        if (_autoKeys != null) return _autoKeys;
        var keys = new HashSet<string>();
        void Collect(ResourceDictionary dictionary)
        {
            foreach (var key in dictionary.Keys)
                if (key is string name && name.StartsWith("Auto.", StringComparison.Ordinal) && name.Length == 11) keys.Add(name);
            foreach (var merged in dictionary.MergedDictionaries) Collect(merged);
        }
        Collect(resources);
        return _autoKeys = keys.ToArray();
    }

    internal static Color Adapt(Color color) => AdaptTo(color, IsDark);

    private static Color AdaptTo(Color color, bool dark)
    {
        if (!dark) return color;
        double r = color.R / 255.0, g = color.G / 255.0, b = color.B / 255.0;
        double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
        double lightness = (max + min) / 2, delta = max - min;
        double saturation = delta == 0 ? 0 : delta / (1 - Math.Abs(2 * lightness - 1));
        double hue = 0;
        if (delta != 0)
        {
            hue = max == r ? (g - b) / delta % 6 : max == g ? (b - r) / delta + 2 : (r - g) / delta + 4;
            hue *= 60;
            if (hue < 0) hue += 360;
        }

        if (lightness >= 0.72)
        {
            if (saturation < 0.05) { hue = 208; saturation = 0.27; }
            lightness = 0.17 + (1 - lightness) * 1.05;
            saturation = Math.Min(saturation, 0.5);
        }
        else if (lightness < 0.5)
            lightness = 0.97 - lightness * 0.6;
        else
            lightness = Math.Max(lightness, 0.66);
        return FromHsl(hue, saturation, lightness, color.A);
    }

    private static Color FromHsl(double hue, double saturation, double lightness, byte alpha)
    {
        double chroma = (1 - Math.Abs(2 * lightness - 1)) * saturation;
        double x = chroma * (1 - Math.Abs(hue / 60 % 2 - 1));
        double m = lightness - chroma / 2;
        var (r, g, b) = hue switch
        {
            < 60 => (chroma, x, 0.0),
            < 120 => (x, chroma, 0.0),
            < 180 => (0.0, chroma, x),
            < 240 => (0.0, x, chroma),
            < 300 => (x, 0.0, chroma),
            _ => (chroma, 0.0, x)
        };
        static byte Channel(double value) => (byte)Math.Round(Math.Clamp(value, 0, 1) * 255);
        return Color.FromArgb(alpha, Channel(r + m), Channel(g + m), Channel(b + m));
    }

    internal static Brush Res(string key, string lightHex, string darkHex)
    {
        if (Application.Current?.TryFindResource(key) is Brush brush) return brush;
        return Hex(IsDark ? darkHex : lightHex);
    }

    internal static SolidColorBrush Hex(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    private static void SetBrush(ResourceDictionary resources, string key, string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        resources[key] = brush;
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
}

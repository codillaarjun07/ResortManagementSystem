using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace ResortManagementSystem.Services;

public static class ThemeService
{
    private const string ThemeSettingKey = "ThemeMode";

    public static bool IsDarkMode { get; private set; }

    public static void Initialize()
    {
        string savedTheme = string.Empty;
        try
        {
            savedTheme = new AppSettingsRepository().GetSetting(ThemeSettingKey);
        }
        catch
        {
            // The application remains usable even if theme persistence is unavailable.
        }

        ApplyTheme(savedTheme.Equals("Dark", StringComparison.OrdinalIgnoreCase), persist: false);
    }

    public static bool Toggle()
    {
        ApplyTheme(!IsDarkMode, persist: true);
        return IsDarkMode;
    }

    public static void ApplyTheme(bool darkMode, bool persist = true)
    {
        if (Application.Current is null)
        {
            return;
        }

        ResourceDictionary resources = Application.Current.Resources;
        IsDarkMode = darkMode;

        if (darkMode)
        {
            SetBrush(resources, "PrimaryBrush", "#07111F");
            SetBrush(resources, "PrimaryHoverBrush", "#12304A");
            SetBrush(resources, "PrimaryPressedBrush", "#020617");
            SetBrush(resources, "PrimarySoftBrush", "#15324A");
            SetBrush(resources, "AccentBrush", "#22D3EE");
            SetBrush(resources, "AccentSoftBrush", "#164454");
            SetBrush(resources, "AppBackgroundBrush", "#020711");
            SetBrush(resources, "SurfaceBrush", "#0B1220");
            SetBrush(resources, "SurfaceMutedBrush", "#17243A");
            SetBrush(resources, "BorderBrush", "#55728D");
            SetBrush(resources, "TextPrimaryBrush", "#F8FAFC");
            SetBrush(resources, "TextSecondaryBrush", "#E2E8F0");
            SetBrush(resources, "MutedTextBrush", "#C0CEDA");
            SetBrush(resources, "OnPrimaryBrush", "#FFFFFF");
            SetBrush(resources, "OnPrimaryMutedBrush", "#CBD5E1");
            SetBrush(resources, "InputBackgroundBrush", "#101B2D");
            SetBrush(resources, "InputForegroundBrush", "#FFFFFF");
            SetBrush(resources, "InputBorderBrush", "#7890A8");
            SetBrush(resources, "InputPlaceholderBrush", "#C0CEDA");
            SetBrush(resources, "FocusRingBrush", "#22D3EE");
            SetBrush(resources, "CyberBorderBrush", "#587A96");
            SetBrush(resources, "GlassSurfaceBrush", "#F20A1220");
            SetBrush(resources, "GlassSurfaceStrongBrush", "#FF0B1424");
            SetBrush(resources, "GlassHighlightBrush", "#FF17263D");
            SetBrush(resources, "ModalOverlayBrush", "#E6020613");
            SetBrush(resources, "TileSettingsBrush", "#334155");

            resources["CardShadow"] = CreateShadow("#000000", 0.34, 26, 3);
            resources["FloatingShadow"] = CreateShadow("#000000", 0.48, 38, 8);
            resources["CyberGlowShadow"] = CreateShadow("#22D3EE", 0.24, 28, 0);
            resources["CyberModalShadow"] = CreateShadow("#22D3EE", 0.34, 55, 0);
        }
        else
        {
            SetBrush(resources, "PrimaryBrush", "#0F172A");
            SetBrush(resources, "PrimaryHoverBrush", "#1E293B");
            SetBrush(resources, "PrimaryPressedBrush", "#020617");
            SetBrush(resources, "PrimarySoftBrush", "#E0F2FE");
            SetBrush(resources, "AccentBrush", "#0891B2");
            SetBrush(resources, "AccentSoftBrush", "#CFFAFE");
            SetBrush(resources, "AppBackgroundBrush", "#F1F5F9");
            SetBrush(resources, "SurfaceBrush", "#FFFFFF");
            SetBrush(resources, "SurfaceMutedBrush", "#F8FAFC");
            SetBrush(resources, "BorderBrush", "#CBD5E1");
            SetBrush(resources, "TextPrimaryBrush", "#0F172A");
            SetBrush(resources, "TextSecondaryBrush", "#243449");
            SetBrush(resources, "MutedTextBrush", "#52657A");
            SetBrush(resources, "OnPrimaryBrush", "#FFFFFF");
            SetBrush(resources, "OnPrimaryMutedBrush", "#CBD5E1");
            SetBrush(resources, "InputBackgroundBrush", "#FFFFFF");
            SetBrush(resources, "InputForegroundBrush", "#0F172A");
            SetBrush(resources, "InputBorderBrush", "#94A3B8");
            SetBrush(resources, "InputPlaceholderBrush", "#64748B");
            SetBrush(resources, "FocusRingBrush", "#0891B2");
            SetBrush(resources, "CyberBorderBrush", "#B8C7D9");
            SetBrush(resources, "GlassSurfaceBrush", "#F2FFFFFF");
            SetBrush(resources, "GlassSurfaceStrongBrush", "#FFFFFFFF");
            SetBrush(resources, "GlassHighlightBrush", "#FFF8FAFC");
            SetBrush(resources, "ModalOverlayBrush", "#99020A14");
            SetBrush(resources, "TileSettingsBrush", "#475569");

            resources["CardShadow"] = CreateShadow("#0F172A", 0.12, 24, 2);
            resources["FloatingShadow"] = CreateShadow("#0F172A", 0.18, 34, 6);
            resources["CyberGlowShadow"] = CreateShadow("#0891B2", 0.11, 20, 0);
            resources["CyberModalShadow"] = CreateShadow("#0891B2", 0.18, 36, 0);
        }

        if (persist)
        {
            try
            {
                new AppSettingsRepository().SetSetting(ThemeSettingKey, darkMode ? "Dark" : "Light");
            }
            catch
            {
                // Theme switching should still work for the current session.
            }
        }
    }

    private static void SetBrush(ResourceDictionary resources, string key, string hexColor)
    {
        SolidColorBrush brush = new((Color)ColorConverter.ConvertFromString(hexColor));
        brush.Freeze();
        resources[key] = brush;
    }

    private static DropShadowEffect CreateShadow(string color, double opacity, double blurRadius, double shadowDepth)
    {
        return new DropShadowEffect
        {
            Color = (Color)ColorConverter.ConvertFromString(color),
            Opacity = opacity,
            BlurRadius = blurRadius,
            ShadowDepth = shadowDepth,
            Direction = 270
        };
    }
}

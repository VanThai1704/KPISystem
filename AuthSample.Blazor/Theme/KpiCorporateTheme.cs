using MudBlazor;

namespace AuthSample.Blazor.Theme;

public static class KpiCorporateTheme
{
    public static readonly MudTheme Theme = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#1e40af",
            Secondary = "#475569",
            Tertiary = "#64748b",
            AppbarBackground = "#ffffff",
            AppbarText = "#0f172a",
            Background = "#f1f5f9",
            Surface = "#ffffff",
            DrawerBackground = "#0f172a",
            DrawerText = "rgba(255,255,255,0.85)",
            DrawerIcon = "rgba(255,255,255,0.65)",
            ActionDefault = "#64748b",
            Divider = "#e2e8f0",
            DividerLight = "#f1f5f9",
            TableLines = "#e2e8f0",
            LinesDefault = "#e2e8f0",
            TextPrimary = "#0f172a",
            TextSecondary = "#64748b",
            TextDisabled = "#94a3b8",
            Success = "#15803d",
            Warning = "#b45309",
            Error = "#b91c1c",
            Info = "#1d4ed8",
            HoverOpacity = 0.04,
            GrayDefault = "#e2e8f0",
            GrayLight = "#f8fafc",
            GrayLighter = "#f1f5f9",
            GrayDark = "#94a3b8",
            GrayDarker = "#64748b"
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "8px",
            AppbarHeight = "56px"
        },
        Shadows = new Shadow()
    };
}

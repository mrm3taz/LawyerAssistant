using MudBlazor;

namespace LawyerAssistant.Web.Services;

/// <summary>Classic navy and gold.</summary>
public static class AppTheme
{
    public static readonly MudTheme Theme = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#14213D",
            Secondary = "#B08D3C",
            AppbarBackground = "#14213D",
            AppbarText = "#FFFFFF",
            Background = "#F5F3EC",
            Surface = "#FFFFFF",
            DrawerBackground = "#FFFFFF",
            DrawerText = "#14213D",
            DrawerIcon = "#B08D3C",
            TextPrimary = "#1B2433",
            Info = "#2F6DB5"
        }
    };
}

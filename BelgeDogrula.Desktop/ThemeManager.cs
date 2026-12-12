using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace BelgeDogrula.Desktop;

public sealed class ThemePalette
{
    public required bool IsDark { get; init; }
    public required Color Background { get; init; }
    public required Color SidebarBg { get; init; }
    public required Color Card { get; init; }
    public required Color SurfaceSubtle { get; init; }
    public required Color HoverSurface { get; init; }
    public required Color Foreground { get; init; }
    public required Color Muted { get; init; }
    public required Color MutedForeground { get; init; }
    public required Color Border { get; init; }
    public required Color BorderSubtle { get; init; }
    public required Color Primary { get; init; }
    public required Color PrimaryHover { get; init; }
    public required Color PrimaryText { get; init; }
    public required Color OnPrimary { get; init; }
    public required Color Success { get; init; }
    public required Color SuccessBg { get; init; }
    public required Color Error { get; init; }
    public required Color ErrorBg { get; init; }
    public required Color Warning { get; init; }
    public required Color WarningBg { get; init; }
    public required Color InfoBg { get; init; }
    public required Color InfoFg { get; init; }
    public required Color CodeBg { get; init; }
    public required Color CodeFg { get; init; }
}

public static class ThemeManager
{
    private const int DwmwaUseImmersiveDarkMode = 20;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    public static bool IsSystemDarkMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var val = key?.GetValue("AppsUseLightTheme");
            return val is int i && i == 0;
        }
        catch
        {
            return false;
        }
    }

    public static ThemePalette GetPalette(bool isDark) => isDark
        ? new ThemePalette
        {
            IsDark = true,
            Background = ColorTranslator.FromHtml("#0B1120"),
            SidebarBg = ColorTranslator.FromHtml("#0F172A"),
            Card = ColorTranslator.FromHtml("#111827"),
            SurfaceSubtle = ColorTranslator.FromHtml("#172033"),
            HoverSurface = ColorTranslator.FromHtml("#1E293B"),
            Foreground = ColorTranslator.FromHtml("#F1F5F9"),
            Muted = ColorTranslator.FromHtml("#1E293B"),
            MutedForeground = ColorTranslator.FromHtml("#94A3B8"),
            Border = ColorTranslator.FromHtml("#334155"),
            BorderSubtle = ColorTranslator.FromHtml("#1E293B"),
            Primary = ColorTranslator.FromHtml("#2563EB"),
            PrimaryHover = ColorTranslator.FromHtml("#1D4ED8"),
            PrimaryText = ColorTranslator.FromHtml("#93C5FD"),
            OnPrimary = Color.White,
            Success = ColorTranslator.FromHtml("#86EFAC"),
            SuccessBg = ColorTranslator.FromHtml("#112A1E"),
            Error = ColorTranslator.FromHtml("#FCA5A5"),
            ErrorBg = ColorTranslator.FromHtml("#361318"),
            Warning = ColorTranslator.FromHtml("#FCD34D"),
            WarningBg = ColorTranslator.FromHtml("#30220B"),
            InfoBg = ColorTranslator.FromHtml("#172554"),
            InfoFg = ColorTranslator.FromHtml("#93C5FD"),
            CodeBg = ColorTranslator.FromHtml("#0B1120"),
            CodeFg = ColorTranslator.FromHtml("#E2E8F0")
        }
        : new ThemePalette
        {
            IsDark = false,
            Background = ColorTranslator.FromHtml("#F8FAFC"),
            SidebarBg = ColorTranslator.FromHtml("#FFFFFF"),
            Card = Color.White,
            SurfaceSubtle = ColorTranslator.FromHtml("#F1F5F9"),
            HoverSurface = ColorTranslator.FromHtml("#EFF6FF"),
            Foreground = ColorTranslator.FromHtml("#0F172A"),
            Muted = ColorTranslator.FromHtml("#E9EEF5"),
            MutedForeground = ColorTranslator.FromHtml("#475569"),
            Border = ColorTranslator.FromHtml("#CBD5E1"),
            BorderSubtle = ColorTranslator.FromHtml("#E2E8F0"),
            Primary = ColorTranslator.FromHtml("#1E3A5F"),
            PrimaryHover = ColorTranslator.FromHtml("#162C49"),
            PrimaryText = ColorTranslator.FromHtml("#1E3A5F"),
            OnPrimary = Color.White,
            Success = ColorTranslator.FromHtml("#15803D"),
            SuccessBg = ColorTranslator.FromHtml("#F0FDF4"),
            Error = ColorTranslator.FromHtml("#DC2626"),
            ErrorBg = ColorTranslator.FromHtml("#FEF2F2"),
            Warning = ColorTranslator.FromHtml("#B45309"),
            WarningBg = ColorTranslator.FromHtml("#FFFBEB"),
            InfoBg = ColorTranslator.FromHtml("#DBEAFE"),
            InfoFg = ColorTranslator.FromHtml("#1E40AF"),
            CodeBg = ColorTranslator.FromHtml("#0F172A"),
            CodeFg = ColorTranslator.FromHtml("#E2E8F0")
        };

    public static void ApplyWindowTitleBarTheme(Form form, bool isDark)
    {
        if (!form.IsHandleCreated) return;
        try
        {
            int useDark = isDark ? 1 : 0;
            _ = DwmSetWindowAttribute(form.Handle, DwmwaUseImmersiveDarkMode, ref useDark, sizeof(int));
        }
        catch
        {
            // Older Windows builds ignore DWMWA_USE_IMMERSIVE_DARK_MODE
        }
    }

    public static void StyleDataGrid(DataGridView grid, ThemePalette p)
    {
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        grid.BackgroundColor = p.Card;
        grid.GridColor = p.BorderSubtle;
        grid.ColumnHeadersHeight = 38;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.RowTemplate.Height = 34;

        grid.DefaultCellStyle.BackColor = p.Card;
        grid.DefaultCellStyle.ForeColor = p.Foreground;
        grid.DefaultCellStyle.Padding = new Padding(10, 6, 10, 6);
        grid.DefaultCellStyle.SelectionBackColor = p.HoverSurface;
        grid.DefaultCellStyle.SelectionForeColor = p.Foreground;

        grid.AlternatingRowsDefaultCellStyle.BackColor = p.SurfaceSubtle;
        grid.AlternatingRowsDefaultCellStyle.ForeColor = p.Foreground;
        grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = p.HoverSurface;
        grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = p.Foreground;

        grid.ColumnHeadersDefaultCellStyle.BackColor = p.SurfaceSubtle;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = p.MutedForeground;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 6, 10, 6);
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = p.SurfaceSubtle;
        grid.EnableHeadersVisualStyles = false;
    }
}

using System.Runtime.InteropServices;

namespace GymCore.Presentation;

// UI-only palette and local preference. No credentials or database state.
static class AppTheme
{
    public static bool Dark { get; private set; }
    public static Color Surface => Dark ? Color.FromArgb(31, 32, 48) : Color.White;
    public static Color Canvas => Dark ? Color.FromArgb(21, 22, 35) : Color.FromArgb(245, 246, 252);
    public static Color Ink => Dark ? Color.FromArgb(238, 237, 250) : Color.FromArgb(33, 34, 65);
    public static Color Muted => Dark ? Color.FromArgb(178, 181, 205) : Color.FromArgb(99, 105, 134);
    public static Color Lilac => Dark ? Color.FromArgb(52, 46, 83) : Color.FromArgb(234, 230, 255);
    public static Color Accent => Dark ? Color.FromArgb(180, 165, 255) : Color.FromArgb(92, 72, 219);
    public static Color Primary => Color.FromArgb(92, 72, 219);
    public static Color Rule => Dark ? Color.FromArgb(64, 65, 85) : Color.FromArgb(232, 232, 245);
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool SystemParametersInfo(uint action, uint parameter, [MarshalAs(UnmanagedType.Bool)] out bool enabled, uint flags);
    public static bool MotionAllowed => !SystemInformation.HighContrast
        && SystemParametersInfo(0x1042, 0, out bool enabled, 0) && enabled;
    static string Preference => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GymCore", "appearance.txt");
    static AppTheme()
    {
        try { Dark = File.Exists(Preference) && File.ReadAllText(Preference).Trim() == "dark"; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
    public static bool Toggle()
    {
        Dark = !Dark;
        try { Directory.CreateDirectory(Path.GetDirectoryName(Preference)!); File.WriteAllText(Preference, Dark ? "dark" : "light"); return true; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    public static void Apply(Control root)
    {
        if (root.IsDisposed) return;
        var previous = root.BackColor;
        root.ForeColor = root is Label && root.Font.Bold == false ? Muted : Ink;
        root.BackColor = root is MainForm ? Canvas : root is Form or TabPage or TextBoxBase or ComboBox or NumericUpDown or DateTimePicker or TabControl
            ? Surface : previous == Color.White || previous == Color.FromArgb(31, 32, 48) ? Surface : Canvas;
        if (root is Button button)
        {
            bool primary = button.Tag is string role && role == "primary";
            button.BackColor = primary ? Primary : Surface;
            button.ForeColor = primary ? Color.White : Ink;
            button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(75, 53, 195) : Lilac;
        }
        if (root is Label && root.Tag as string == "accent") root.ForeColor = Accent;
        if (root is DataGridView grid)
        {
            grid.BackgroundColor = Surface; grid.GridColor = Rule;
            grid.DefaultCellStyle.BackColor = Surface; grid.DefaultCellStyle.ForeColor = Ink;
            grid.DefaultCellStyle.SelectionBackColor = Lilac; grid.DefaultCellStyle.SelectionForeColor = Ink;
            grid.RowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Surface, ForeColor = Ink, SelectionBackColor = Lilac, SelectionForeColor = Ink };
            grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Surface, ForeColor = Ink, SelectionBackColor = Lilac, SelectionForeColor = Ink };
            foreach (DataGridViewColumn column in grid.Columns)
            {
                column.DefaultCellStyle.BackColor = Surface; column.DefaultCellStyle.ForeColor = Ink;
                column.DefaultCellStyle.SelectionBackColor = Lilac; column.DefaultCellStyle.SelectionForeColor = Ink;
            }
            grid.ColumnHeadersDefaultCellStyle.BackColor = Lilac; grid.ColumnHeadersDefaultCellStyle.ForeColor = Ink;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Lilac; grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Ink;
        }
        if (root is ComboBox combo) combo.FlatStyle = FlatStyle.Flat;
        if (root is DateTimePicker date) { date.CalendarMonthBackground = Surface; date.CalendarForeColor = Ink; }
        foreach (Control child in root.Controls) Apply(child);
        if (root is Form form && form.IsHandleCreated)
        {
            int dark = Dark ? 1 : 0;
            DwmSetWindowAttribute(form.Handle, 20, ref dark, sizeof(int));
        }
        root.Invalidate();
    }
}

public sealed partial class MainForm
{
    void ApplyAppearance()
    {
        AppTheme.Apply(this);
        for (int i = 0; i < links.Count; i++)
        {
            links[i].BackColor = i == page ? Purple : AppTheme.Surface;
            links[i].ForeColor = i == page ? Color.White : Ink;
            links[i].FlatAppearance.MouseOverBackColor = i == page ? Purple : Lilac;
        }
        themeButton.Text = AppTheme.Dark ? "Gündüz modu" : "Gece modu";
        themeButton.AccessibleDescription = AppTheme.Dark ? "Gece modu açık. Gündüz moduna geç." : "Gündüz modu açık. Gece moduna geç.";
    }
}

sealed class ThemedTabs : TabControl
{
    public ThemedTabs() { DrawMode = TabDrawMode.OwnerDrawFixed; }
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        var selected = e.Index == SelectedIndex;
        using var brush = new SolidBrush(selected ? AppTheme.Lilac : AppTheme.Surface);
        e.Graphics.FillRectangle(brush, e.Bounds);
        TextRenderer.DrawText(e.Graphics, TabPages[e.Index].Text, Font, e.Bounds, AppTheme.Ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        if (Focused && selected) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(e.Bounds, -3, -3));
    }
}

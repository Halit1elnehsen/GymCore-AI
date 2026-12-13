using DevExpress.LookAndFeel;
using GymCore.Presentation.Common;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraGrid.Localization;
using DevExpress.XtraEditors.Controls;

namespace GymCore.Presentation.Theme;

internal static class ThemeManager
{
    public static readonly Font UiFont = new("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Color Canvas = ColorTranslator.FromHtml("#121212");
    public static readonly Color Sidebar = ColorTranslator.FromHtml("#1B1B1B");
    public static readonly Color Surface = ColorTranslator.FromHtml("#242424");
    public static readonly Color Accent = ColorTranslator.FromHtml("#FF8A34");
    public static readonly Color PrimaryText = ColorTranslator.FromHtml("#F5F5F5");
    public static readonly Color SecondaryText = ColorTranslator.FromHtml("#B5B5B5");
    public static readonly Color Success = ColorTranslator.FromHtml("#45C78A");
    public static readonly Color Error = ColorTranslator.FromHtml("#F07171");
    public static readonly Color Border = ColorTranslator.FromHtml("#383838");

    public static void Initialize()
    {
        GridLocalizer.Active = new TurkishGridLocalizer();
        Localizer.Active = new TurkishEditorsLocalizer();
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.DevExpressDark);
    }

    public static void ApplyForm(XtraForm form)
    {
        form.Appearance.BackColor = Canvas;
        form.Appearance.ForeColor = PrimaryText;
        form.LookAndFeel.UseDefaultLookAndFeel = false;
        form.LookAndFeel.SetSkinStyle(SkinStyle.DevExpressDark);
        form.Font = UiFont;
        form.BackColor = Canvas;
        form.ForeColor = PrimaryText;
    }

    public static void ApplyGrid(GridView grid)
    {
        grid.OptionsView.ColumnHeaderAutoHeight = DevExpress.Utils.DefaultBoolean.True;
        grid.Appearance.HeaderPanel.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        grid.Appearance.HeaderPanel.Options.UseTextOptions = true;
        grid.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Value is DateTimeOffset timestamp)
                e.DisplayText = UiText.SalonTime(timestamp).ToString("g");
        };
        grid.OptionsBehavior.Editable = false;
        grid.OptionsNavigation.UseTabKey = false;
        grid.Appearance.HeaderPanel.BackColor = Sidebar;
        grid.Appearance.HeaderPanel.ForeColor = PrimaryText;
        grid.Appearance.HeaderPanel.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
        grid.Appearance.Row.BackColor = Surface;
        grid.Appearance.Row.ForeColor = PrimaryText;
        grid.Appearance.EvenRow.BackColor = ColorTranslator.FromHtml("#202020");
        grid.Appearance.EvenRow.ForeColor = PrimaryText;
        grid.Appearance.FocusedRow.BackColor = ColorTranslator.FromHtml("#403023");
        grid.Appearance.FocusedRow.ForeColor = PrimaryText;
        grid.Appearance.SelectedRow.BackColor = ColorTranslator.FromHtml("#403023");
        grid.Appearance.SelectedRow.ForeColor = PrimaryText;
        grid.Appearance.Empty.BackColor = Surface;
        grid.Appearance.Empty.ForeColor = SecondaryText;
        grid.OptionsView.EnableAppearanceEvenRow = true;
        grid.OptionsView.ShowGroupPanel = false;
        grid.OptionsSelection.EnableAppearanceFocusedCell = false;
        grid.OptionsView.ShowIndicator = false;
        grid.FocusRectStyle = DrawFocusRectStyle.RowFullFocus;
        grid.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
    }

    public static void ApplyToolbar(FlowLayoutPanel toolbar, Control grid)
    {
        toolbar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        toolbar.AutoSize = true;
        toolbar.Padding = new Padding(8);
        toolbar.WrapContents = true;
        toolbar.TabIndex = 0;
        for (var index = 0; index < toolbar.Controls.Count; index++)
            toolbar.Controls[index].TabIndex = index;
        grid.TabIndex = 1;
    }

    public static void ApplyPrimaryButton(SimpleButton button)
    {
        button.Appearance.BackColor = Accent;
        button.Appearance.ForeColor = ColorTranslator.FromHtml("#20150E");
        button.Appearance.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
        button.Appearance.Options.UseBackColor = true;
        button.Appearance.Options.UseForeColor = true;
        button.Appearance.Options.UseFont = true;
        button.LookAndFeel.UseDefaultLookAndFeel = false;
        button.LookAndFeel.Style = LookAndFeelStyle.Flat;
        button.ButtonStyle = BorderStyles.Simple;
        button.AppearanceHovered.BackColor = ColorTranslator.FromHtml("#FFA65F");
        button.AppearanceHovered.ForeColor = Canvas;
        button.AppearancePressed.BackColor = ColorTranslator.FromHtml("#EE7724");
        button.AppearancePressed.ForeColor = Canvas;
    }
}

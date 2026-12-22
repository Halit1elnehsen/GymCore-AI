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
    public static readonly Color Canvas = ColorTranslator.FromHtml("#F5F6FA");
    public static readonly Color Sidebar = ColorTranslator.FromHtml("#FFFFFF");
    public static readonly Color Surface = ColorTranslator.FromHtml("#FFFFFF");
    public static readonly Color Accent = ColorTranslator.FromHtml("#604AE1");
    public static readonly Color AccentHover = ColorTranslator.FromHtml("#5137CA");
    public static readonly Color PrimaryText = ColorTranslator.FromHtml("#1A1D30");
    public static readonly Color SecondaryText = ColorTranslator.FromHtml("#646A81");
    public static readonly Color Success = ColorTranslator.FromHtml("#09775D");
    public static readonly Color Error = ColorTranslator.FromHtml("#BD3654");
    public static readonly Color Border = ColorTranslator.FromHtml("#E5E7EF");
    public static readonly Color Hover = ColorTranslator.FromHtml("#EFF1F8");
    public static readonly Color Selected = ColorTranslator.FromHtml("#EFECFF");
    public static readonly Color GridHeader = ColorTranslator.FromHtml("#F6F7FB");
    public static readonly Color Soft = ColorTranslator.FromHtml("#F6F7FB");
    public static readonly Color MutedViolet = ColorTranslator.FromHtml("#302A5F");
    public static readonly Color AiSurface = ColorTranslator.FromHtml("#211B46");

    public static void Initialize()
    {
        GridLocalizer.Active = new TurkishGridLocalizer();
        Localizer.Active = new TurkishEditorsLocalizer();
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.Office2019White);
    }

    public static void ApplyForm(XtraForm form)
    {
        ApplicationBranding.Apply(form);
        form.Appearance.BackColor = Canvas;
        form.Appearance.ForeColor = PrimaryText;
        form.LookAndFeel.UseDefaultLookAndFeel = false;
        form.LookAndFeel.SetSkinStyle(SkinStyle.Office2019White);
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
        grid.Appearance.HeaderPanel.BackColor = GridHeader;
        grid.Appearance.HeaderPanel.ForeColor = PrimaryText;
        grid.Appearance.HeaderPanel.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
        grid.Appearance.Row.BackColor = Surface;
        grid.Appearance.Row.ForeColor = PrimaryText;
        grid.Appearance.EvenRow.BackColor = ColorTranslator.FromHtml("#FAFBFD");
        grid.Appearance.EvenRow.ForeColor = PrimaryText;
        grid.Appearance.FocusedRow.BackColor = Selected;
        grid.Appearance.FocusedRow.ForeColor = PrimaryText;
        grid.Appearance.SelectedRow.BackColor = Selected;
        grid.Appearance.SelectedRow.ForeColor = PrimaryText;
        grid.Appearance.Empty.BackColor = Surface;
        grid.Appearance.Empty.ForeColor = SecondaryText;
        grid.Appearance.HorzLine.BackColor = Border;
        grid.Appearance.VertLine.BackColor = Border;
        grid.OptionsView.EnableAppearanceEvenRow = true;
        grid.OptionsView.ShowGroupPanel = false;
        grid.OptionsView.ShowHorizontalLines = DevExpress.Utils.DefaultBoolean.True;
        grid.OptionsView.ShowVerticalLines = DevExpress.Utils.DefaultBoolean.False;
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
        {
            toolbar.Controls[index].TabIndex = index;
            if (toolbar.Controls[index] is SimpleButton button)
                ApplySecondaryButton(button);
        }
        grid.TabIndex = 1;
    }

    public static void ApplyPrimaryButton(SimpleButton button)
    {
        button.Appearance.BackColor = Accent;
        button.Appearance.ForeColor = Color.White;
        button.Appearance.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
        button.Appearance.Options.UseBackColor = true;
        button.Appearance.Options.UseForeColor = true;
        button.Appearance.Options.UseFont = true;
        button.LookAndFeel.UseDefaultLookAndFeel = false;
        button.LookAndFeel.Style = LookAndFeelStyle.Flat;
        button.ButtonStyle = BorderStyles.Simple;
        button.AppearanceHovered.BackColor = AccentHover;
        button.AppearanceHovered.ForeColor = Color.White;
        button.AppearancePressed.BackColor = ColorTranslator.FromHtml("#432BB8");
        button.AppearancePressed.ForeColor = Color.White;
        button.AppearancePressed.Options.UseBackColor = true;
        button.AppearancePressed.Options.UseForeColor = true;
        button.MinimumSize = new Size(42, 42);
        button.AccessibleRole = AccessibleRole.PushButton;
    }

    public static void ApplySecondaryButton(SimpleButton button)
    {
        button.Appearance.BackColor = Surface;
        button.Appearance.ForeColor = PrimaryText;
        button.Appearance.BorderColor = Border;
        button.Appearance.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
        button.Appearance.Options.UseBackColor = true;
        button.Appearance.Options.UseForeColor = true;
        button.Appearance.Options.UseBorderColor = true;
        button.Appearance.Options.UseFont = true;
        button.LookAndFeel.UseDefaultLookAndFeel = false;
        button.LookAndFeel.Style = LookAndFeelStyle.Flat;
        button.ButtonStyle = BorderStyles.Simple;
        button.AppearanceHovered.BackColor = Hover;
        button.AppearanceHovered.ForeColor = AccentHover;
        button.AppearanceHovered.Options.UseBackColor = true;
        button.AppearanceHovered.Options.UseForeColor = true;
        button.AppearancePressed.BackColor = Selected;
        button.AppearancePressed.ForeColor = AccentHover;
        button.AppearancePressed.Options.UseBackColor = true;
        button.AppearancePressed.Options.UseForeColor = true;
        button.MinimumSize = new Size(42, 42);
        button.AccessibleRole = AccessibleRole.PushButton;
    }

    public static void ApplyCard(PanelControl panel)
    {
        panel.Appearance.BackColor = Surface;
        panel.Appearance.BorderColor = Border;
        panel.Appearance.Options.UseBackColor = true;
        panel.Appearance.Options.UseBorderColor = true;
        panel.BorderStyle = BorderStyles.NoBorder;
    }
}

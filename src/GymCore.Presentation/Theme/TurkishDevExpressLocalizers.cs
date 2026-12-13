using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Localization;
using GymCore.Presentation.Common;

namespace GymCore.Presentation.Theme;

internal sealed class TurkishGridLocalizer : GridLocalizer
{
    public override string Language => "Türkçe";

    public override string GetLocalizedString(GridStringId id) => id.ToString() switch
    {
        "EmptyGridWindowText" => UiText.Get("DevExpress.Grid.Empty"),
        "GridGroupPanelText" => UiText.Get("DevExpress.Grid.GroupPanel"),
        "MenuColumnClearSorting" => UiText.Get("DevExpress.Grid.ClearSorting"),
        "MenuColumnSortAscending" => UiText.Get("DevExpress.Grid.SortAscending"),
        "MenuColumnSortDescending" => UiText.Get("DevExpress.Grid.SortDescending"),
        "MenuColumnGroup" => UiText.Get("DevExpress.Grid.Group"),
        "MenuColumnUnGroup" => UiText.Get("DevExpress.Grid.Ungroup"),
        "MenuColumnHide" => UiText.Get("DevExpress.Grid.HideColumn"),
        "MenuColumnShowColumns" => UiText.Get("DevExpress.Grid.ShowColumns"),
        "MenuColumnClearFilter" => UiText.Get("DevExpress.Grid.ClearFilter"),
        _ => base.GetLocalizedString(id)
    };
}

internal sealed class TurkishEditorsLocalizer : Localizer
{
    public override string Language => "Türkçe";

    public override string GetLocalizedString(StringId id) => id.ToString() switch
    {
        "OK" or nameof(StringId.XtraMessageBoxOkButtonText) => UiText.Get("Common.Confirm"),
        "Cancel" or nameof(StringId.XtraMessageBoxCancelButtonText) => UiText.Get("Common.Cancel"),
        "Yes" or nameof(StringId.XtraMessageBoxYesButtonText) => UiText.Get("Common.Yes"),
        "No" or nameof(StringId.XtraMessageBoxNoButtonText) => UiText.Get("Common.No"),
        "Apply" => UiText.Get("Common.Apply"),
        "Search" => UiText.Get("Common.Search"),
        "Clear" => UiText.Get("Common.Clear"),
        _ => base.GetLocalizedString(id)
    };
}

using Kadr.App.Localization;
using Kadr.Common.Settings;

namespace Kadr.App.Editor;

/// <summary>Подписи команд редактора для подсказок на панели и списка клавиш в настройках.</summary>
public static class EditorCommandInfo
{
    /// <summary>Ключ ресурса для команды; подпись берётся по нему и меняется вместе с языком.</summary>
    public static string TitleKey(EditorCommand command) => command switch
    {
        EditorCommand.Arrow => Strings.Editor_Tool_Arrow,
        EditorCommand.Line => Strings.Editor_Tool_Line,
        EditorCommand.Pensil => Strings.Editor_Tool_Pensil,
        EditorCommand.Marker => Strings.Editor_Tool_Marker,
        EditorCommand.Rectangle => Strings.Editor_Tool_Rectangle,
        EditorCommand.FilledRectangle => Strings.Editor_Tool_FilledRectangle,
        EditorCommand.Oval => Strings.Editor_Tool_Oval,
        EditorCommand.Text => Strings.Editor_Tool_Text,
        EditorCommand.Number => Strings.Editor_Tool_Number,
        EditorCommand.Blur => Strings.Editor_Tool_Blur,
        EditorCommand.Invert => Strings.Editor_Tool_Invert,
        EditorCommand.ThicknessUp => Strings.Editor_Tool_ThicknessUp,
        EditorCommand.ThicknessDown => Strings.Editor_Tool_ThicknessDown,
        _ => command.ToString(),
    };

    public static string Title(EditorCommand command) => Loc.Str(TitleKey(command));

    /// <summary>Ключ ресурса для элемента панели.</summary>
    public static string TitleKey(EditorPanelItem item) => item switch
    {
        EditorPanelItem.Thickness => Strings.Editor_Toolbar_Thickness,
        EditorPanelItem.Color => Strings.Editor_Panel_Color,
        EditorPanelItem.Undo => Strings.Editor_Panel_Undo,
        EditorPanelItem.Ocr => Strings.Editor_Action_Ocr,
        EditorPanelItem.Copy => Strings.Editor_Panel_Copy,
        EditorPanelItem.Print => Strings.Editor_Panel_Print,
        EditorPanelItem.Save => Strings.Editor_Panel_Save,
        _ => Enum.TryParse<EditorCommand>(item.ToString(), out var command) ? TitleKey(command) : item.ToString(),
    };

    public static string Title(EditorPanelItem item) => Loc.Str(TitleKey(item));

    /// <summary>
    /// Встроенные клавиши редактора: показываются в настройках для справки, переназначить их нельзя.
    /// Первый элемент — ключ подписи, второй — сочетание: либо имена клавиш как есть, либо ключ ресурса.
    /// </summary>
    public static IReadOnlyList<(string ActionKey, string Keys)> FixedKeys { get; } = new[]
    {
        (Strings.Editor_Fixed_Done, "Enter"),
        (Strings.Editor_Fixed_Close, "Esc"),
        (Strings.Editor_Fixed_Copy, "Ctrl+C"),
        (Strings.Editor_Fixed_Save, "Ctrl+S"),
        (Strings.Editor_Panel_Print, "Ctrl+P"),
        (Strings.Editor_Fixed_Undo, "Ctrl+Z / Ctrl+Y"),
        (Strings.Editor_Fixed_SelectAll, "Ctrl+A"),
        (Strings.Editor_Fixed_Delete, "Delete"),
        (Strings.Editor_Fixed_MoveRegion, Strings.Editor_Keys_Arrows),
        (Strings.Editor_Fixed_ResizeRegion, Strings.Editor_Keys_ShiftArrows),
        (Strings.Editor_Toolbar_Thickness, Strings.Editor_Keys_MouseWheel),
    };
}

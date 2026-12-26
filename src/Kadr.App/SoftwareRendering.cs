using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;

namespace Kadr.App;

/// <summary>
/// Рисование процессором, без видеокарты, для простых окон: настроек, меню и панели трея.
///
/// Бывало, что окно открыто и отвечает, а на экране его картинки нет. Похоже на сбой между WPF
/// и видеокартой. Режим задаётся отдельно каждому окну Windows, поэтому редактор поверх экрана
/// остаётся на видеокарте. У всплывающих меню и списков окно своё, режим владельца они не наследуют.
/// </summary>
internal static class SoftwareRendering
{
    /// <summary>Включить для окна. Звать до первого показа, чтобы и первый кадр рисовал процессор.</summary>
    public static void Use(Window window) => window.SourceInitialized += (_, _) => Apply(window);

    /// <summary>Включить для меню. Окно всплывашки создаётся заново, поэтому режим ставится при каждом открытии.</summary>
    public static void Use(ContextMenu menu) => menu.Opened += (_, _) => Apply(menu);

    /// <summary>Включить для выпадающего списка. Повторный вызов безопасен.</summary>
    public static void Use(ComboBox box)
    {
        box.ApplyTemplate();
        if (box.Template?.FindName("PART_Popup", box) is not Popup popup) return;
        popup.Opened -= OnPopupOpened;
        popup.Opened += OnPopupOpened;
    }

    private static void OnPopupOpened(object? sender, EventArgs e)
    {
        if (sender is Popup { Child: { } child }) Apply(child);
    }

    private static void Apply(Visual visual)
    {
        if (PresentationSource.FromVisual(visual) is HwndSource { CompositionTarget: { } target })
            target.RenderMode = RenderMode.SoftwareOnly;
    }
}

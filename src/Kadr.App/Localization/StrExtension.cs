using System.Windows.Data;
using System.Windows.Markup;

namespace Kadr.App.Localization;

/// <summary>
/// Разметочное расширение для подписей в XAML: <c>Content="{loc:Str Settings_General_Autostart}"</c>.
/// Отдаёт привязку к индексатору <see cref="Loc"/>, поэтому при смене языка подпись обновляется сама.
/// </summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class StrExtension : MarkupExtension
{
    public StrExtension() { }

    public StrExtension(string key) => Key = key;

    /// <summary>Ключ строки, как он записан в Strings.resx.</summary>
    [ConstructorArgument("key")]
    public string Key { get; set; } = "";

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var binding = new Binding($"[{Key}]")
        {
            Source = Loc.Instance,
            Mode = BindingMode.OneWay,
        };
        return binding.ProvideValue(serviceProvider);
    }
}

namespace Kadr.App.Localization;

/// <summary>
/// Своя ошибка, у которой есть перевод. Message остаётся техническим и уходит в лог,
/// а пользователь видит строку по ключу <see cref="Key"/> на своём языке.
/// Исключения .NET и Windows такого ключа не имеют: их текст показывается как есть.
/// </summary>
public sealed class LocalizedException : Exception
{
    public LocalizedException(string key, string message, Exception? inner = null) : base(message, inner) => Key = key;

    /// <summary>Ключ строки для пользователя.</summary>
    public string Key { get; }
}

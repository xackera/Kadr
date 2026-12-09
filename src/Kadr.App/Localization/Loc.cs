using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace Kadr.App.Localization;

/// <summary>Коды языков интерфейса. Совпадают со значением ключа "language" в settings.json.</summary>
public static class AppLanguage
{
    /// <summary>Как в системе: язык берётся из культуры Windows.</summary>
    public const string Auto = "auto";

    public const string Russian = "ru";
    public const string English = "en";

    /// <summary>Узбекский, новая латиница 2026 года.</summary>
    public const string Uzbek = "uz";

    /// <summary>Узбекский, кириллица.</summary>
    public const string UzbekCyrillic = "uz-Cyrl";

    /// <summary>Все поддерживаемые коды, кроме <see cref="Auto"/>, в порядке показа в настройках.</summary>
    public static readonly string[] All = { Russian, English, Uzbek, UzbekCyrillic };

    /// <summary>
    /// Название языка на нём самом и в его письме. Не переводится: пользователь ищет глазами
    /// знакомое слово, а не перевод.
    /// </summary>
    public static string NativeName(string code) => code switch
    {
        Russian => "Русский",
        English => "English",
        Uzbek => "Özbekça",
        UzbekCyrillic => "Ўзбекча",
        _ => code,
    };
}

/// <summary>
/// Текущий язык интерфейса и доступ к строкам. Индексатор нужен привязкам XAML
/// (см. <see cref="StrExtension"/>): смена языка поднимает PropertyChanged("Item[]"),
/// и все подписи перерисовываются без перезапуска.
/// </summary>
public sealed class Loc : INotifyPropertyChanged
{
    private static readonly ResourceManager Resources = new("Kadr.App.Localization.Strings", typeof(Loc).Assembly);

    public static Loc Instance { get; } = new();

    private Loc() { }

    /// <summary>Культура, на которой сейчас показан интерфейс.</summary>
    public static CultureInfo Culture { get; private set; } = CultureInfo.CurrentUICulture;

    /// <summary>Код языка из настроек, как он был передан в <see cref="Apply"/>.</summary>
    public static string Language { get; private set; } = AppLanguage.Auto;

    /// <summary>Язык сменился. Для тех, кто собирает подписи в коде: меню трея, уведомления.</summary>
    public static event Action? Changed;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Строка по ключу. Если ключа нет ни в одном файле — возвращается сам ключ, это видно в интерфейсе.</summary>
    public string this[string key] => Resources.GetString(key, Culture) ?? key;

    public static string Str(string key) => Instance[key];

    /// <summary>Строка на заданном языке, независимо от текущего: нужна для сравнения значений по умолчанию.</summary>
    public static string StrIn(string key, CultureInfo culture) => Resources.GetString(key, culture) ?? key;

    public static string Format(string key, params object?[] args) => string.Format(Culture, Instance[key], args);

    /// <summary>
    /// Текст ошибки для пользователя: у своей ошибки берётся её перевод, у чужой — шаблон
    /// <paramref name="fallbackKey"/> с текстом исключения.
    /// </summary>
    public static string Describe(Exception error, string fallbackKey)
        => error is LocalizedException localized ? Str(localized.Key) : Format(fallbackKey, error.Message);

    /// <summary>
    /// Применить язык из настроек. <paramref name="language"/> — "auto" или код из <see cref="AppLanguage.All"/>.
    /// Неизвестное значение равносильно "auto".
    /// </summary>
    public static void Apply(string? language)
    {
        var code = Normalize(language);
        var culture = CultureFor(code);

        Language = code;
        Culture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;

        Instance.PropertyChanged?.Invoke(Instance, new PropertyChangedEventArgs("Item[]"));
        Changed?.Invoke();
    }

    /// <summary>Приводит значение из настроек к известному коду; мусор превращается в "auto".</summary>
    public static string Normalize(string? language)
    {
        if (string.IsNullOrWhiteSpace(language)) return AppLanguage.Auto;
        var code = language.Trim();
        if (string.Equals(code, AppLanguage.Auto, StringComparison.OrdinalIgnoreCase)) return AppLanguage.Auto;
        // Псевдоязык для проверки раскладки: в списке языков его нет, ставится вручную в settings.json.
        if (code.StartsWith("qps-", StringComparison.OrdinalIgnoreCase)) return code;
        foreach (var known in AppLanguage.All)
            if (string.Equals(code, known, StringComparison.OrdinalIgnoreCase)) return known;
        return AppLanguage.Auto;
    }

    /// <summary>Культура для кода языка; для "auto" — по культуре Windows.</summary>
    private static CultureInfo CultureFor(string code) =>
        code == AppLanguage.Auto ? FromSystem(CultureInfo.InstalledUICulture) : new CultureInfo(code);

    /// <summary>
    /// Выбор языка по культуре Windows. Узбекская система получает новую латиницу молча;
    /// кириллица — только если письменность указана явно (uz-Cyrl, uz-Cyrl-UZ).
    /// Незнакомый язык — английский: он нейтральный в ресурсах.
    /// </summary>
    public static CultureInfo FromSystem(CultureInfo system)
    {
        var two = system.TwoLetterISOLanguageName;
        if (two == "ru") return new CultureInfo(AppLanguage.Russian);
        if (two == "uz")
            return system.Name.Contains("Cyrl", StringComparison.OrdinalIgnoreCase)
                ? new CultureInfo(AppLanguage.UzbekCyrillic)
                : new CultureInfo(AppLanguage.Uzbek);
        return new CultureInfo(AppLanguage.English);
    }
}

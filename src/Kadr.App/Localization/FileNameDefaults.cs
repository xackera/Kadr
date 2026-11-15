using System.Globalization;
using Kadr.Common.Files;
using Kadr.Common.Settings;

namespace Kadr.App.Localization;

/// <summary>
/// Имя файла по умолчанию зависит от языка: «Скриншот-…», «Screenshot-…», «Skrinşot-…».
/// При смене языка шаблон заменяется только если пользователь его не менял, то есть он совпадает
/// со значением по умолчанию какого-нибудь из языков. Свой шаблон остаётся как есть.
/// </summary>
internal static class FileNameDefaults
{
    /// <summary>Поставить начало имени для текущего языка и, если нужно, обновить шаблоны в настройках.</summary>
    public static void Apply(SettingsStore store)
    {
        var screenshotDefaults = KnownDefaults(Strings.FileName_ScreenshotPrefix);
        var videoDefaults = KnownDefaults(Strings.FileName_VideoPrefix);

        FileNameTemplate.ScreenshotPrefix = Loc.Str(Strings.FileName_ScreenshotPrefix);
        FileNameTemplate.VideoPrefix = Loc.Str(Strings.FileName_VideoPrefix);

        var screenshot = FileNameTemplate.DefaultScreenshot;
        var video = FileNameTemplate.DefaultVideo;
        var current = store.Current;

        var changeScreenshot = current.ScreenshotFileNameTemplate != screenshot && screenshotDefaults.Contains(current.ScreenshotFileNameTemplate);
        var changeVideo = current.VideoFileNameTemplate != video && videoDefaults.Contains(current.VideoFileNameTemplate);
        if (!changeScreenshot && !changeVideo) return;

        store.Update(s =>
        {
            if (changeScreenshot) s.ScreenshotFileNameTemplate = screenshot;
            if (changeVideo) s.VideoFileNameTemplate = video;
        });
    }

    /// <summary>Шаблоны по умолчанию на всех языках: по ним и узнаём, что пользователь шаблон не трогал.</summary>
    private static HashSet<string> KnownDefaults(string prefixKey)
    {
        var set = new HashSet<string>(StringComparer.Ordinal) { FileNameTemplate.DefaultFor(Loc.StrIn(prefixKey, CultureInfo.InvariantCulture)) };
        foreach (var code in AppLanguage.All)
            set.Add(FileNameTemplate.DefaultFor(Loc.StrIn(prefixKey, new CultureInfo(code))));
        return set;
    }
}

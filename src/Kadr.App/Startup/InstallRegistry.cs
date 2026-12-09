using System.Linq;
using Kadr.App.Localization;
using Microsoft.Win32;

namespace Kadr.App.Startup;

/// <summary>
/// Ключ, который пишет установщик: по нему программа отличает установленную копию от портативной
/// и узнаёт язык, выбранный при установке. Портативная копия ключа не имеет, поэтому null — норма.
/// </summary>
public static class InstallRegistry
{
    private const string Key = @"Software\Mike Alimov\Kadr";

    public static object? Read(string name)
    {
        try
        {
            using var key = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64).OpenSubKey(Key);
            return key?.GetValue(name);
        }
        catch { return null; }
    }

    /// <summary>
    /// Язык, выбранный в установщике, или null, если выбран «как в Windows», копия портативная
    /// либо значение незнакомое. Нужен только при первом запуске, пока настроек ещё нет.
    /// </summary>
    public static string? SetupLanguage()
    {
        var value = (Read("SetupLanguage") as string)?.Trim();
        return value is not null && AppLanguage.All.Contains(value) ? value : null;
    }
}

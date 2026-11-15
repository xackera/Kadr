using System.IO;
using System.Windows;
using System.Windows.Controls;
using H.NotifyIcon;
using H.NotifyIcon.Core;
using Kadr.Common.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using Kadr.App.Localization;

namespace Kadr.App.Services;

/// <summary>Иконка в трее, контекстное меню, действие по левому клику, смена иконки при записи и смене темы панели задач.</summary>
public sealed class TrayService : IDisposable
{
    private readonly SettingsStore _store;
    private readonly OperationState _state;
    private readonly IServiceProvider _services;
    private readonly ILogger<TrayService> _logger;

    private TaskbarIcon? _icon;
    private MenuItem? _miScreenshot, _miVideo, _miScroll, _miSilent, _miUpdate;
    private bool _lastRecording;
    private bool _lastLight;

    public TrayService(SettingsStore store, OperationState state, IServiceProvider services, ILogger<TrayService> logger)
    {
        _store = store;
        _state = state;
        _services = services;
        _logger = logger;
    }

    public TaskbarIcon Icon => _icon ?? throw new InvalidOperationException("Трей не инициализирован");

    private AppCommands Commands => _services.GetRequiredService<AppCommands>();
    private UpdateService Updates => _services.GetRequiredService<UpdateService>();

    public void Initialize()
    {
        _icon = new TaskbarIcon
        {
            ToolTipText = "Kadr",
            NoLeftClickDelay = true,
            MenuActivation = PopupActivationMode.RightClick,
            ContextMenu = BuildMenu(),
        };
        UpdateIcon(force: true);
        _icon.TrayLeftMouseUp += (_, _) => OnLeftClick();
        _icon.ForceCreate();

        _state.Changed += () => Application.Current?.Dispatcher.BeginInvoke(() => UpdateIcon(false));
        _store.Changed += (_, _) => Application.Current?.Dispatcher.BeginInvoke(RefreshMenu);
        Updates.AvailableChanged += RefreshMenu;
        Loc.Changed += () => Application.Current?.Dispatcher.BeginInvoke(RefreshMenu);
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        _logger.LogInformation("Иконка в трее создана");
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.General)
            Application.Current?.Dispatcher.BeginInvoke(() => UpdateIcon(false));
    }

    private ContextMenu BuildMenu()
    {
        var menu = new ContextMenu();
        _miScreenshot = Item(Strings.Tray_Panel_Screenshot, () => Commands.ScreenshotRegion());
        _miVideo = Item(Strings.Tray_Panel_Video, () => Commands.ToggleVideo());
        _miScroll = Item(Strings.Settings_TrayAction_ScrollingCapture, () => Commands.ScrollingCapture());
        _miSilent = new MenuItem { Header = Loc.Str(Strings.Tray_Menu_SilentMode), Tag = Strings.Tray_Menu_SilentMode, IsCheckable = true };
        _miSilent.Click += (_, _) => _store.Update(s => s.SilentMode = _miSilent.IsChecked);

        menu.Items.Add(_miScreenshot);
        menu.Items.Add(_miVideo);
        menu.Items.Add(_miScroll);
        menu.Items.Add(new Separator());
        menu.Items.Add(_miSilent);
        menu.Items.Add(new Separator());
        _miUpdate = Item("", () => Updates.ShowWindow());
        _miUpdate.FontWeight = FontWeights.SemiBold;
        _miUpdate.Visibility = Visibility.Collapsed;
        menu.Items.Add(_miUpdate);
        menu.Items.Add(Item(Strings.Tray_Menu_CheckUpdates, () => _ = Updates.CheckAsync(manual: true)));
        menu.Items.Add(Item(Strings.Tray_Menu_Settings, () => Commands.ShowSettings()));
        menu.Items.Add(Item(Strings.Tray_Menu_About, () => Commands.ShowSettings(SettingsTab.About)));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item(Strings.Tray_Menu_Exit, () => Commands.Exit()));
        RefreshMenu();
        return menu;

        // Ключ ресурса остаётся в Tag: по нему подписи пересобираются при смене языка.
        static MenuItem Item(string resourceKey, Action action)
        {
            var mi = new MenuItem { Header = Loc.Str(resourceKey), Tag = resourceKey };
            mi.Click += (_, _) => action();
            return mi;
        }
    }

    private void RefreshMenu()
    {
        var s = _store.Current;
        if (_miScreenshot != null) _miScreenshot.InputGestureText = s.HotkeyRegionScreenshot.ToString();
        if (_miVideo != null) _miVideo.InputGestureText = s.HotkeyVideoRecording.ToString();
        if (_miSilent != null) _miSilent.IsChecked = s.SilentMode;
        foreach (var item in _icon?.ContextMenu?.Items.OfType<MenuItem>() ?? Enumerable.Empty<MenuItem>())
            if (item.Tag is string key) item.Header = Loc.Str(key);
        if (_miUpdate != null)
        {
            var available = Updates.Available;
            _miUpdate.Header = available is null ? "" : Loc.Format(Strings.Tray_Menu_InstallVersion, available.Version);
            _miUpdate.Visibility = available is null ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    private void OnLeftClick()
    {
        try
        {
            if (_state.IsRecording) { Commands.StopVideo(); return; }
            switch (_store.Current.TrayLeftClickAction)
            {
                case TrayClickAction.MakeRegionScreenshot: Commands.ScreenshotRegion(); break;
                case TrayClickAction.RecordVideo: Commands.ToggleVideo(); break;
                case TrayClickAction.MakeScrollingCapture: Commands.ScrollingCapture(); break;
                default: Commands.ShowTrayPanel(); break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка обработки клика по иконке трея");
        }
    }

    private void UpdateIcon(bool force)
    {
        if (_icon is null) return;
        bool recording = _state.IsRecording;
        bool light = IsLightTaskbar();
        if (!force && recording == _lastRecording && light == _lastLight) return;
        _lastRecording = recording;
        _lastLight = light;
        var name = recording ? "kadr-rec.ico" : light ? "kadr-tray-dark.ico" : "kadr-tray.ico";
        try
        {
            var old = _icon.Icon;
            _icon.Icon = LoadIcon(name);
            old?.Dispose();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Не удалось загрузить иконку {Name}", name);
        }
    }

    public static System.Drawing.Icon LoadIcon(string fileName)
    {
        var uri = new Uri($"pack://application:,,,/Assets/{fileName}", UriKind.Absolute);
        using Stream stream = Application.GetResourceStream(uri)!.Stream;
        return new System.Drawing.Icon(stream);
    }

    private static bool IsLightTaskbar()
    {
        try
        {
            return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "SystemUsesLightTheme", 0) is int i && i == 1;
        }
        catch { return false; }
    }

    public void Dispose()
    {
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        _icon?.Dispose();
        _icon = null;
    }
}

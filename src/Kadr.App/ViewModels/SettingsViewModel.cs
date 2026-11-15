using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kadr.App.Editor;
using Kadr.App.Localization;
using Kadr.App.Services;
using Kadr.App.Startup;
using Kadr.Common.Files;
using Kadr.Common.Hotkeys;
using Kadr.Common.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace Kadr.App.ViewModels;

/// <summary>Пункт выпадающего списка без типа значения: нужен, чтобы обновить подписи при смене языка.</summary>
public abstract class Option : ObservableObject
{
    /// <summary>Подпись, видимая в списке.</summary>
    public abstract string Value { get; }

    /// <summary>Перечитать подпись из ресурсов. Для подписей, заданных текстом, ничего не делает.</summary>
    public abstract void Refresh();
}

/// <summary>
/// Пункт списка: значение <paramref name="Key"/> и подпись. Подпись либо задана текстом
/// (имя устройства, «PNG», число), либо берётся из ресурсов по ключу и меняется вместе с языком.
/// </summary>
public sealed class Option<T> : Option
{
    private readonly string _text;
    private readonly string? _resourceKey;

    public Option(T key, string text)
    {
        Key = key;
        _text = text;
    }

    private Option(T key, string resourceKey, bool fromResources)
    {
        Key = key;
        _text = "";
        _resourceKey = resourceKey;
    }

    /// <summary>Пункт с подписью из Strings.resx.</summary>
    public static Option<T> Res(T key, string resourceKey) => new(key, resourceKey, true);

    public T Key { get; }

    public override string Value => _resourceKey is null ? _text : Loc.Str(_resourceKey);

    public override void Refresh()
    {
        if (_resourceKey is not null) OnPropertyChanged(nameof(Value));
    }
}

/// <summary>Строка справочника встроенных клавиш: и подпись, и сочетание берутся из ресурсов.</summary>
public sealed class FixedKeyRow : ObservableObject
{
    private readonly string _titleKey;
    private readonly string _keysKey;

    public FixedKeyRow(string titleKey, string keysKey)
    {
        _titleKey = titleKey;
        _keysKey = keysKey;
    }

    public string Title => Loc.Str(_titleKey);

    /// <summary>Сочетание: имена клавиш вроде Ctrl+C возвращаются как есть, ключ ресурса — переведённым.</summary>
    public string Keys => Loc.Str(_keysKey);

    public void Refresh()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Keys));
    }
}

/// <summary>Строка списка клавиш редактора: подпись команды и её сочетание; изменения проверяет модель настроек.</summary>
public sealed class EditorKeyRow : ObservableObject
{
    private readonly SettingsViewModel _owner;

    public EditorKeyRow(SettingsViewModel owner, EditorCommand command)
    {
        _owner = owner;
        Command = command;
    }

    public EditorCommand Command { get; }
    public string Title => EditorCommandInfo.Title(Command);
    public Hotkey Hotkey { get => _owner.GetEditorKey(Command); set => _owner.SetEditorKey(this, value); }

    /// <summary>Команда доступна: её элемент не скрыт в настройках панелей.</summary>
    public bool IsActive => _owner.IsCommandActive(Command);

    public void Refresh()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Hotkey));
        OnPropertyChanged(nameof(IsActive));
    }
}

/// <summary>Галочка «показывать» для элемента панели редактора.</summary>
public sealed class PanelItemRow : ObservableObject
{
    private readonly SettingsViewModel _owner;

    public PanelItemRow(SettingsViewModel owner, EditorPanelItem item)
    {
        _owner = owner;
        Item = item;
    }

    public EditorPanelItem Item { get; }
    public string Title => EditorCommandInfo.Title(Item);
    public bool IsVisible { get => _owner.IsPanelItemVisible(Item); set => _owner.SetPanelItemVisible(this, value); }

    public void Refresh()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(IsVisible));
    }
}

/// <summary>Модель окна настроек: каждое свойство читает текущие настройки и сохраняет их сразу при изменении.</summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsStore _store;
    private readonly AppPaths _paths;
    private readonly NotificationService _notify;
    private readonly ILogger<SettingsViewModel> _logger;

    private readonly UpdateService _updates;

    public SettingsViewModel(SettingsStore store, AppPaths paths, NotificationService notify, UpdateService updates, ILogger<SettingsViewModel> logger)
    {
        _updates = updates;
        _store = store;
        _paths = paths;
        _notify = notify;
        _logger = logger;
        EditorKeyRows = EditorKeys.All.Select(c => new EditorKeyRow(this, c)).ToList();
        ToolbarPanelItems = EditorPanel.ToolbarItems.Select(i => new PanelItemRow(this, i)).ToList();
        ActionPanelItems = EditorPanel.ActionItems.Select(i => new PanelItemRow(this, i)).ToList();
    }

    private AppSettings S => _store.Current;

    private void Set<T>(T value, Action<AppSettings, T> apply, [CallerMemberName] string? name = null)
    {
        _store.Update(s => apply(s, value));
        OnPropertyChanged(name);
    }

    // ---- Списки для выпадающих меню

    public IReadOnlyList<Option<string>> Languages { get; } =
        new[] { Option<string>.Res(AppLanguage.Auto, Strings.Settings_Language_Auto) }
            .Concat(AppLanguage.All.Select(c => new Option<string>(c, AppLanguage.NativeName(c))))
            .ToList();

    public IReadOnlyList<Option<TrayClickAction>> TrayActions { get; } = new[]
    {
        Option<TrayClickAction>.Res(TrayClickAction.ShowPanel, Strings.Settings_TrayAction_ShowPanel),
        Option<TrayClickAction>.Res(TrayClickAction.MakeRegionScreenshot, Strings.Settings_TrayAction_RegionScreenshot),
        Option<TrayClickAction>.Res(TrayClickAction.RecordVideo, Strings.Settings_TrayAction_RecordVideo),
        Option<TrayClickAction>.Res(TrayClickAction.MakeScrollingCapture, Strings.Settings_TrayAction_ScrollingCapture),
    };

    public IReadOnlyList<Option<ActiveMonitorSource>> ActiveMonitorSources { get; } = new[]
    {
        Option<ActiveMonitorSource>.Res(ActiveMonitorSource.ActiveWindow, Strings.Settings_MonitorSource_ActiveWindow),
        Option<ActiveMonitorSource>.Res(ActiveMonitorSource.Cursor, Strings.Settings_MonitorSource_Cursor),
    };

    public IReadOnlyList<Option<ScreenshotFileType>> FileTypes { get; } = new[]
    {
        new Option<ScreenshotFileType>(ScreenshotFileType.Png, "PNG"),
        new Option<ScreenshotFileType>(ScreenshotFileType.Jpeg, "JPEG"),
    };

    public IReadOnlyList<Option<int>> JpegQualities { get; } = AppSettings.JpegQualityLevels.Select(q => new Option<int>(q, q.ToString())).ToList();

    public IReadOnlyList<Option<EditorDefaultElement>> EditorDefaults { get; } = new[]
    {
        Option<EditorDefaultElement>.Res(EditorDefaultElement.None, Strings.Settings_EditorDefault_None),
        Option<EditorDefaultElement>.Res(EditorDefaultElement.Arrow, Strings.Editor_Tool_Arrow),
        Option<EditorDefaultElement>.Res(EditorDefaultElement.LastUsed, Strings.Settings_EditorDefault_LastUsed),
    };

    public IReadOnlyList<Option<VideoQualityLevel>> VideoQualities { get; } = new[]
    {
        Option<VideoQualityLevel>.Res(VideoQualityLevel.SD, Strings.Settings_VideoQuality_SD),
        Option<VideoQualityLevel>.Res(VideoQualityLevel.HD, Strings.Settings_VideoQuality_HD),
        Option<VideoQualityLevel>.Res(VideoQualityLevel.FullHD, Strings.Settings_VideoQuality_FullHD),
        Option<VideoQualityLevel>.Res(VideoQualityLevel.FullHD60fps, Strings.Settings_VideoQuality_FullHD60),
        Option<VideoQualityLevel>.Res(VideoQualityLevel.UHD4K, Strings.Settings_VideoQuality_UHD4K),
    };

    // ---- Общие

    public bool AutostartOn
    {
        get => S.AutostartOn;
        set
        {
            try
            {
                AutostartService.Apply(value);
                Set(value, (s, v) => s.AutostartOn = v);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Не удалось изменить автозапуск");
                _notify.Error(Loc.Format(Strings.Notify_AutostartFailed, ex.Message));
                Set(false, (s, v) => s.AutostartOn = v);
            }
        }
    }

    public bool SilentMode { get => S.SilentMode; set => Set(value, (s, v) => s.SilentMode = v); }

    /// <summary>Язык интерфейса: "auto" или код из AppLanguage. Применяется сразу, без перезапуска.</summary>
    public string Language
    {
        get => Loc.Normalize(S.Language);
        set
        {
            Set(value, (s, v) => s.Language = v);
            Loc.Apply(value);
            FileNameDefaults.Apply(_store);
            RefreshLanguage();
        }
    }

    /// <summary>Перечитать подписи, собранные в модели: списки и строки, склеенные в коде.</summary>
    private void RefreshLanguage()
    {
        foreach (var option in Languages) option.Refresh();
        foreach (var option in TrayActions) option.Refresh();
        foreach (var option in ActiveMonitorSources) option.Refresh();
        foreach (var option in EditorDefaults) option.Refresh();
        foreach (var option in VideoQualities) option.Refresh();
        foreach (var option in MicrophoneDevices) option.Refresh();
        foreach (var option in SystemAudioDevices) option.Refresh();
        foreach (var option in CameraDevices) option.Refresh();
        foreach (var row in EditorKeyRows) row.Refresh();
        foreach (var row in ToolbarPanelItems) row.Refresh();
        foreach (var row in ActionPanelItems) row.Refresh();
        foreach (var row in FixedEditorKeys) row.Refresh();
        OnPropertyChanged(nameof(LastUpdateCheckText));
        OnPropertyChanged(nameof(TemplatePreview));
        OnPropertyChanged(nameof(ShutterSoundDisplay));
        OnPropertyChanged(nameof(RecordStartSoundDisplay));
        OnPropertyChanged(nameof(RecordStopSoundDisplay));
        OnPropertyChanged(nameof(ScreenshotFileNameTemplate));
        OnPropertyChanged(nameof(VideoFileNameTemplate));
    }
    public TrayClickAction TrayLeftClickAction { get => S.TrayLeftClickAction; set => Set(value, (s, v) => s.TrayLeftClickAction = v); }

    // ---- Обновления

    public bool CheckForUpdates { get => S.CheckForUpdates; set => Set(value, (s, v) => s.CheckForUpdates = v); }

    public string LastUpdateCheckText => S.UpdateLastCheck is { } t
        ? Loc.Format(Strings.Settings_General_LastCheck, t.ToLocalTime().ToString("dd.MM.yyyy HH:mm"), UpdateService.CurrentVersion)
        : Loc.Format(Strings.Settings_General_NeverChecked, UpdateService.CurrentVersion);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCheckUpdates))]
    private bool _isCheckingUpdates;

    public bool CanCheckUpdates => !IsCheckingUpdates;

    [RelayCommand]
    private async Task CheckUpdatesNow()
    {
        IsCheckingUpdates = true;
        try { await _updates.CheckAsync(manual: true); }
        finally
        {
            IsCheckingUpdates = false;
            OnPropertyChanged(nameof(LastUpdateCheckText));
        }
    }

    // ---- Горячие клавиши

    public Hotkey HotkeyRegion { get => S.HotkeyRegionScreenshot; set => SetHotkey(value, (s, v) => s.HotkeyRegionScreenshot = v); }
    public Hotkey HotkeyActiveWindow { get => S.HotkeyActiveWindowScreenshot; set => SetHotkey(value, (s, v) => s.HotkeyActiveWindowScreenshot = v); }
    public Hotkey HotkeyActiveMonitor { get => S.HotkeyActiveMonitorScreenshot; set => SetHotkey(value, (s, v) => s.HotkeyActiveMonitorScreenshot = v); }
    public Hotkey HotkeyDesktop { get => S.HotkeyDesktopScreenshot; set => SetHotkey(value, (s, v) => s.HotkeyDesktopScreenshot = v); }
    public Hotkey HotkeyVideo { get => S.HotkeyVideoRecording; set => SetHotkey(value, (s, v) => s.HotkeyVideoRecording = v); }
    public Hotkey HotkeyPause { get => S.HotkeyVideoPause; set => SetHotkey(value, (s, v) => s.HotkeyVideoPause = v); }
    public bool UseMouseButtonsForScreenshot { get => S.UseMouseButtonsForScreenshot; set => Set(value, (s, v) => s.UseMouseButtonsForScreenshot = v); }
    public bool UseMouseButtonsForVideo { get => S.UseMouseButtonsForVideo; set => Set(value, (s, v) => s.UseMouseButtonsForVideo = v); }

    /// <summary>Windows отдаёт PrtScr «Ножницам». Kadr перехватывает клавишу раньше, но перехват можно и отключить.</summary>
    public bool PrintScreenTakenBySystem => WindowsKeyboardSettings.PrintScreenOpensSnippingTool();

    [RelayCommand]
    private void DisableSystemPrintScreen()
    {
        try
        {
            WindowsKeyboardSettings.DisablePrintScreenForSnipping();
            _logger.LogInformation("Системный перехват PrtScr отключён");
            _notify.Info(Loc.Str(Strings.Notify_PrtScrDisabled));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Не удалось отключить перехват PrtScr");
            _notify.Error(Loc.Format(Strings.Notify_WindowsSettingFailed, ex.Message));
        }
        OnPropertyChanged(nameof(PrintScreenTakenBySystem));
    }

    private void SetHotkey(Hotkey value, Action<AppSettings, Hotkey> apply, [CallerMemberName] string? name = null)
    {
        if (!value.IsEmpty)
        {
            if (EditorCommandFor(value) is { } editorCommand)
            {
                _notify.Warning(Loc.Format(Strings.Hotkey_TakenByEditor, value, EditorCommandInfo.Title(editorCommand)));
                OnPropertyChanged(name);
                return;
            }
            var all = new[] { S.HotkeyRegionScreenshot, S.HotkeyActiveWindowScreenshot, S.HotkeyActiveMonitorScreenshot,
                              S.HotkeyDesktopScreenshot, S.HotkeyVideoRecording, S.HotkeyVideoPause };
            var probe = S.Clone(); apply(probe, Hotkey.Empty);
            var others = new[] { probe.HotkeyRegionScreenshot, probe.HotkeyActiveWindowScreenshot, probe.HotkeyActiveMonitorScreenshot,
                                 probe.HotkeyDesktopScreenshot, probe.HotkeyVideoRecording, probe.HotkeyVideoPause };
            if (others.Contains(value))
            {
                _notify.Warning(Loc.Format(Strings.Hotkey_TakenByOther, value));
                OnPropertyChanged(name);
                return;
            }
        }
        Set(value, apply, name);
    }

    // ---- Клавиши редактора

    public IReadOnlyList<EditorKeyRow> EditorKeyRows { get; }

    public IReadOnlyList<FixedKeyRow> FixedEditorKeys { get; } =
        EditorCommandInfo.FixedKeys.Select(k => new FixedKeyRow(k.ActionKey, k.Keys)).ToList();

    internal Hotkey GetEditorKey(EditorCommand command) => EditorKeys.Get(S, command);

    private IEnumerable<Hotkey> GlobalHotkeys() => new[]
    {
        S.HotkeyRegionScreenshot, S.HotkeyActiveWindowScreenshot, S.HotkeyActiveMonitorScreenshot,
        S.HotkeyDesktopScreenshot, S.HotkeyVideoRecording, S.HotkeyVideoPause,
    };

    private EditorCommand? EditorCommandFor(Hotkey key, EditorCommand? except = null)
    {
        foreach (var command in EditorKeys.All)
            if (command != except && EditorKeys.Get(S, command) == key) return command;
        return null;
    }

    internal void SetEditorKey(EditorKeyRow row, Hotkey value)
    {
        if (!value.IsEmpty)
        {
            string? problem = null;
            if (EditorKeys.IsReserved(value)) problem = Loc.Str(Strings.Hotkey_Problem_Reserved);
            else if (!EditorKeys.IsAssignable(value)) problem = Loc.Str(Strings.Hotkey_Problem_NotAssignable);
            else if (GlobalHotkeys().Contains(value)) problem = Loc.Str(Strings.Hotkey_Problem_GlobalHotkey);
            else if (EditorCommandFor(value, row.Command) is { } other) problem = Loc.Format(Strings.Hotkey_Problem_Assigned, EditorCommandInfo.Title(other));
            if (problem is not null)
            {
                _notify.Warning(Loc.Format(Strings.Hotkey_ProblemMessage, value, problem));
                row.Refresh();
                return;
            }
        }
        // Словарь заменяется целиком: старый снимок настроек в событии Changed не должен меняться вместе с новым.
        var map = new Dictionary<string, Hotkey>(S.EditorHotkeys) { [row.Command.ToString()] = value };
        _store.Update(s => s.EditorHotkeys = map);
        row.Refresh();
    }

    internal bool IsCommandActive(EditorCommand command)
        => EditorPanel.ItemOf(command) is not { } item || !EditorPanel.IsHidden(S, item);

    // ---- Состав панелей редактора

    public IReadOnlyList<PanelItemRow> ToolbarPanelItems { get; }
    public IReadOnlyList<PanelItemRow> ActionPanelItems { get; }

    internal bool IsPanelItemVisible(EditorPanelItem item) => !EditorPanel.IsHidden(S, item);

    internal void SetPanelItemVisible(PanelItemRow row, bool visible)
    {
        // Список заменяется целиком, как и словарь клавиш: старый снимок настроек не должен меняться.
        var hidden = S.EditorHiddenItems.Where(n => n != row.Item.ToString()).ToList();
        if (!visible) hidden.Add(row.Item.ToString());
        _store.Update(s => s.EditorHiddenItems = hidden);
        row.Refresh();
        foreach (var keyRow in EditorKeyRows) keyRow.Refresh();
    }

    [RelayCommand]
    private void ShowAllPanelItems()
    {
        _store.Update(s => s.EditorHiddenItems = new List<string>());
        foreach (var row in ToolbarPanelItems.Concat(ActionPanelItems)) row.Refresh();
        foreach (var keyRow in EditorKeyRows) keyRow.Refresh();
    }

    [RelayCommand]
    private void ResetEditorKeys()
    {
        _store.Update(s => s.EditorHotkeys = new Dictionary<string, Hotkey>());
        foreach (var row in EditorKeyRows) row.Refresh();
    }

    // ---- Скриншоты

    public bool SaveToFile
    {
        get => S.StorageType != StorageType.Clipboard;
        set => SetStorage(value, CopyToClipboard);
    }

    public bool CopyToClipboard
    {
        get => S.StorageType != StorageType.File;
        set => SetStorage(SaveToFile, value);
    }

    private void SetStorage(bool file, bool clipboard)
    {
        var type = file && clipboard ? StorageType.FileAndClipboard : file ? StorageType.File : StorageType.Clipboard;
        _store.Update(s => s.StorageType = type);
        OnPropertyChanged(nameof(SaveToFile));
        OnPropertyChanged(nameof(CopyToClipboard));
    }

    public string ScreenshotsPath { get => S.ScreenshotsPath; set => Set(value, (s, v) => s.ScreenshotsPath = v); }

    public string ScreenshotFileNameTemplate
    {
        get => S.ScreenshotFileNameTemplate;
        set
        {
            var error = FileNameTemplate.Validate(value);
            TemplateError = error is null ? "" : DescribeTemplateError(error.Value);
            if (error is null) Set(value, (s, v) => s.ScreenshotFileNameTemplate = v);
            else OnPropertyChanged();
        }
    }

    [ObservableProperty] private string _templateError = "";

    private static string DescribeTemplateError(TemplateError error) => error.Problem switch
    {
        TemplateProblem.InvalidChar => Loc.Format(Strings.Template_InvalidChar, error.Character),
        _ => Loc.Str(Strings.Template_Empty),
    };

    public string TemplatePreview => FileNameTemplate.Resolve(S.ScreenshotFileNameTemplate, DateTime.Now, Loc.Str(Strings.Settings_TemplatePreview_WindowTitle), 1)
                                     + (S.ScreenshotFileType == ScreenshotFileType.Jpeg ? ".jpg" : ".png");

    public ScreenshotFileType ScreenshotFileType
    {
        get => S.ScreenshotFileType;
        set { Set(value, (s, v) => s.ScreenshotFileType = v); OnPropertyChanged(nameof(IsJpeg)); OnPropertyChanged(nameof(TemplatePreview)); }
    }

    public bool IsJpeg => S.ScreenshotFileType == ScreenshotFileType.Jpeg;
    public int JpegQuality { get => S.JpegQuality; set => Set(value, (s, v) => s.JpegQuality = v); }
    public bool CaptureCursor { get => S.CaptureCursor; set => Set(value, (s, v) => s.CaptureCursor = v); }
    public ActiveMonitorSource ActiveMonitorSource { get => S.ActiveMonitorSource; set => Set(value, (s, v) => s.ActiveMonitorSource = v); }
    public bool UsePreviouslySelectedRegion { get => S.UsePreviouslySelectedRegion; set => Set(value, (s, v) => s.UsePreviouslySelectedRegion = v); }
    public bool PlaySound { get => S.PlaySound; set => Set(value, (s, v) => s.PlaySound = v); }

    // ---- Свои файлы звуков (.wav). Пусто — встроенный звук.

    public string ShutterSoundDisplay => Describe(S.SoundShutterPath);
    public string RecordStartSoundDisplay => Describe(S.SoundRecordStartPath);
    public string RecordStopSoundDisplay => Describe(S.SoundRecordStopPath);

    private static string Describe(string? path)
        => string.IsNullOrWhiteSpace(path) ? Loc.Str(Strings.Settings_Sound_BuiltIn)
           : File.Exists(path) ? Path.GetFileName(path)
           : Path.GetFileName(path) + Loc.Str(Strings.Settings_Sound_NotFound);

    private string GetSoundPath(string kind) => kind switch
    {
        "start" => S.SoundRecordStartPath,
        "stop" => S.SoundRecordStopPath,
        _ => S.SoundShutterPath,
    };

    private void SetSoundPath(string kind, string value)
    {
        _store.Update(s =>
        {
            switch (kind)
            {
                case "start": s.SoundRecordStartPath = value; break;
                case "stop": s.SoundRecordStopPath = value; break;
                default: s.SoundShutterPath = value; break;
            }
        });
        OnPropertyChanged(nameof(ShutterSoundDisplay));
        OnPropertyChanged(nameof(RecordStartSoundDisplay));
        OnPropertyChanged(nameof(RecordStopSoundDisplay));
    }

    [RelayCommand]
    private void BrowseSound(string kind)
    {
        var dlg = new OpenFileDialog
        {
            Title = Loc.Str(Strings.Settings_Sound_DialogTitle),
            Filter = Loc.Str(Strings.Settings_Sound_Filter),
            CheckFileExists = true,
        };
        var current = GetSoundPath(kind);
        if (!string.IsNullOrWhiteSpace(current) && File.Exists(current)) dlg.FileName = current;
        if (dlg.ShowDialog() == true) SetSoundPath(kind, dlg.FileName);
    }

    [RelayCommand]
    private void ClearSound(string kind) => SetSoundPath(kind, "");

    [RelayCommand]
    private void TestSound(string kind)
    {
        var path = GetSoundPath(kind);
        switch (kind)
        {
            case "start": SoundService.PlayRecordStart(path); break;
            case "stop": SoundService.PlayRecordStop(path); break;
            default: SoundService.PlayShutter(path); break;
        }
    }
    public bool OpenFileAfterSave { get => S.OpenFileAfterSave; set => Set(value, (s, v) => s.OpenFileAfterSave = v); }
    public bool ShowEditor { get => S.ShowEditor; set => Set(value, (s, v) => s.ShowEditor = v); }
    public EditorDefaultElement EditorDefaultElement { get => S.EditorDefaultElement; set => Set(value, (s, v) => s.EditorDefaultElement = v); }
    public bool DrawObjectShadows { get => S.DrawObjectShadows; set => Set(value, (s, v) => s.DrawObjectShadows = v); }
    public int OverlayDimPercent { get => S.OverlayDimPercent; set => Set(Math.Clamp(value, 0, 90), (s, v) => s.OverlayDimPercent = v); }

    // ---- Видео

    public IReadOnlyList<Option<string>> MicrophoneDevices { get; } = BuildAudioList(input: true);
    public IReadOnlyList<Option<string>> SystemAudioDevices { get; } = BuildAudioList(input: false);

    private static IReadOnlyList<Option<string>> BuildAudioList(bool input)
    {
        var list = new List<Option<string>>
        {
            Option<string>.Res(AppSettings.NoSound, input ? Strings.Settings_Audio_NoMic : Strings.Settings_Audio_NoSystem),
            input
                ? Option<string>.Res(AppSettings.DefaultCommunications, Strings.Settings_Audio_DefaultMic)
                : Option<string>.Res(AppSettings.DefaultConsole, Strings.Settings_Audio_DefaultOutput),
        };
        foreach (var d in Kadr.Recording.AudioDevices.List(input)) list.Add(new Option<string>(d.Id, d.Name));
        return list;
    }

    public IReadOnlyList<Option<string>> CameraDevices { get; } = BuildCameraList();

    private static IReadOnlyList<Option<string>> BuildCameraList()
    {
        var list = new List<Option<string>> { Option<string>.Res(AppSettings.NoCamera, Strings.Settings_Camera_None) };
        var cams = CameraCapture.List();
        if (cams.Count > 0) list.Add(Option<string>.Res(AppSettings.DefaultCamera, Strings.Settings_Camera_Default));
        foreach (var c in cams) list.Add(new Option<string>(c.Id, c.Name));
        return list;
    }

    public string CameraDeviceId
    {
        get => CameraDevices.Any(o => o.Key == S.CameraDeviceId) ? S.CameraDeviceId : AppSettings.NoCamera;
        set => Set(value, (s, v) => s.CameraDeviceId = v);
    }

    public string InputAudioDeviceId
    {
        get => MicrophoneDevices.Any(o => o.Key == S.InputAudioDeviceId) ? S.InputAudioDeviceId : AppSettings.DefaultCommunications;
        set => Set(value, (s, v) => s.InputAudioDeviceId = v);
    }

    public string OutputAudioDeviceId
    {
        get => SystemAudioDevices.Any(o => o.Key == S.OutputAudioDeviceId) ? S.OutputAudioDeviceId : AppSettings.DefaultConsole;
        set => Set(value, (s, v) => s.OutputAudioDeviceId = v);
    }

    public string VideoSavePath { get => S.VideoSavePath; set => Set(value, (s, v) => s.VideoSavePath = v); }
    public string VideoFileNameTemplate
    {
        get => S.VideoFileNameTemplate;
        set { if (FileNameTemplate.Validate(value) is null) Set(value, (s, v) => s.VideoFileNameTemplate = v); else OnPropertyChanged(); }
    }
    public VideoQualityLevel VideoQualityLevel { get => S.VideoQualityLevel; set => Set(value, (s, v) => s.VideoQualityLevel = v); }
    public bool CaptureCursorVideo { get => S.CaptureCursorVideo; set => Set(value, (s, v) => s.CaptureCursorVideo = v); }
    public bool HighlightMousePointer { get => S.HighlightMousePointer; set => Set(value, (s, v) => s.HighlightMousePointer = v); }
    public bool HighlightMouseClicks { get => S.HighlightMouseClicks; set => Set(value, (s, v) => s.HighlightMouseClicks = v); }
    public bool ShowVideoControlPanel { get => S.ShowVideoControlPanel; set => Set(value, (s, v) => s.ShowVideoControlPanel = v); }
    public bool StartRecordingImmediately { get => S.StartRecordingImmediately; set => Set(value, (s, v) => s.StartRecordingImmediately = v); }
    public int MaxVideoDurationMinutes { get => S.MaxVideoDurationMinutes; set => Set(Math.Clamp(value, 1, 600), (s, v) => s.MaxVideoDurationMinutes = v); }

    // ---- О программе

    public string Version => "Kadr " + (typeof(SettingsViewModel).Assembly.GetName().Version?.ToString(3) ?? "0.0.0");
    public string DataDirectory => _paths.DataDirectory;
    public string SettingsFile => _store.FilePath;

    // ---- Команды

    [RelayCommand]
    private void BrowseScreenshotsFolder()
    {
        var dlg = new OpenFolderDialog { Title = Loc.Str(Strings.Settings_Shots_SaveHeader), InitialDirectory = ScreenshotsPath };
        if (dlg.ShowDialog() == true) ScreenshotsPath = dlg.FolderName;
    }

    [RelayCommand]
    private void BrowseVideoFolder()
    {
        var dlg = new OpenFolderDialog { Title = Loc.Str(Strings.Settings_Video_SaveHeader), InitialDirectory = VideoSavePath };
        if (dlg.ShowDialog() == true) VideoSavePath = dlg.FolderName;
    }

    [RelayCommand]
    private void OpenLogFolder() => Process.Start(new ProcessStartInfo(_paths.LogDirectory) { UseShellExecute = true });

    [RelayCommand]
    private void OpenDataFolder() => Process.Start(new ProcessStartInfo(_paths.DataDirectory) { UseShellExecute = true });

    [RelayCommand]
    private void ResetTemplate() => ScreenshotFileNameTemplate = FileNameTemplate.DefaultScreenshot;

    public void RefreshAll()
    {
        OnPropertyChanged(string.Empty);
    }
}

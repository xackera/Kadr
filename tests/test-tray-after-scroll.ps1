# Трей после скриншота с прокруткой: меню и панель открываются, а их пункты нажимаются.
# Запуск: powershell -ExecutionPolicy Bypass -File tests\test-tray-after-scroll.ps1 [-Exe путь\Kadr.exe]
#
# Двигает мышь и нажимает клавиши около минуты: компьютер в это время не трогать.
# Работающий Kadr закрывается штатно и в конце запускается снова. Настройки у теста свои
# (portable, папка data рядом с exe), настоящие не меняются.
#
# Хук прокрутки глушит только настоящие клики, программные пропускает. Поэтому снят ли хук,
# проверяется отдельно: колесо с меткой Kadr при зажатом Shift он обязан проглотить во время
# захвата и обязан пропустить после.
param([string]$Exe = (Join-Path (Split-Path -Parent $PSScriptRoot) "publish\Kadr.exe"))
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
Add-Type -AssemblyName System.Drawing, System.Windows.Forms, UIAutomationClient, UIAutomationTypes
Add-Type -ReferencedAssemblies System.Drawing, System.Windows.Forms @"
using System; using System.Collections.Generic; using System.Drawing; using System.Runtime.InteropServices;
using System.Text; using System.Threading; using System.Windows.Forms;

public static class TrayTest {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct NID { public int Size; public IntPtr Hwnd; public uint Id; public Guid Guid; }
    [StructLayout(LayoutKind.Sequential)] struct HOOK { public int X, Y; public uint Data, Flags, Time; public IntPtr Extra; }
    delegate bool EnumProc(IntPtr h, IntPtr l);
    delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);
    [DllImport("shell32.dll")] static extern int Shell_NotifyIconGetRect(ref NID id, out RECT r);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern void mouse_event(uint f, int dx, int dy, int data, UIntPtr extra);
    [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte sc, uint f, UIntPtr extra);
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, HookProc p, IntPtr mod, uint tid);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);

    const int Marker = 0x4B414452; // MouseInputSuppressor.InjectedMarker
    static int _wheel, _clicks;
    static Form _form; static HookProc _proc; static IntPtr _hook;
    public static int Clicks { get { return _clicks; } }

    // Координаты значка отдаёт сама Windows. Идентификатор H.NotifyIcon считает из пути к exe.
    public static int[] IconRect(string exe) {
        byte[] hash; using (var sha = System.Security.Cryptography.SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(exe + "_"));
        var g = new byte[16]; Array.Copy(hash, g, 16);
        var id = new NID(); id.Size = Marshal.SizeOf(typeof(NID)); id.Guid = new Guid(g);
        RECT r; if (Shell_NotifyIconGetRect(ref id, out r) != 0) return null;
        return new[] { (r.L + r.R) / 2, (r.T + r.B) / 2 };
    }
    public static bool OverflowOpen() { var h = FindWindow("NotifyIconOverflowWindow", null); return h != IntPtr.Zero && IsWindowVisible(h); }

    public static long[] Windows(int pid, bool fullScreen) {
        var list = new List<long>(); var s = Screen.PrimaryScreen.Bounds;
        EnumWindows((h, l) => {
            uint p; GetWindowThreadProcessId(h, out p); RECT r;
            if (p == pid && IsWindowVisible(h) && GetWindowRect(h, out r) && r.L > -30000) {
                bool full = r.L <= s.Left && r.T <= s.Top && r.R >= s.Right && r.B >= s.Bottom;
                if (full == fullScreen) list.Add(h.ToInt64());
            }
            return true;
        }, IntPtr.Zero);
        return list.ToArray();
    }

    // Своё окно с длинным текстом: его и прокручивает Kadr. Хук ставится раньше хука Kadr,
    // поэтому видит только то, что Kadr пропустил.
    public static void OpenPage() {
        var ready = new ManualResetEvent(false);
        var t = new Thread(() => {
            var text = new StringBuilder(); var rnd = new Random(7);
            for (int i = 1; i <= 600; i++) text.AppendLine(i + "  " + new string((char)('a' + rnd.Next(26)), rnd.Next(5, 40)) + " " + rnd.Next());
            var box = new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 12), Text = text.ToString(), ScrollBars = ScrollBars.Vertical };
            box.MouseDown += (s, e) => Interlocked.Increment(ref _clicks);
            _form = new Form { Text = "Kadr tray test", StartPosition = FormStartPosition.Manual, Bounds = new Rectangle(300, 150, 900, 600) };
            _form.Controls.Add(box);
            _proc = Hook; _hook = SetWindowsHookEx(14, _proc, GetModuleHandle(null), 0);
            _form.Shown += (s, e) => { _form.Activate(); box.Select(0, 0); ready.Set(); };
            Application.Run(_form);
            UnhookWindowsHookEx(_hook);
        });
        t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
        if (!ready.WaitOne(5000) || _hook == IntPtr.Zero) throw new Exception("Тестовое окно или хук не созданы");
    }
    public static void ClosePage() { if (_form != null && !_form.IsDisposed) _form.BeginInvoke(new Action(_form.Close)); }

    static IntPtr Hook(int code, IntPtr w, IntPtr l) {
        if (code >= 0 && w.ToInt64() == 0x020A) {
            var i = (HOOK)Marshal.PtrToStructure(l, typeof(HOOK));
            // Колесо вверх: сам Kadr крутит только вниз.
            if (i.Extra.ToInt64() == Marker && (short)(i.Data >> 16) > 0) Interlocked.Increment(ref _wheel);
        }
        return CallNextHookEx(_hook, code, w, l);
    }
    public static bool WheelBlocked() {
        _wheel = 0;
        keybd_event(0x10, 0, 0, UIntPtr.Zero); Thread.Sleep(60);
        mouse_event(0x0800, 0, 0, 120, (UIntPtr)Marker); Thread.Sleep(200);
        keybd_event(0x10, 0, 2, UIntPtr.Zero); Thread.Sleep(60);
        return _wheel == 0;
    }
}
"@
[void][TrayTest]::SetProcessDPIAware()

$script:failed = 0
function Report([string]$name, [bool]$ok) {
    if ($ok) { Write-Host "OK   $name" -ForegroundColor Green } else { Write-Host "FAIL $name" -ForegroundColor Red; $script:failed++ }
}
function WaitFor([scriptblock]$condition, [int]$ms = 3000) {
    $sw = [Diagnostics.Stopwatch]::StartNew()
    do { $value = & $condition; if ($value) { return $value }; Start-Sleep -Milliseconds 100 } while ($sw.ElapsedMilliseconds -lt $ms)
    return $null
}
function MoveTo($x, $y) { [System.Windows.Forms.Cursor]::Position = New-Object System.Drawing.Point([int]$x, [int]$y); Start-Sleep -Milliseconds 80 }
function Click($x, $y, [switch]$Right) {
    $down, $up = if ($Right) { 8, 16 } else { 2, 4 }
    MoveTo $x $y
    [TrayTest]::mouse_event($down, 0, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 80
    [TrayTest]::mouse_event($up, 0, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 300
}
function Drag($x1, $y1, $x2, $y2) {
    MoveTo $x1 $y1
    [TrayTest]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 100
    1..12 | ForEach-Object { MoveTo ($x1 + ($x2 - $x1) * $_ / 12) ($y1 + ($y2 - $y1) * $_ / 12) }
    [TrayTest]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 400
}
function Key([byte]$vk) {
    [TrayTest]::keybd_event($vk, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 60
    [TrayTest]::keybd_event($vk, 0, 2, [UIntPtr]::Zero); Start-Sleep -Milliseconds 300
}

# Элементы заданного типа в небольших окнах Kadr: меню или панели.
function Items($type) {
    $condition = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, $type)
    foreach ($h in [TrayTest]::Windows($script:kadr.Id, $false)) {
        try { [System.Windows.Automation.AutomationElement]::FromHandle([IntPtr]$h).FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition) } catch { }
    }
}
function MenuItems { @(Items ([System.Windows.Automation.ControlType]::MenuItem)) }
function PanelButtons { @(Items ([System.Windows.Automation.ControlType]::Button)) }
function Overlay { [TrayTest]::Windows($script:kadr.Id, $true).Count -gt 0 }
function ClickElement($e) { $r = $e.Current.BoundingRectangle; Click ($r.X + $r.Width / 2) ($r.Y + $r.Height / 2) }
function SilentMode { (Get-Content (Join-Path $data "settings.json") -Raw -Encoding UTF8 | ConvertFrom-Json).silent_mode }

function LogLines { @(Get-ChildItem (Join-Path $data "log") -Filter main-*.log -ErrorAction SilentlyContinue | Get-Content -Encoding UTF8) }
function MenuOpenedCount { @(LogLines | Where-Object { $_ -match 'Меню трея открыто' }).Count }

function ClickIcon([switch]$Right) {
    $p = [TrayTest]::IconRect($Exe)
    if (-not $p) { throw "Windows не отдаёт координаты значка Kadr" }
    # Если значок в скрытых, координаты указывают на стрелку: раскрываем и спрашиваем заново.
    $chevron = [TrayTest]::OverflowOpen()
    if (-not $chevron) { Click $p[0] $p[1] -Right:$Right }
    if ([TrayTest]::OverflowOpen()) { $p = [TrayTest]::IconRect($Exe); Click $p[0] $p[1] -Right:$Right }
}

function CheckTray([string]$stage) {
    ClickIcon
    $buttons = WaitFor { $b = PanelButtons; if ($b.Count -eq 3) { , $b } }
    Report "${stage}: левый клик открывает панель" ($null -ne $buttons)
    if ($buttons) {
        ClickElement $buttons[0]
        Report "${stage}: кнопка панели нажимается (открылось выделение)" ([bool](WaitFor { Overlay }))
        Report "${stage}: панель закрылась" ([bool](WaitFor { (PanelButtons).Count -eq 0 }))
        Key 0x1B
        Report "${stage}: выделение закрылось по Esc" ([bool](WaitFor { -not (Overlay) }))
    }

    $opened = MenuOpenedCount
    ClickIcon -Right
    $silent = WaitFor { MenuItems | Where-Object { $_.Current.Name -eq 'Тихий режим' } | Select-Object -First 1 }
    Report "${stage}: правый клик открывает меню" ($null -ne $silent)
    if (-not $silent) {
        # По журналу видно, где искать: клик не дошёл, меню сразу закрылось или его не разглядел тест.
        $cursor = [System.Windows.Forms.Cursor]::Position
        Write-Host "     меню открывалось по журналу: $((MenuOpenedCount) - $opened), пунктов видно: $((MenuItems).Count), окон Kadr: $([TrayTest]::Windows($script:kadr.Id, $false).Count), курсор: $cursor, значок: $([TrayTest]::IconRect($Exe) -join ',')"
    }
    if ($silent) {
        $before = SilentMode
        ClickElement $silent
        Report "${stage}: пункт меню нажимается (тихий режим переключился)" ([bool](WaitFor { (SilentMode) -ne $before }))
        Report "${stage}: меню закрылось" ([bool](WaitFor { (MenuItems).Count -eq 0 }))
    }

    ClickIcon -Right
    if (WaitFor { (MenuItems).Count -gt 0 }) {
        Click 750 700
        Report "${stage}: щелчок мимо закрывает меню" ([bool](WaitFor { (MenuItems).Count -eq 0 }))
    }
    $clicks = [TrayTest]::Clicks
    Click 750 700
    Report "${stage}: клики доходят до чужого окна" ([TrayTest]::Clicks -gt $clicks)
    Report "${stage}: хук прокрутки не висит" (-not [TrayTest]::WheelBlocked())
}

function ScrollingCapture([string]$stage) {
    & $Exe -c
    if (-not (WaitFor { Overlay } 5000)) { Report "${stage}: выделение открылось" $false; return }
    Start-Sleep -Milliseconds 400
    Drag 350 220 1100 660
    MoveTo 725 440
    # Enter подтверждает область, второй Enter запускает прокрутку: жмём, пока хук не встанет.
    $active = $false
    for ($i = 0; $i -lt 3 -and -not $active; $i++) { Key 0x0D; Start-Sleep -Milliseconds 700; $active = [TrayTest]::WheelBlocked() }
    Report "${stage}: прокрутка идёт, хук мыши стоит" $active
    Start-Sleep 3
    Key 0x0D
    Report "${stage}: окно захвата закрылось" ([bool](WaitFor { -not (Overlay) } 5000))
}

# ============ Подготовка
if (-not (Test-Path $Exe)) { throw "Нет сборки: $Exe" }
$Exe = (Resolve-Path $Exe).Path
$data = Join-Path (Split-Path -Parent $Exe) "data"
if (Test-Path $data) { throw "Папка $data уже есть: похоже, это настоящие portable-настройки. Тест их не трогает." }
if (Get-Process Kadr.Recorder -ErrorAction SilentlyContinue) { throw "Идёт запись видео: сначала останови её." }

$running = Get-Process Kadr -ErrorAction SilentlyContinue | Select-Object -First 1
$restart = $null
if ($running) {
    $restart = $running.Path
    & $Exe -u
    if (-not $running.WaitForExit(15000)) { throw "Работающий Kadr не закрылся." }
}

$script:kadr = $null
try {
    New-Item -ItemType Directory $data | Out-Null
    $shots = Join-Path $data "shots"
    $settings = @{ language = "ru"; storage_type = "File"; screenshots_path = $shots; play_sound = $false } | ConvertTo-Json
    [IO.File]::WriteAllText((Join-Path $data "settings.json"), $settings)
    $script:kadr = Start-Process $Exe -ArgumentList '--portable', '-s' -PassThru
    if (-not (WaitFor { [TrayTest]::IconRect($Exe) } 15000)) { throw "Значок Kadr не появился в трее" }
    Start-Sleep 1
    [TrayTest]::OpenPage()

    CheckTray "до прокрутки"
    ScrollingCapture "прокрутка 1"
    Report "прокрутка 1: файл сохранён" ([bool](WaitFor { Get-ChildItem $shots -Filter *.png -ErrorAction SilentlyContinue }))
    CheckTray "после прокрутки 1"

    # Захват при открытом меню: меню держит мышь и обязано её отпустить.
    ClickIcon -Right
    Report "меню открыто перед прокруткой 2" ([bool](WaitFor { (MenuItems).Count -gt 0 }))
    ScrollingCapture "прокрутка 2"
    Report "прокрутка 2: меню закрылось само" ((MenuItems).Count -eq 0)
    CheckTray "после прокрутки 2"

    $bad = @(LogLines | Where-Object { $_ -match '\| (WARN|ERROR|FATAL) \|' })
    Report "в журнале нет предупреждений и ошибок" ($bad.Count -eq 0)
    $bad | ForEach-Object { Write-Host "     $_" }
}
finally {
    [TrayTest]::ClosePage()
    if ($script:kadr -and -not $script:kadr.HasExited) {
        & $Exe -u
        if (-not $script:kadr.WaitForExit(10000)) { $script:kadr.Kill(); $script:kadr.WaitForExit() }
    }
    if ($script:failed -gt 0) {
        $saved = Join-Path $env:TEMP "kadr-tray-test.log"
        LogLines | Set-Content $saved -Encoding UTF8
        Write-Host "Журнал Kadr за время теста: $saved"
    }
    # Папку создал сам тест: выше проверено, что раньше её не было.
    Remove-Item $data -Recurse -Force -ErrorAction SilentlyContinue
    if ($restart) { Start-Process $restart -ArgumentList '-s' }
}

Write-Host ""
if ($script:failed -eq 0) { Write-Host "Всё в порядке" -ForegroundColor Green; exit 0 }
Write-Host "Проверок с замечаниями: $($script:failed)" -ForegroundColor Red
exit 1

# Kadr

[Русский](README.md) · **English** · [Özbekça](README.uz.md) · [Ўзбекча](README.uz-Cyrl.md)

A free screenshot and screen recording program for Windows 10 (build 19041 and newer) and Windows 11.

What changed in each version: [CHANGELOG.md](CHANGELOG.md).

## What it looks like

**Region screenshot and the editor over the screen** — `PrtScr`, pick the area, arrow, marker, `Enter`.

![Region screenshot and the editor](assets/demo/editor.gif)

**Scrolling screenshot** — pick the window and Kadr scrolls and stitches the frames into one long image itself.

![Scrolling screenshot](assets/demo/scrolling.gif)

**Video recording** — pick the area, then the control panel with the timer, pause and stop.

![Video recording](assets/demo/video.gif)

**Four interface languages** — switched at once, without a restart.

![Switching the language](assets/demo/language.gif)

## Features

- **Screenshots**: a region (`PrtScr`), the active window (`Alt+PrtScr`), the active monitor (`Shift+PrtScr`),
  all monitors (`Ctrl+PrtScr`). While selecting, a click without dragging takes the whole screen — handy with
  several monitors.
- **An editor on top of the screen**: arrow, line, pencil, marker, rectangle, filled rectangle, oval, text,
  numbered label, blur, invert; selecting and moving objects, resizing by handles, undo/redo, a palette and a
  custom colour, thickness by mouse wheel or the `+`/`-` keys, shadows. Tool keys can be reassigned in the
  settings, unneeded panel buttons can be hidden, and the dimming around the region is adjustable.
  Actions: copy (`Ctrl+C`), save (`Ctrl+S`), print (`Ctrl+P`), recognise text (Windows OCR), done (`Enter`),
  close (`Esc`).
- **Scrolling screenshot**: automatic scrolling by the wheel, frames stitched by a shift detector, a preview,
  and an automatic stop at the end of the page.
- **Video recording** (`Ctrl+Shift+PrtScr`, pause `Shift+Pause`): MP4 H.264 + AAC through Windows.Graphics.Capture
  and Media Foundation, system sound and microphone, quality presets up to 4K, cursor and click highlighting,
  a webcam in the frame, disk space monitoring, a control panel, and a separate process for the video module.
- **Tray**: a menu, a quick-choice panel, silent mode, autostart, and a two-mouse-button shortcut.
- **Updates** from GitHub Releases: checked manually or once a day (if you want), downloaded with SHA-256
  verification, installed and restarted by one button.
- **Settings**: `%LocalAppData%\Kadr\settings.json`, file name templates, folders, PNG/JPEG format, sound
  devices and the camera.
- **Four interface languages**: Russian, English, Uzbek in the new Latin script (the 2026 alphabet) and Uzbek
  in Cyrillic. The Windows language is taken by default; it is changed on the "General" tab without a restart.

## System requirements

**For the whole program**

- Windows 10 version 2004 (build 19041) or newer, or Windows 11, 64-bit.
- About 100 MB of memory, any processor. Administrator rights are not needed for everyday use.
- For text recognition — a Windows language pack for the language you need. No internet required.

**For video recording**

- Up to 1080p 30 fps — any modern computer will do, integrated graphics are enough.
- 1080p 60 fps and 4K — a graphics card with a hardware H.264 encoder is recommended (Intel Quick Sync,
  NVIDIA NVENC, AMD VCE/VCN). Without one, recording loads the processor heavily.
- A microphone and a webcam — if you want them.

## Project layout

- `src/Kadr.Common` — settings, hotkeys, the file name template, the IPC protocol.
- `src/Kadr.Capture` — monitors, DPI, screen capture through GDI.
- `src/Kadr.Recording` — the recording library: WGC + Direct3D, WASAPI, MediaStreamSource + MediaTranscoder,
  cursor highlighting (Direct2D).
- `src/Kadr.Recorder` — the video module process `Kadr.Recorder.exe` (a named pipe protocol, a `--test` mode).
- `src/Kadr.App` — the WPF application: tray, hotkeys, the overlay and the editor, scrolling, recording, settings.
- `src/Kadr.App/Localization` — interface strings: `Strings*.resx`, `Loc`, the `{loc:Str}` markup extension.
- `assets/icons` — the icons and their generator.
- `tools/i18n` — the translation dictionary `strings.json`, the `.resx` generator, the checks, and window
  snapshots taken without a screen.
- `tests/` — automated test scripts and a test page for scrolling.
- `publish/` — the ready-to-run build.

## Building and running

```bash
dotnet build D:\Work\Kadr\code\Kadr.sln -c Release
```

Run `src\Kadr.App\bin\Release\net8.0-windows10.0.22621.0\Kadr.exe`. The .NET 8 Desktop Runtime is required.

A build that does not depend on an installed .NET:

```bash
dotnet publish D:\Work\Kadr\code\src\Kadr.App\Kadr.App.csproj -c Release -r win-x64 --self-contained true -o D:\Work\Kadr\code\publish
```

Arguments: `-r` region screenshot, `-w` active window, `-m` active monitor, `-d` all monitors, `-v` video
recording, `-c` scrolling screenshot, `-u` close the running instance, `-s` silent start without the settings
window, `--portable` keep the settings next to the exe (or create a file named `portable` next to the exe).

Logs: `%LocalAppData%\Kadr\log\main-*.log` (the application) and `video-*.log` (the video module).

## Installer

It is built into an MSI with the whole .NET runtime inside, so the user has nothing else to install.
WiX is required: `dotnet tool install --global wix --version 5.0.2`, then the extensions
`wix extension add -g WixToolset.UI.wixext/5.0.2` and `wix extension add -g WixToolset.Util.wixext/5.0.2`.

```bash
powershell -ExecutionPolicy Bypass -File installer\build.ps1 -Version 1.4.2
```

Windows Installer picks the language of the setup window itself, by the language of the system: language
transforms are embedded in the package, and English is the base one — it is what systems without a translation
get. The only way to force a language is at launch: `msiexec /i Kadr-1.4.2-x64.msi TRANSFORMS=":1033"`. Once the
window is open there is nothing to switch: Windows Installer reads the interface strings from the package
before the window appears.

The language of the program itself is asked on the additional tasks page and goes into the registry, where the
program takes it on the first run, while it has no settings of its own yet. The default there is "same as Windows".

The transforms are embedded by `installer\embed-languages`, a separate program built on the typed WiX API (DTF):
WiX 5 itself has no such step, and Windows Installer automation from PowerShell behaves unpredictably when
writing the stream.

The result is `dist\Kadr-1.4.2-x64.msi`, about 58 MB. The installer puts the program into `Program Files\Kadr`,
creates a Start menu shortcut and an entry in "Programs and Features", closes the running program before an
update, and checks the Windows version. Settings in `%LocalAppData%\Kadr` survive uninstallation.
A `<name>.msi.sha256` file is created next to every MSI. Attaching it to a release is optional: GitHub itself
reports the checksum of release files, and the program verifies the downloaded update against it.

An ARM64 build (Windows on Snapdragon) is made on an ordinary x64 computer, with nothing extra to install:

```bash
powershell -ExecutionPolicy Bypass -File installer\build.ps1 -Version 1.4.2 -Arch arm64
```

The result is `dist\Kadr-1.4.2-arm64.msi`. Publishing goes to `publish-arm64`; the x64 build in `publish` is left
alone. The x64 version also works on Windows 11 ARM, through emulation; the native build is faster and kinder to
the battery.

## Test scripts (`tests/`)

- `test-i18n.ps1` — translations: how complete the dictionary is, strings forgotten in the code, satellites in
  the build.
- `test-record.ps1` — a 5-second recording through `Kadr.Recorder --test`, without the application
  (`-Mic`, `-Sys`, `-Highlight`).
- `test-video.ps1`, `test-scroll.ps1`, `test-pause.ps1`, `test-more.ps1` — automated tests through the
  application (they move the mouse and the keyboard).
- `grab-frame.ps1` — extract a frame from an MP4 into a PNG.

## Licence

Author: Mike Alimov. The Kadr code is distributed under the
[PolyForm Noncommercial 1.0.0](LICENSE) licence: the program may be used, changed and passed on for
noncommercial purposes only (personal use, study, hobby, noncommercial organisations). Commercial use, selling
it and building it into paid products are forbidden without separate permission from the author.
When passing copies on, the text of the licence and the line "Required Notice: Copyright Mike Alimov" have to be
kept. There is no warranty; the program is provided "as is".

Third-party libraries and their licences are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md); all of
them are permissive (MIT and BSD-3-Clause) and place no restrictions on the Kadr licence. Codecs, OCR and screen
capture are taken from Windows itself and are not part of the distribution.

Kadr is an independent program.

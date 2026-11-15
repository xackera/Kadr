# Проверка переводов: словарь, полнота ресурсов и отсутствие забытых строк в коде.
# Запуск: powershell -ExecutionPolicy Bypass -File tests\test-i18n.ps1
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
$failed = 0

function Run([string]$title, [string]$script, [string[]]$arguments = @()) {
    Write-Host ""
    Write-Host "== $title" -ForegroundColor Cyan
    & python (Join-Path $root $script) @arguments
    if ($LASTEXITCODE -ne 0) { $script:failed++ }
}

Run "Словарь строк" "tools\i18n\check-strings.py"
Run "Забытые строки в коде" "tools\i18n\find-untranslated.py" @("--list")

# Сателлиты должны собираться рядом с Kadr.exe: без них язык молча откатится на английский.
$bin = Join-Path $root "src\Kadr.App\bin\Release\net8.0-windows10.0.22621.0"
if (Test-Path $bin) {
    Write-Host ""
    Write-Host "== Сателлиты в сборке" -ForegroundColor Cyan
    foreach ($culture in @("ru", "uz", "uz-Cyrl")) {
        $dll = Join-Path $bin "$culture\Kadr.resources.dll"
        if (Test-Path $dll) {
            Write-Host "  $culture : есть"
        } else {
            Write-Host "  $culture : НЕТ ($dll)" -ForegroundColor Red
            $failed++
        }
    }
} else {
    Write-Host ""
    Write-Host "Сборки нет, проверка сателлитов пропущена: $bin" -ForegroundColor Yellow
}

Write-Host ""
if ($failed -eq 0) { Write-Host "Всё в порядке" -ForegroundColor Green; exit 0 }
Write-Host "Проверок с замечаниями: $failed" -ForegroundColor Red
exit 1

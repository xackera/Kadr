# Сборка установщика Kadr: самодостаточная публикация + MSI.
# Требуется .NET SDK и WiX:  dotnet tool install --global wix
# Архитектура: x64 (по умолчанию) или arm64; ARM64-сборка кросс-компилируется на обычном x64-компьютере.
# Язык установщика: ru-RU (по умолчанию) или en-US. Язык самой программы от этого не зависит —
# он берётся из настроек, поэтому одного MSI хватает на все языки интерфейса.
param(
    [string]$Version = "1.4.0",
    [ValidateSet("x64", "arm64")]
    [string]$Arch = "x64",
    [ValidateSet("ru-RU", "en-US")]
    [string]$Culture = "ru-RU",
    [switch]$SkipPublish
)
$ErrorActionPreference = "Stop"

$root      = Split-Path $PSScriptRoot -Parent
$publish   = Join-Path $root $(if ($Arch -eq "x64") { "publish" } else { "publish-$Arch" })
$dist      = Join-Path $root "dist"
$wix       = Join-Path $env:USERPROFILE ".dotnet\tools\wix.exe"
if (-not (Test-Path $wix)) { $wix = "wix" }

if (-not $SkipPublish) {
    Write-Host "Публикация самодостаточной сборки ($Arch)..."
    Get-Process Kadr, Kadr.Recorder -ErrorAction SilentlyContinue | Stop-Process -Force
    Remove-Item -Recurse -Force $publish -ErrorAction SilentlyContinue
    dotnet publish (Join-Path $root "src\Kadr.Recorder\Kadr.Recorder.csproj") -c Release -r win-$Arch --self-contained true -o $publish --nologo -v q -p:Version=$Version
    dotnet publish (Join-Path $root "src\Kadr.App\Kadr.App.csproj")          -c Release -r win-$Arch --self-contained true -o $publish --nologo -v q -p:Version=$Version
    Copy-Item (Join-Path $root "LICENSE"), (Join-Path $root "THIRD-PARTY-NOTICES.md") $publish -Force
}

# Код языка и кодовая страница идут в таблицу MSI: иначе Windows Installer покажет текст не той кодировкой.
$languages = @{ "ru-RU" = @{ Lcid = 1049; Codepage = 1251 }; "en-US" = @{ Lcid = 1033; Codepage = 1252 } }
$lang = $languages[$Culture]

New-Item -ItemType Directory -Force $dist | Out-Null
$suffix = if ($Culture -eq "ru-RU") { "" } else { "-$Culture" }
$msi = Join-Path $dist "Kadr-$Version-$Arch$suffix.msi"

Write-Host "Сборка $msi ..."
& $wix build (Join-Path $PSScriptRoot "Kadr.wxs") `
    -arch $Arch `
    -culture $Culture `
    -loc (Join-Path $PSScriptRoot "Kadr.$Culture.wxl") `
    -ext WixToolset.UI.wixext `
    -ext WixToolset.Util.wixext `
    -d Version=$Version `
    -d Lcid=$($lang.Lcid) `
    -d Codepage=$($lang.Codepage) `
    -d PublishDir=$publish `
    -o $msi
if ($LASTEXITCODE -ne 0) { throw "Сборка установщика не удалась" }

# Контрольная сумма рядом с MSI. Прикладывать к релизу не обязательно: GitHub сам отдаёт SHA-256 файлов релиза,
# программа берёт её оттуда, а .sha256 — запасной вариант и для ручной проверки.
$hash = (Get-FileHash $msi -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText("$msi.sha256", $hash, [Text.Encoding]::ASCII)

$size = [math]::Round((Get-Item $msi).Length / 1MB, 1)
Write-Host "Готово: $msi ($size МБ)"

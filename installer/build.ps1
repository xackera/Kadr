# Сборка установщика Kadr: самодостаточная публикация + MSI.
# Требуется .NET SDK и WiX:  dotnet tool install --global wix
# Архитектура: x64 (по умолчанию) или arm64; ARM64-сборка кросс-компилируется на обычном x64-компьютере.
# Язык окна установки Windows Installer выбирает сам, по языку системы: в пакет вложены трансформы
# для каждого языка, а базовым идёт английский — он достаётся системам, для которых перевода нет.
# Язык самой программы выбирается на странице дополнительных задач и пишется в реестр.
param(
    [string]$Version = "1.4.1",
    [ValidateSet("x64", "arm64")]
    [string]$Arch = "x64",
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
# Английский стоит первым: он база пакета, остальные вкладываются в него трансформами.
$languages = [ordered]@{
    "en-US" = @{ Lcid = 1033; Codepage = 1252 }
    "ru-RU" = @{ Lcid = 1049; Codepage = 1251 }
}

New-Item -ItemType Directory -Force $dist | Out-Null
$msi = Join-Path $dist "Kadr-$Version-$Arch.msi"
$parts = @{}

foreach ($culture in $languages.Keys) {
    $lang = $languages[$culture]
    # Пакет базового языка сразу собирается на своё место, остальные — во временные файлы.
    $out = if ($culture -eq @($languages.Keys)[0]) { $msi } else { Join-Path $env:TEMP "Kadr-$Version-$Arch-$culture.msi" }
    Write-Host "Сборка $out ..."
    & $wix build (Join-Path $PSScriptRoot "Kadr.wxs") `
        -arch $Arch `
        -culture $culture `
        -loc (Join-Path $PSScriptRoot "Kadr.$culture.wxl") `
        -ext WixToolset.UI.wixext `
        -ext WixToolset.Util.wixext `
        -d Version=$Version `
        -d Lcid=$($lang.Lcid) `
        -d Codepage=$($lang.Codepage) `
        -d PublishDir=$publish `
        -o $out
    if ($LASTEXITCODE -ne 0) { throw "Сборка установщика не удалась ($culture)" }
    if ($out -ne $msi) { $parts[$lang.Lcid] = $out }
}

Write-Host "Вкладываем языки в $msi ..."
$pairs = @($parts.Keys | ForEach-Object { "$_=$($parts[$_])" })
dotnet run --project (Join-Path $PSScriptRoot "embed-languages\EmbedLanguages.csproj") -c Release -v q -- $msi @pairs
if ($LASTEXITCODE -ne 0) { throw "Не удалось вложить языки в установщик" }
$parts.Values | ForEach-Object { Remove-Item -Force $_ -ErrorAction SilentlyContinue }

# Контрольная сумма рядом с MSI. Прикладывать к релизу не обязательно: GitHub сам отдаёт SHA-256 файлов релиза,
# программа берёт её оттуда, а .sha256 — запасной вариант и для ручной проверки.
$hash = (Get-FileHash $msi -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText("$msi.sha256", $hash, [Text.Encoding]::ASCII)

$size = [math]::Round((Get-Item $msi).Length / 1MB, 1)
Write-Host "Готово: $msi ($size МБ)"

# Сборка ToDoRun.
#   .\build.ps1                      — все платформы (Windows, Android, WebGL)
#   .\build.ps1 -Targets Windows     — только Windows
#   .\build.ps1 -Targets Android,WebGL
#   .\build.ps1 -SkipAssets          — не перегенерировать графику и звук
param(
    [string[]]$Targets = @('Windows', 'Android', 'WebGL'),
    [switch]$SkipAssets,
    [string]$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe'
)

$ErrorActionPreference = 'Stop'
$Targets = @($Targets | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$Root = $PSScriptRoot
$Project = Join-Path $Root 'ToDoRun'
$Logs = Join-Path $Root 'Builds\logs'
New-Item -ItemType Directory -Force $Logs | Out-Null

if (-not (Test-Path $Unity)) { throw "Unity не найден: $Unity" }

if (-not $SkipAssets) {
    Write-Host '== Генерация графики и звука'
    python (Join-Path $Root 'tools\gen_art.py'); if ($LASTEXITCODE -ne 0) { throw 'gen_art failed' }
    python (Join-Path $Root 'tools\gen_audio.py'); if ($LASTEXITCODE -ne 0) { throw 'gen_audio failed' }
}

$map = @{ Windows = 'Win64'; Android = 'Android'; WebGL = 'WebGL' }
$failed = @()
foreach ($t in $Targets) {
    if (-not $map.ContainsKey($t)) { throw "Неизвестная платформа: $t (Windows, Android, WebGL)" }
    $log = Join-Path $Logs "build_$t.log"
    Write-Host "== Сборка $t (лог: $log)"
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $p = Start-Process -FilePath $Unity -Wait -PassThru -NoNewWindow -ArgumentList @(
        '-batchmode', '-quit', '-projectPath', "`"$Project`"",
        '-buildTarget', $map[$t],
        '-executeMethod', "ToDoRun.EditorTools.ProjectSetup.Build$t",
        '-logFile', "`"$log`"")
    $sw.Stop()
    if ($p.ExitCode -eq 0) { Write-Host "   OK за $([int]$sw.Elapsed.TotalSeconds) с" -ForegroundColor Green }
    else {
        Write-Host "   ОШИБКА (код $($p.ExitCode)), смотрите лог" -ForegroundColor Red
        Select-String -Path $log -Pattern 'error CS|Error building|BuildFailed|\[ToDoRun\]' | Select-Object -Last 15 | ForEach-Object { Write-Host "   $($_.Line)" }
        $failed += $t
    }
}

Write-Host ''
Write-Host 'Результаты:'
Write-Host "  Windows: $Root\Builds\Windows\ToDoRun.exe"
Write-Host "  Android: $Root\Builds\Android\ToDoRun.apk"
Write-Host "  WebGL:   $Root\Builds\WebGL  (запуск: .\serve-webgl.ps1)"
if ($failed.Count -gt 0) { throw "Не собрались: $($failed -join ', ')" }

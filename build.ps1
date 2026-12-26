# Сборка Everlasting Sprint.
#   .\build.ps1                      — все платформы (Windows, Android, WebGL)
#   .\build.ps1 -Targets Windows     — только Windows
#   .\build.ps1 -Targets Android,WebGL
#   .\build.ps1 -Targets AAB         — подписанный .aab для Google Play (ключ: make-keystore.cmd)
#   .\build.ps1 -SkipAssets          — не перегенерировать графику и звук
param(
    [string[]]$Targets = @('Windows', 'Android', 'WebGL'),
    [switch]$SkipAssets,
    [string]$Keystore = (Join-Path $env:USERPROFILE 'keys\todorun-upload.keystore'),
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

$map = @{ Windows = 'Win64'; Android = 'Android'; WebGL = 'WebGL'; AAB = 'Android' }

if ($Targets -contains 'AAB') {
    if (-not (Test-Path $Keystore)) { throw "Ключ подписи не найден: $Keystore. Сначала запустите make-keystore.cmd" }
    $env:TODORUN_KEYSTORE = (Resolve-Path $Keystore).Path
    if (-not $env:TODORUN_KEYSTORE_PASS) {
        $sec = Read-Host 'Пароль от ключа подписи' -AsSecureString
        $env:TODORUN_KEYSTORE_PASS = (New-Object Net.NetworkCredential('', $sec)).Password
    }
    # проверяем пароль сразу, а не через несколько минут сборки
    $keytool = Join-Path (Split-Path $Unity) 'Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe'
    & $keytool -list -keystore $env:TODORUN_KEYSTORE -alias upload -storepass:env TODORUN_KEYSTORE_PASS | Out-Null
    if ($LASTEXITCODE -ne 0) { $env:TODORUN_KEYSTORE_PASS = $null; throw 'Пароль не подошёл или в файле нет ключа upload' }
}
$failed = @()
foreach ($t in $Targets) {
    if (-not $map.ContainsKey($t)) { throw "Неизвестная платформа: $t (Windows, Android, WebGL, AAB)" }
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
$built = @($Targets | Where-Object { $failed -notcontains $_ })
if ($built.Count -gt 0) {
    $out = @{
        Windows = "$Root\Builds\Windows\EverlastingSprint.exe"
        Android = "$Root\Builds\Android\EverlastingSprint.apk"
        AAB     = "$Root\Builds\Android\EverlastingSprint.aab  (загружать в Play Console)"
        WebGL   = "$Root\Builds\WebGL  (запуск: .\serve-webgl.cmd)"
    }
    Write-Host 'Собрано сейчас:'
    foreach ($t in $built) { Write-Host "  ${t}: $($out[$t])" }
}
$env:TODORUN_KEYSTORE_PASS = $null
if ($failed.Count -gt 0) { throw "Не собрались: $($failed -join ', ')" }

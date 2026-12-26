# Локальный веб-сервер для WebGL-сборки: браузер не запускает Unity WebGL с file://
#   .\serve-webgl.ps1   ->  http://localhost:8000
param([int]$Port = 8000)
$dir = Join-Path $PSScriptRoot 'Builds\WebGL'
if (-not (Test-Path (Join-Path $dir 'index.html'))) { throw "Нет сборки WebGL в $dir. Сначала: .\build.ps1 -Targets WebGL" }
Write-Host "Открой http://localhost:$Port  (Ctrl+C — остановить)"
Start-Process "http://localhost:$Port"
python -m http.server $Port --directory $dir

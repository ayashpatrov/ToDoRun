# Создаёт ключ загрузки для Google Play. Запускается один раз.
# Файл лежит вне репозитория. Сохраните его копию и пароль в двух местах.
param(
    [string]$Keystore = (Join-Path $env:USERPROFILE 'keys\todorun-upload.keystore'),
    [string]$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe'
)
$ErrorActionPreference = 'Stop'
if (Test-Path $Keystore) { throw "Ключ уже есть: $Keystore. Перезаписывать его нельзя" }
$keytool = Join-Path (Split-Path $Unity) 'Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe'
if (-not (Test-Path $keytool)) { throw "keytool не найден: $keytool" }

if (-not $env:TODORUN_KEYSTORE_PASS) {
    $p1 = (New-Object Net.NetworkCredential('', (Read-Host 'Придумайте пароль (латиница и цифры, от 8 символов)' -AsSecureString))).Password
    $p2 = (New-Object Net.NetworkCredential('', (Read-Host 'Ещё раз' -AsSecureString))).Password
    if ($p1 -cne $p2) { throw 'Пароли не совпали, запустите ещё раз' }
    $env:TODORUN_KEYSTORE_PASS = $p1
}
try {
    if ($env:TODORUN_KEYSTORE_PASS -cnotmatch '^[A-Za-z0-9_.-]{8,}$') { throw 'Пароль: от 8 символов, только латиница, цифры и _ . -' }
    New-Item -ItemType Directory -Force (Split-Path $Keystore) | Out-Null
    & $keytool -genkeypair -keystore $Keystore -storetype PKCS12 -alias upload -keyalg RSA -keysize 2048 -validity 10000 -dname 'CN=ToDoRun' -storepass:env TODORUN_KEYSTORE_PASS
    if ($LASTEXITCODE -ne 0) { throw 'keytool не смог создать ключ' }
} finally { $env:TODORUN_KEYSTORE_PASS = $null }

Write-Host ''
Write-Host "Готово: $Keystore" -ForegroundColor Green
Write-Host 'Сделайте копию файла и сохраните пароль. В репозиторий их не кладите.'

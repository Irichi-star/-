# Сборка Приложение.exe из Program.cs с помощью компилятора C# из состава .NET Framework.
# Запуск: powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path

$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'Не найден компилятор C# (csc.exe) из состава .NET Framework 4.x.'
}

$source = Join-Path $root 'Program.cs'
$exe = Join-Path $root 'Приложение.exe'

# avatar.png больше не вшивается как картинка: в интерфейсе нет аватарки.
# Файл нужен только как источник для app.ico (иконка окна и панели задач).
$avatar = Join-Path $root 'avatar.png'
$icon = Join-Path $root 'app.ico'
$iconScript = Join-Path $root 'makeicon.ps1'
$resourceArgs = @()

# Иконка окна и файла exe: app.ico собирается из avatar.png, если картинки ещё нет
# или она старее аватарки. Так в заголовке окна и на панели задач фото, а не значок компилятора.
if ((Test-Path -LiteralPath $avatar) -and (Test-Path -LiteralPath $iconScript)) {
    $staleIcon = -not (Test-Path -LiteralPath $icon)
    if (-not $staleIcon) {
        $staleIcon = (Get-Item -LiteralPath $icon).LastWriteTime -lt (Get-Item -LiteralPath $avatar).LastWriteTime
    }
    if ($staleIcon) {
        & powershell -NoProfile -ExecutionPolicy Bypass -File $iconScript -Source $avatar -Target $icon
        if ($LASTEXITCODE -ne 0) {
            throw "Не удалось собрать иконку app.ico (код $LASTEXITCODE)"
        }
    }
}

if (Test-Path -LiteralPath $icon) {
    $resourceArgs += "/win32icon:$icon"
    $resourceArgs += "/resource:$icon,app.ico"
    Write-Host "Иконка: $icon"
}

& $compiler /nologo /target:winexe /optimize+ /codepage:65001 @resourceArgs /out:"$exe" "$source"
if ($LASTEXITCODE -ne 0) {
    throw "Компиляция завершилась с кодом $LASTEXITCODE"
}

Get-Item -LiteralPath $exe | Select-Object Name, Length, LastWriteTime | Format-List
Write-Host "Готово! Запустить: $exe"

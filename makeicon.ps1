# Сборка app.ico из картинки аватарки: многоразмерная иконка (16–256 px).
# Нужна, чтобы в заголовке окна, на панели задач и у файла exe было фото мопса,
# а не стандартная иконка компилятора.
# Запуск: powershell -NoProfile -ExecutionPolicy Bypass -File makeicon.ps1
#          (по умолчанию avatar.png -> app.ico рядом со скриптом)

param(
    [string]$Source = '',
    [string]$Target = '',
    [double]$Zoom = 1.7,
    [double]$FocusX = 0.5,
    [double]$FocusY = 0.26
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

if (-not $Source) { $Source = Join-Path $PSScriptRoot 'avatar.png' }
if (-not $Target) { $Target = Join-Path $PSScriptRoot 'app.ico' }

if (-not (Test-Path -LiteralPath $Source)) {
    throw "Не найдена картинка: $Source"
}

$sizes = @(256, 128, 64, 48, 32, 24, 16)
$frames = New-Object System.Collections.ArrayList
$image = [System.Drawing.Image]::FromFile((Resolve-Path -LiteralPath $Source).Path)

# Квадратный кадр: по центру (или по точке FocusX/FocusY) и с приближением Zoom.
# По умолчанию кадр приближен к морде мопса (Zoom 1.7), иначе на 16 px видно только фон.
# Zoom 1.0 — вся картинка.
if ($Zoom -lt 1.0) { $Zoom = 1.0 }

$side = [int]([Math]::Min($image.Width, $image.Height) / $Zoom)
$offsetX = [int]($image.Width * $FocusX - $side / 2)
$offsetY = [int]($image.Height * $FocusY - $side / 2)
if ($offsetX -lt 0) { $offsetX = 0 }
if ($offsetY -lt 0) { $offsetY = 0 }
if ($offsetX + $side -gt $image.Width) { $offsetX = $image.Width - $side }
if ($offsetY + $side -gt $image.Height) { $offsetY = $image.Height - $side }

foreach ($size in $sizes) {
    $bitmap = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $dest = New-Object System.Drawing.Rectangle 0, 0, $size, $size
    $srcRect = New-Object System.Drawing.Rectangle $offsetX, $offsetY, $side, $side

    $g = [System.Drawing.Graphics]::FromImage($bitmap)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.DrawImage($image, $dest, $srcRect, [System.Drawing.GraphicsUnit]::Pixel)
    $g.Dispose()

    # Пиксели кадра. В DIB строки идут снизу вверх, поэтому переворачиваем.
    $locked = $bitmap.LockBits($dest, [System.Drawing.Imaging.ImageLockMode]::ReadOnly,
        [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $stride = $locked.Stride
    $raw = New-Object byte[] ($stride * $size)
    [System.Runtime.InteropServices.Marshal]::Copy($locked.Scan0, $raw, 0, $raw.Length)
    $bitmap.UnlockBits($locked)
    $bitmap.Dispose()

    $xor = New-Object byte[] ($size * $size * 4)
    for ($y = 0; $y -lt $size; $y++) {
        [Array]::Copy($raw, ($size - 1 - $y) * $stride, $xor, $y * $size * 4, $size * 4)
    }

    # Маска AND: у 32-битных иконок она обязательна, прозрачность задаёт альфа.
    $maskStride = [int]([Math]::Ceiling($size / 32.0)) * 4
    $mask = New-Object byte[] ($maskStride * $size)

    # BITMAPINFOHEADER + пиксели + маска.
    $stream = New-Object System.IO.MemoryStream
    $w = New-Object System.IO.BinaryWriter $stream
    $w.Write([int]40)
    $w.Write([int]$size)
    $w.Write([int]($size * 2))
    $w.Write([int16]1)
    $w.Write([int16]32)
    $w.Write([int]0)
    $w.Write([int]$xor.Length)
    $w.Write([int]0)
    $w.Write([int]0)
    $w.Write([int]0)
    $w.Write([int]0)
    $w.Write($xor)
    $w.Write($mask)
    $w.Flush()
    [void]$frames.Add(@{ Size = $size; Data = $stream.ToArray() })
    $w.Dispose()
    $stream.Dispose()
}

$image.Dispose()

# Заголовок ICO и таблица кадров.
$out = New-Object System.IO.MemoryStream
$writer = New-Object System.IO.BinaryWriter $out
$writer.Write([int16]0)
$writer.Write([int16]1)
$writer.Write([int16]$frames.Count)

$offset = 6 + 16 * $frames.Count
foreach ($frame in $frames) {
    $dim = if ($frame.Size -ge 256) { 0 } else { $frame.Size }
    $writer.Write([byte]$dim)
    $writer.Write([byte]$dim)
    $writer.Write([byte]0)
    $writer.Write([byte]0)
    $writer.Write([int16]1)
    $writer.Write([int16]32)
    $writer.Write([int]$frame.Data.Length)
    $writer.Write([int]$offset)
    $offset += $frame.Data.Length
}

foreach ($frame in $frames) {
    $writer.Write([byte[]]$frame.Data)
}

$writer.Flush()
[System.IO.File]::WriteAllBytes($Target, $out.ToArray())
$writer.Dispose()
$out.Dispose()

Write-Host ("Иконка собрана: {0} ({1} размеров)" -f $Target, $frames.Count)

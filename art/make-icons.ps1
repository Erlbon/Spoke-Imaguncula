# Draws Imaguncula's two icons: a picture and its smaller likeness, on a dark tile (Imaguncula.ico) and on a white tile (Imaguncula-light.ico).
# Run from the repository root: powershell -File art\make-icons.ps1
Add-Type -AssemblyName System.Drawing

function Draw([bool]$light, [int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)
    $u = $size / 256.0
    $tile = if ($light) { [System.Drawing.Color]::FromArgb(255, 255, 255) } else { [System.Drawing.Color]::FromArgb(0x17, 0x1C, 0x27) }
    $edge = if ($light) { [System.Drawing.Color]::FromArgb(0x9A, 0xA1, 0xB0) } else { [System.Drawing.Color]::FromArgb(0x31, 0x3B, 0x4F) }
    $ink = if ($light) { [System.Drawing.Color]::FromArgb(0x8A, 0x64, 0x10) } else { [System.Drawing.Color]::FromArgb(0xE8, 0xA3, 0x3D) }
    $c = 40 * $u
    $s = $size - 1
    $cut = New-Object System.Drawing.Drawing2D.GraphicsPath
    $cut.AddPolygon(@(
        (New-Object System.Drawing.PointF $c, 0), (New-Object System.Drawing.PointF ($s - $c), 0),
        (New-Object System.Drawing.PointF $s, $c), (New-Object System.Drawing.PointF $s, ($s - $c)),
        (New-Object System.Drawing.PointF ($s - $c), $s), (New-Object System.Drawing.PointF $c, $s),
        (New-Object System.Drawing.PointF 0, ($s - $c)), (New-Object System.Drawing.PointF 0, $c)))
    $g.FillPath((New-Object System.Drawing.SolidBrush $tile), $cut)
    $pen = New-Object System.Drawing.Pen($edge, [single][Math]::Max(1, 6 * $u))
    $g.DrawPath($pen, $cut)

    # A picture and its smaller likeness: a large frame, and a small filled one over its lower corner.
    $wide = New-Object System.Drawing.Pen($ink, [single][Math]::Max(1.5, 13 * $u))
    $g.DrawRectangle($wide, [single](52 * $u), [single](56 * $u), [single](124 * $u), [single](112 * $u))
    $g.DrawLines($wide, @(
        (New-Object System.Drawing.PointF (54 * $u), (150 * $u)), (New-Object System.Drawing.PointF (92 * $u), (104 * $u)),
        (New-Object System.Drawing.PointF (122 * $u), (138 * $u))))
    $g.FillRectangle((New-Object System.Drawing.SolidBrush $tile), [single](116 * $u), [single](122 * $u), [single](100 * $u), [single](90 * $u))
    $g.FillRectangle((New-Object System.Drawing.SolidBrush $ink), [single](130 * $u), [single](136 * $u), [single](74 * $u), [single](64 * $u))
    $g.Dispose()
    return $bmp
}

function Write-Ico([bool]$light, [string]$path) {
    $sizes = 16, 24, 32, 48, 64, 256
    $png = @()
    foreach ($size in $sizes) {
        $b = Draw $light $size
        $ms = New-Object System.IO.MemoryStream
        $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $png += , $ms.ToArray()
        $b.Dispose()
    }
    $out = New-Object System.IO.MemoryStream
    $w = New-Object System.IO.BinaryWriter $out
    $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $dim = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
        $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
        $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$png[$i].Length); $w.Write([uint32]$offset)
        $offset += $png[$i].Length
    }
    foreach ($p in $png) { $w.Write($p) }
    $w.Flush()
    [System.IO.File]::WriteAllBytes($path, $out.ToArray())
}

$here = Join-Path $PSScriptRoot '..\src\Imaguncula'
Write-Ico $false (Join-Path $here 'Imaguncula.ico')
Write-Ico $true (Join-Path $here 'Imaguncula-light.ico')

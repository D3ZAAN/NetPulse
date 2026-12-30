param([string]$OutPath)
Add-Type -AssemblyName System.Drawing

function New-IconBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = [int][Math]::Max(1, [Math]::Floor($size * 0.06))
    $wh = [int]($size - (2 * $pad))
    $rect = New-Object System.Drawing.Rectangle($pad, $pad, $wh, $wh)
    $radius = [int][Math]::Max(2, [Math]::Floor($size * 0.22))
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = [int]($radius * 2)
    $path.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
    $path.AddArc($rect.Right - $d, $rect.Y, $d, $d, 270, 90)
    $path.AddArc($rect.Right - $d, $rect.Bottom - $d, $d, $d, 0, 90)
    $path.AddArc($rect.X, $rect.Bottom - $d, $d, $d, 90, 90)
    $path.CloseFigure()

    $brushBg = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        $rect,
        [System.Drawing.Color]::FromArgb(255, 15, 23, 42),
        [System.Drawing.Color]::FromArgb(255, 30, 58, 138),
        45
    )
    $g.FillPath($brushBg, $path)

    $penBorder = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(200, 56, 189, 248), [float][Math]::Max(1.0, $size * 0.04))
    $g.DrawPath($penBorder, $path)

    $cx = $size / 2.0
    $cy = $size * 0.66
    $penArc = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 56, 189, 248), [float][Math]::Max(1.5, $size * 0.075))
    $penArc.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $penArc.EndCap = [System.Drawing.Drawing2D.LineCap]::Round

    $r1 = $size * 0.16
    $g.DrawArc($penArc, [float]($cx - $r1), [float]($cy - $r1), [float](2 * $r1), [float](2 * $r1), 225, 90)
    $r2 = $size * 0.28
    $g.DrawArc($penArc, [float]($cx - $r2), [float]($cy - $r2), [float](2 * $r2), [float](2 * $r2), 225, 90)

    $penArcOuter = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 34, 197, 94), [float][Math]::Max(1.5, $size * 0.075))
    $penArcOuter.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $penArcOuter.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $r3 = $size * 0.40
    $g.DrawArc($penArcOuter, [float]($cx - $r3), [float]($cy - $r3), [float](2 * $r3), [float](2 * $r3), 225, 90)

    $dotR = [Math]::Max(1.5, $size * 0.065)
    $dotBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 248, 250, 252))
    $g.FillEllipse($dotBrush, [float]($cx - $dotR), [float]($cy - $dotR), [float](2 * $dotR), [float](2 * $dotR))

    $dotBrush.Dispose(); $penArcOuter.Dispose(); $penArc.Dispose(); $penBorder.Dispose(); $brushBg.Dispose(); $path.Dispose(); $g.Dispose()
    return $bmp
}

$sizes = @(16, 32, 48, 256)
$images = @()
foreach ($s in $sizes) {
    $bmp = New-IconBitmap $s
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $images += [pscustomobject]@{ Size = $s; Bytes = $ms.ToArray() }
    $ms.Dispose(); $bmp.Dispose()
}

$fs = [System.IO.File]::Create($OutPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$images.Count)
$offset = 6 + (16 * $images.Count)
foreach ($img in $images) {
    $dim = if ($img.Size -ge 256) { [byte]0 } else { [byte]$img.Size }
    $bw.Write($dim); $bw.Write($dim); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]$img.Bytes.Length); $bw.Write([uint32]$offset)
    $offset += $img.Bytes.Length
}
foreach ($img in $images) { $bw.Write($img.Bytes) }
$bw.Close(); $fs.Close()
Write-Output ("ICON_SIZE=" + (Get-Item $OutPath).Length)

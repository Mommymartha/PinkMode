Add-Type -AssemblyName System.Drawing

$outDir = Join-Path $PSScriptRoot "src\PinkMode\Assets"
if (!(Test-Path $outDir)) {
    New-Item -ItemType Directory -Path $outDir -Force | Out-Null
}
$outPath = Join-Path $outDir "pinkmode.ico"

function New-IconPngBytes([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = $size * 0.05
    $rect = New-Object System.Drawing.RectangleF($pad, $pad, ($size - 2 * $pad), ($size - 2 * $pad))
    $r = $size * 0.24

    # Rounded squircle background path
    $bgPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $bgPath.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
    $bgPath.AddArc($rect.Right - $d, $rect.Y, $d, $d, 270, 90)
    $bgPath.AddArc($rect.Right - $d, $rect.Bottom - $d, $d, $d, 0, 90)
    $bgPath.AddArc($rect.X, $rect.Bottom - $d, $d, $d, 90, 90)
    $bgPath.CloseFigure()

    # Dark cherry velvet gradient fill
    $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.PointF(0, 0)),
        (New-Object System.Drawing.PointF($size, $size)),
        [System.Drawing.Color]::FromArgb(255, 68, 16, 42),
        [System.Drawing.Color]::FromArgb(255, 22, 5, 14)
    )
    $g.FillPath($bgBrush, $bgPath)

    # Glossy pink border rim
    $penWidth = [Math]::Max(1.0, $size * 0.04)
    $borderPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(230, 255, 128, 184), $penWidth)
    $g.DrawPath($borderPen, $bgPath)

    # Luxury glossy pink heart centered
    $s = $size
    $heartPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $heartPath.AddBezier(
        (New-Object System.Drawing.PointF(($s * 0.50), ($s * 0.78))),
        (New-Object System.Drawing.PointF(($s * 0.16), ($s * 0.56))),
        (New-Object System.Drawing.PointF(($s * 0.14), ($s * 0.27))),
        (New-Object System.Drawing.PointF(($s * 0.34), ($s * 0.26)))
    )
    $heartPath.AddBezier(
        (New-Object System.Drawing.PointF(($s * 0.34), ($s * 0.26))),
        (New-Object System.Drawing.PointF(($s * 0.43), ($s * 0.26))),
        (New-Object System.Drawing.PointF(($s * 0.48), ($s * 0.33))),
        (New-Object System.Drawing.PointF(($s * 0.50), ($s * 0.39)))
    )
    $heartPath.AddBezier(
        (New-Object System.Drawing.PointF(($s * 0.50), ($s * 0.39))),
        (New-Object System.Drawing.PointF(($s * 0.52), ($s * 0.33))),
        (New-Object System.Drawing.PointF(($s * 0.57), ($s * 0.26))),
        (New-Object System.Drawing.PointF(($s * 0.66), ($s * 0.26)))
    )
    $heartPath.AddBezier(
        (New-Object System.Drawing.PointF(($s * 0.66), ($s * 0.26))),
        (New-Object System.Drawing.PointF(($s * 0.86), ($s * 0.27))),
        (New-Object System.Drawing.PointF(($s * 0.84), ($s * 0.56))),
        (New-Object System.Drawing.PointF(($s * 0.50), ($s * 0.78)))
    )
    $heartPath.CloseFigure()

    $heartBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.PointF(($s * 0.25), ($s * 0.22))),
        (New-Object System.Drawing.PointF(($s * 0.72), ($s * 0.80))),
        [System.Drawing.Color]::FromArgb(255, 255, 182, 217),
        [System.Drawing.Color]::FromArgb(255, 224, 48, 124)
    )
    $g.FillPath($heartBrush, $heartPath)

    # Subtle glossy highlight dot
    $hlBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(145, 255, 255, 255))
    $g.FillEllipse($hlBrush, ($s * 0.29), ($s * 0.33), ($s * 0.13), ($s * 0.08))

    # Tiny diamond sparkle top-right
    if ($size -ge 32) {
        $cx = $s * 0.74
        $cy = $s * 0.21
        $arm = $s * 0.08
        $mid = $s * 0.022
        $sparkle = @(
            (New-Object System.Drawing.PointF($cx, ($cy - $arm))),
            (New-Object System.Drawing.PointF(($cx + $mid), ($cy - $mid))),
            (New-Object System.Drawing.PointF(($cx + $arm), $cy)),
            (New-Object System.Drawing.PointF(($cx + $mid), ($cy + $mid))),
            (New-Object System.Drawing.PointF($cx, ($cy + $arm))),
            (New-Object System.Drawing.PointF(($cx - $mid), ($cy + $mid))),
            (New-Object System.Drawing.PointF(($cx - $arm), $cy)),
            (New-Object System.Drawing.PointF(($cx - $mid), ($cy - $mid)))
        )
        $spBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(235, 255, 225, 240))
        $g.FillPolygon($spBrush, $sparkle)
        $spBrush.Dispose()
    }

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bytes = $ms.ToArray()

    $ms.Dispose()
    $hlBrush.Dispose()
    $heartBrush.Dispose()
    $heartPath.Dispose()
    $borderPen.Dispose()
    $bgBrush.Dispose()
    $bgPath.Dispose()
    $g.Dispose()
    $bmp.Dispose()
    return ,$bytes
}

$sizes = @(16, 32, 48, 64, 256)
$entries = @()
foreach ($sz in $sizes) {
    $data = New-IconPngBytes -size $sz
    $entries += [pscustomobject]@{ Size = $sz; Data = $data }
}

$fs = [System.IO.File]::Create($outPath)
$bw = New-Object System.IO.BinaryWriter($fs)
# ICONDIR header
$bw.Write([uint16]0)   # Reserved
$bw.Write([uint16]1)   # Type: icon
$bw.Write([uint16]$entries.Count)

$offset = 6 + (16 * $entries.Count)
foreach ($e in $entries) {
    $dim = if ($e.Size -ge 256) { [byte]0 } else { [byte]$e.Size }
    $bw.Write($dim)
    $bw.Write($dim)
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]32)
    $bw.Write([uint32]$e.Data.Length)
    $bw.Write([uint32]$offset)
    $offset += $e.Data.Length
}
foreach ($e in $entries) {
    $bw.Write($e.Data)
}
$bw.Close()
$fs.Close()
Write-Host "Generated $outPath ($((Get-Item $outPath).Length) bytes)"

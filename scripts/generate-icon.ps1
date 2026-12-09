$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$outIco = Join-Path $root "assets\Hannah.ico"
New-Item -ItemType Directory -Path (Split-Path -Parent $outIco) -Force | Out-Null

function New-RoundedRectPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $d = $r * 2.0
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Add-RoundedCorner([System.Drawing.Graphics]$g, [System.Drawing.Pen]$pen, [float]$x1, [float]$y1, [float]$x2, [float]$y2, [float]$x3, [float]$y3) {
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    try {
        $path.AddLine($x1, $y1, $x2, $y2)
        $path.AddLine($x2, $y2, $x3, $y3)
        $g.DrawPath($pen, $path)
    } finally {
        $path.Dispose()
    }
}

function Render-IconPng([int]$size) {
    $bmp = [System.Drawing.Bitmap]::new($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        try {
            $g.Clear([System.Drawing.Color]::Transparent)
            $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
            $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            # Official logo viewBox is 1024x1024
            $s = $size / 1024.0

            # Rounded black squircle tile matching official logo
            $tilePath = New-RoundedRectPath (28 * $s) (28 * $s) (968 * $s) (968 * $s) (210 * $s)
            try {
                $bgBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(0, 0, 0))
                $g.FillPath($bgBrush, $tilePath)
                $bgBrush.Dispose()
            } finally {
                $tilePath.Dispose()
            }

            # Outer white ring: cx=512 cy=512 r=405 stroke-width=44
            $ringR = 405 * $s
            $ringW = [Math]::Max(1.4, 44 * $s)
            $ringPen = [System.Drawing.Pen]::new([System.Drawing.Color]::White, [float]$ringW)
            $g.DrawEllipse($ringPen, [float]((512 * $s) - $ringR), [float]((512 * $s) - $ringR), [float]($ringR * 2), [float]($ringR * 2))
            $ringPen.Dispose()

            # Four rounded white viewfinder brackets (omitted below 20px so center silhouette stays sharp)
            if ($size -ge 20) {
                $brkW = [Math]::Max(1.2, 34 * $s)
                $brkPen = [System.Drawing.Pen]::new([System.Drawing.Color]::White, [float]$brkW)
                $brkPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
                $brkPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
                $brkPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round

                $rArc = 40 * $s
                # Top-left: (420,300) -> (340,300) Q(300,300)->(300,340) -> (300,420)
                $tl = [System.Drawing.Drawing2D.GraphicsPath]::new()
                $tl.AddLine([float](420 * $s), [float](300 * $s), [float](340 * $s), [float](300 * $s))
                $tl.AddArc([float](300 * $s), [float](300 * $s), [float]($rArc * 2), [float]($rArc * 2), 270, -90)
                $tl.AddLine([float](300 * $s), [float](340 * $s), [float](300 * $s), [float](420 * $s))
                $g.DrawPath($brkPen, $tl); $tl.Dispose()

                # Top-right: (604,300) -> (684,300) Q(724,300)->(724,340) -> (724,420)
                $tr = [System.Drawing.Drawing2D.GraphicsPath]::new()
                $tr.AddLine([float](604 * $s), [float](300 * $s), [float](684 * $s), [float](300 * $s))
                $tr.AddArc([float]((724 - 80) * $s), [float](300 * $s), [float]($rArc * 2), [float]($rArc * 2), 270, 90)
                $tr.AddLine([float](724 * $s), [float](340 * $s), [float](724 * $s), [float](420 * $s))
                $g.DrawPath($brkPen, $tr); $tr.Dispose()

                # Bottom-left: (300,604) -> (300,684) Q(300,724)->(340,724) -> (420,724)
                $bl = [System.Drawing.Drawing2D.GraphicsPath]::new()
                $bl.AddLine([float](300 * $s), [float](604 * $s), [float](300 * $s), [float](684 * $s))
                $bl.AddArc([float](300 * $s), [float]((724 - 80) * $s), [float]($rArc * 2), [float]($rArc * 2), 180, -90)
                $bl.AddLine([float](340 * $s), [float](724 * $s), [float](420 * $s), [float](724 * $s))
                $g.DrawPath($brkPen, $bl); $bl.Dispose()

                # Bottom-right: (724,604) -> (724,684) Q(724,724)->(684,724) -> (604,724)
                $br = [System.Drawing.Drawing2D.GraphicsPath]::new()
                $br.AddLine([float](724 * $s), [float](604 * $s), [float](724 * $s), [float](684 * $s))
                $br.AddArc([float]((724 - 80) * $s), [float]((724 - 80) * $s), [float]($rArc * 2), [float]($rArc * 2), 0, 90)
                $br.AddLine([float](684 * $s), [float](724 * $s), [float](604 * $s), [float](724 * $s))
                $g.DrawPath($brkPen, $br); $br.Dispose()

                $brkPen.Dispose()
            }

            # Center rounded upward white triangle:
            # M 512 365 L 682 640 Q 694 660 670 660 H 354 Q 330 660 342 640 Z
            $tri = [System.Drawing.Drawing2D.GraphicsPath]::new()
            try {
                $tri.AddPolygon([System.Drawing.PointF[]]@(
                    [System.Drawing.PointF]::new(512 * $s, 365 * $s),
                    [System.Drawing.PointF]::new(684 * $s, 654 * $s),
                    [System.Drawing.PointF]::new(340 * $s, 654 * $s)))
                $triBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::White)
                $triPen = [System.Drawing.Pen]::new([System.Drawing.Color]::White, [float]([Math]::Max(1.0, 22 * $s)))
                $triPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
                $g.FillPath($triBrush, $tri)
                $g.DrawPath($triPen, $tri)
                $triPen.Dispose()
                $triBrush.Dispose()
            } finally {
                $tri.Dispose()
            }
        } finally {
            $g.Dispose()
        }

        $ms = [System.IO.MemoryStream]::new()
        try {
            $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
            [byte[]]$pngBytes = $ms.ToArray()
            return ,$pngBytes
        } finally {
            $ms.Dispose()
        }
    } finally {
        $bmp.Dispose()
    }
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$frames = foreach ($sz in $sizes) {
    [PSCustomObject]@{ Size = $sz; Data = ([byte[]](Render-IconPng $sz)) }
}

$fs = [System.IO.File]::Create($outIco)
try {
    $bw = [System.IO.BinaryWriter]::new($fs)
    try {
        # ICONDIR header: reserved=0, type=1 (icon), count=frames.Count
        $bw.Write([uint16]0)
        $bw.Write([uint16]1)
        $bw.Write([uint16]$frames.Count)

        $offset = 6 + (16 * $frames.Count)
        foreach ($frame in $frames) {
            [byte[]]$bytes = $frame.Data
            $dimByte = if ($frame.Size -ge 256) { [byte]0 } else { [byte]$frame.Size }
            $bw.Write($dimByte)              # bWidth
            $bw.Write($dimByte)              # bHeight
            $bw.Write([byte]0)               # bColorCount
            $bw.Write([byte]0)               # bReserved
            $bw.Write([uint16]1)             # wPlanes
            $bw.Write([uint16]32)            # wBitCount
            $bw.Write([uint32]$bytes.Length) # dwBytesInRes
            $bw.Write([uint32]$offset)       # dwImageOffset
            $offset += $bytes.Length
        }
        foreach ($frame in $frames) {
            [byte[]]$bytes = $frame.Data
            $bw.Write($bytes, 0, $bytes.Length)
        }
    } finally {
        $bw.Dispose()
    }
} finally {
    $fs.Dispose()
}

Write-Host ("Generated multi-resolution icon -> {0} ({1:N0} bytes, sizes={2})" -f $outIco, (Get-Item $outIco).Length, ($sizes -join ','))

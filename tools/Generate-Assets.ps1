[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$assetDir = Join-Path $repoRoot "src\FocusForge.App\Assets"
New-Item -ItemType Directory -Force -Path $assetDir | Out-Null

Add-Type -AssemblyName System.Drawing

function New-Bitmap([int]$w, [int]$h) {
    $bmp = [System.Drawing.Bitmap]::new($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $bmp.SetResolution(96, 96)
    return $bmp
}

function New-Brush([string]$hex) {
    return [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml($hex))
}

function Draw-RoundedRect($g, $brush, [float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    $g.FillPath($brush, $path)
    $path.Dispose()
}

function Save-PageArt([string]$name, [string]$title, [string]$accent, [string]$kind) {
    $bmp = New-Bitmap 720 360
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::FromArgb(18, 22, 28))

    $bg1 = New-Brush "#14181f"
    $bg2 = New-Brush "#202832"
    Draw-RoundedRect $g $bg2 18 18 684 324 28

    $accentBrush = New-Brush $accent
    $softAccent = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(55, [System.Drawing.ColorTranslator]::FromHtml($accent)))
    $white = New-Brush "#f6f8fb"
    $muted = New-Brush "#9aa8b8"
    $linePen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(80, 246, 248, 251), 5)
    $thinPen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(80, [System.Drawing.ColorTranslator]::FromHtml($accent)), 3)

    $fontBig = [System.Drawing.Font]::new("Segoe UI", 34, [System.Drawing.FontStyle]::Bold)
    $fontSmall = [System.Drawing.Font]::new("Segoe UI", 13, [System.Drawing.FontStyle]::Regular)
    $fontMono = [System.Drawing.Font]::new("Consolas", 48, [System.Drawing.FontStyle]::Bold)

    $g.DrawString($title, $fontBig, $white, 46, 42)
    $g.DrawString("FocusForge Timer", $fontSmall, $muted, 50, 90)

    switch ($kind) {
        "dashboard" {
            Draw-RoundedRect $g $softAccent 440 64 184 184 92
            $g.DrawEllipse($linePen, 470, 94, 124, 124)
            $g.DrawLine($linePen, 532, 156, 532, 112)
            $g.DrawLine($linePen, 532, 156, 570, 178)
            Draw-RoundedRect $g $accentBrush 78 178 96 54 14
            Draw-RoundedRect $g $softAccent 190 178 126 54 14
            Draw-RoundedRect $g $softAccent 78 248 238 26 10
        }
        "timer" {
            $g.DrawString("25:00", $fontMono, $white, 68, 160)
            Draw-RoundedRect $g $accentBrush 500 72 78 34 12
            $g.DrawEllipse($linePen, 450, 112, 168, 168)
            $g.DrawLine($linePen, 534, 196, 534, 142)
        }
        "study" {
            Draw-RoundedRect $g $softAccent 420 74 188 210 18
            Draw-RoundedRect $g $accentBrush 446 104 136 20 8
            for ($i = 0; $i -lt 5; $i++) { Draw-RoundedRect $g $white 446 (146 + $i * 26) 116 8 4 }
            $g.DrawString("20", $fontMono, $white, 88, 156)
        }
        "planner" {
            for ($i = 0; $i -lt 4; $i++) {
                $y = 72 + $i * 58
                $g.DrawLine($thinPen, 430, $y + 16, 618, $y + 16)
                Draw-RoundedRect $g $(if ($i -eq 1) { $accentBrush } else { $softAccent }) 452 $y 132 34 10
            }
            $g.DrawString("09:00", $fontSmall, $muted, 72, 172)
            $g.DrawString("Deep Work", $fontBig, $white, 72, 192)
        }
        "workout" {
            $g.DrawString("WORK", $fontBig, $white, 72, 166)
            $g.DrawString("20", $fontMono, $accentBrush, 514, 128)
            $g.DrawLine($linePen, 432, 218, 604, 218)
            $g.DrawLine($linePen, 456, 218, 456, 170)
            $g.DrawLine($linePen, 580, 218, 580, 170)
        }
        "settings" {
            $g.DrawEllipse($linePen, 470, 92, 132, 132)
            $g.DrawEllipse([System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml($accent), 10), 510, 132, 52, 52)
            Draw-RoundedRect $g $softAccent 76 170 224 34 12
            Draw-RoundedRect $g $accentBrush 76 224 154 34 12
        }
        "snake" {
            $cell = 26
            $pts = @(@(432,94),@(458,94),@(484,94),@(484,120),@(510,120),@(536,120),@(562,120))
            foreach ($p in $pts) { Draw-RoundedRect $g $accentBrush $p[0] $p[1] 22 22 7 }
            Draw-RoundedRect $g $white 596 204 18 18 6
            $g.DrawString("SNAKE", $fontBig, $white, 72, 166)
        }
    }

    $fontBig.Dispose(); $fontSmall.Dispose(); $fontMono.Dispose()
    $linePen.Dispose(); $thinPen.Dispose()
    $bg1.Dispose(); $bg2.Dispose(); $accentBrush.Dispose(); $softAccent.Dispose(); $white.Dispose(); $muted.Dispose()
    $g.Dispose()
    $bmp.Save((Join-Path $assetDir "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

function Save-Icon {
    $sizes = @(256, 128, 64, 48, 32, 16)
    $pngs = @()
    foreach ($s in $sizes) {
        $bmp = New-Bitmap $s $s
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.Clear([System.Drawing.Color]::Transparent)
        $blue = New-Brush "#3f8cff"
        $dark = New-Brush "#101821"
        $orange = New-Brush "#ffb03a"
        Draw-RoundedRect $g $dark ($s * .08) ($s * .08) ($s * .84) ($s * .84) ($s * .18)
        Draw-RoundedRect $g $blue ($s * .18) ($s * .18) ($s * .64) ($s * .64) ($s * .32)
        $pen = [System.Drawing.Pen]::new([System.Drawing.Color]::White, [Math]::Max(2, $s * .045))
        $g.DrawEllipse($pen, $s * .29, $s * .29, $s * .42, $s * .42)
        $g.DrawLine($pen, $s * .50, $s * .50, $s * .50, $s * .34)
        $g.DrawLine($pen, $s * .50, $s * .50, $s * .62, $s * .58)
        Draw-RoundedRect $g $orange ($s * .61) ($s * .61) ($s * .17) ($s * .17) ($s * .05)
        $tmp = Join-Path $assetDir "icon-$s.png"
        $bmp.Save($tmp, [System.Drawing.Imaging.ImageFormat]::Png)
        $pngs += $tmp
        $pen.Dispose(); $blue.Dispose(); $dark.Dispose(); $orange.Dispose(); $g.Dispose(); $bmp.Dispose()
    }

    $ico = Join-Path $assetDir "FocusForge.ico"
    $fs = [System.IO.File]::Create($ico)
    $bw = [System.IO.BinaryWriter]::new($fs)
    $bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$pngs.Count)
    $offset = 6 + (16 * $pngs.Count)
    $bytes = @()
    foreach ($png in $pngs) { $bytes += ,[System.IO.File]::ReadAllBytes($png) }
    for ($i = 0; $i -lt $pngs.Count; $i++) {
        $s = $sizes[$i]
        $bw.Write([byte]$(if ($s -eq 256) { 0 } else { $s }))
        $bw.Write([byte]$(if ($s -eq 256) { 0 } else { $s }))
        $bw.Write([byte]0); $bw.Write([byte]0)
        $bw.Write([UInt16]1); $bw.Write([UInt16]32)
        $bw.Write([UInt32]$bytes[$i].Length)
        $bw.Write([UInt32]$offset)
        $offset += $bytes[$i].Length
    }
    foreach ($b in $bytes) { $bw.Write($b) }
    $bw.Dispose(); $fs.Dispose()
    foreach ($png in $pngs) { Remove-Item $png -Force }
}

Save-Icon
Save-PageArt "dashboard" "Command Center" "#4aa3ff" "dashboard"
Save-PageArt "timer" "Precision Timer" "#ffb03a" "timer"
Save-PageArt "study" "Study Flow" "#4fd18b" "study"
Save-PageArt "planner" "Time Blocks" "#b78cff" "planner"
Save-PageArt "workout" "Interval Engine" "#ff6b5f" "workout"
Save-PageArt "settings" "Control Room" "#5dd6d6" "settings"
Save-PageArt "snake" "Mind Snake" "#7ee34d" "snake"

Write-Host "Generated app artwork in $assetDir"

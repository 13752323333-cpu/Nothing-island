[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Directory,
    [ValidateRange(1,99)][int]$Edition = 14,
    [int]$Triangles = 117454,
    [int]$Materials = 4,
    [string]$Blender = '5.3',
    [string]$PreviousDirectory,
    [string]$ReferencePath
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$dir = (Resolve-Path -LiteralPath $Directory).Path
$number = ($Edition.ToString('D2').ToCharArray() -join ' ')
$count = $Triangles.ToString('N0', [Globalization.CultureInfo]::InvariantCulture)
$dot = [char]0x2022
$target = Join-Path $dir 'Muguet.png'
$sheet = [Drawing.Bitmap]::new(2600,1140)
$g = [Drawing.Graphics]::FromImage($sheet)

function Add-MuguetType($content,$x,$y,$sz,$ink,$bold) {
    $font = [Drawing.Font]::new('Segoe UI',$sz,[Drawing.FontStyle]$bold,[Drawing.GraphicsUnit]::Pixel)
    $brush = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($ink))
    try { $g.DrawString($content,$font,$brush,$x,$y) }
    finally { $font.Dispose(); $brush.Dispose() }
}

try {
    $g.Clear([Drawing.Color]::FromArgb(26,32,38))
    $g.InterpolationMode = 'HighQualityBicubic'
    $g.TextRenderingHint = 'AntiAliasGridFit'
    Add-MuguetType "M U G U E T    /    $number" 36 24 36 '#f3f1e1' 'Bold'
    Add-MuguetType "LILY OF THE VALLEY     $dot     PORTRAIT STUDY" 475 35 22 '#aabcae' 'Regular'
    Add-MuguetType "$count TRIS      /      $Materials FBX MATERIALS      /      BLENDER $Blender" 1810 36 23 '#aabcae' 'Regular'

    $panels = [ordered]@{
        Front        = '01    FRONT'
        ThreeQuarter = '02    THREE-QUARTER'
        Profile      = '03    PROFILE'
        Topology     = '04    RETOPOLOGY'
    }
    $x = 40
    foreach ($entry in $panels.GetEnumerator()) {
        Add-MuguetType $entry.Value ($x-3) 108 24 '#e7e9e4' 'Bold'
        $im = [Drawing.Image]::FromFile((Join-Path $dir ($entry.Key + '.png')))
        try { $g.DrawImage($im,$x,157,616,847) }
        finally { $im.Dispose() }
        $x += 634
    }
    $g.DrawLine([Drawing.Pens]::DimGray,40,1040,2560,1040)
    Add-MuguetType 'K O N G L I N G      /      C H A R A C T E R      A T E L I E R' 36 1075 20 '#b3c0bb' 'Regular'
    Add-MuguetType "SILVER HAIR      $dot      PERIDOT EYES      $dot      AMBER CLASP" 1912 1075 20 '#c6b892' 'Regular'
    $sheet.Save($target,[Drawing.Imaging.ImageFormat]::Png)
}
finally { $g.Dispose(); $sheet.Dispose() }


# One shared projection for all three views. No stretching or fitting per feature.
$refPath = if ($ReferencePath) {
    (Resolve-Path -LiteralPath $ReferencePath).Path
} else { Join-Path $dir 'Reference.png' }
if (Test-Path -LiteralPath $refPath) {
    $ref = [Drawing.Bitmap]::new($refPath)
    $fitting = [Drawing.Bitmap]::new(1512,2274)
    $g = [Drawing.Graphics]::FromImage($fitting)
    $alpha = [Drawing.Imaging.ColorMatrix]::new()
    $alpha.Matrix33 = 0.40
    $attr = [Drawing.Imaging.ImageAttributes]::new()
    $attr.SetColorMatrix($alpha)
    $g.Clear([Drawing.Color]::FromArgb(26,32,38))
    $g.InterpolationMode = 'HighQualityBicubic'
    $g.TextRenderingHint = 'AntiAliasGridFit'
    try {
        if ($ref.Width*9 -ne $ref.Height*16) { throw 'Use the original 16:9 turnaround.' }
        $scale = $ref.Width / 1024.0
        $i = 0
        foreach ($p in (@('Front',135),@('ThreeQuarter',386),@('Profile',637))) {
            $x = 20+498*$i
            $img = [Drawing.Bitmap]::new((Join-Path $dir ($p[0]+'.png')))
            $photo = [Drawing.Bitmap]::new(480,700)
            $shot = [Drawing.Bitmap]::new(480,700)
            $reg = [Drawing.Graphics]::FromImage($photo)
            $res = [Drawing.Graphics]::FromImage($shot)
            try {
                $reg.InterpolationMode = $res.InterpolationMode = 'HighQualityBicubic'
                $rect = [Drawing.RectangleF]::new(0,0,480,700)
                $roi = [Drawing.RectangleF]::new(($p[1]-120)*$scale,123*$scale,240*$scale,350*$scale)
                $unit = $img.Height / 353.0
                $view = [Drawing.RectangleF]::new(($img.Width/2-120*$unit),.5*$unit,240*$unit,350*$unit)
                $reg.DrawImage($ref,$rect,$roi,[Drawing.GraphicsUnit]::Pixel)
                $res.DrawImage($img,$rect,$view,[Drawing.GraphicsUnit]::Pixel)
                Add-MuguetType ('0'+($i+1)+'    /    '+$p[0].ToUpperInvariant()+'      '+$dot+'      REFERENCE') ($x-3) 14 21 '#c9d6cb' 'Bold'
                $g.DrawImageUnscaled($photo,$x,51)
                Add-MuguetType ("MUGUET   $number      /      CYCLES") ($x-3) 764 21 '#f3f1e1' 'Bold'
                $g.DrawImageUnscaled($shot,$x,801)
                Add-MuguetType 'OVERLAY     /     40% REFERENCE' ($x-3) 1514 21 '#ccb989' 'Bold'
                $g.DrawImageUnscaled($shot,$x,1551)
                $g.DrawImage($photo,[Drawing.Rectangle]::new($x,1551,480,700),0,0,480,700,[Drawing.GraphicsUnit]::Pixel,$attr)
                # Fixed RGB samples, every two design pixels. For trend checks only.
                [long]$acc = 0
                for ($iy=2;$iy -lt 700;$iy+=4) {
                    for ($ix=2;$ix -lt 480;$ix+=4) {
                        $a=$photo.GetPixel($ix,$iy)
                        $b=$shot.GetPixel($ix,$iy)
                        $acc += [Math]::Abs($a.R-$b.R)+[Math]::Abs($a.G-$b.G)+[Math]::Abs($a.B-$b.B)
                    }
                }
                Write-Host $p[0] 'RGB MAE / 255' ([Math]::Round($acc/(120*175*3),3))
                # Fixed face regions on the 1024 x 576 design plate.
                $left = @(60,36,27)[$i]
                $right = @(180,155,89)[$i]
                [long]$faceError = 0
                for ($iy=226; $iy -lt 442; $iy++) {
                    for ($ix=2*$left; $ix -lt 2*$right; $ix++) {
                        $a=$photo.GetPixel($ix,$iy)
                        $b=$shot.GetPixel($ix,$iy)
                        $faceError += [Math]::Abs($a.R-$b.R)+[Math]::Abs($a.G-$b.G)+[Math]::Abs($a.B-$b.B)
                    }
                }
                Write-Host $p[0] 'Face RGB MAE / 255' ([Math]::Round($faceError/(2*($right-$left)*216*3),3))
            } finally {
                $reg.Dispose(); $res.Dispose(); $img.Dispose(); $shot.Dispose(); $photo.Dispose()
            }
            $i++
        }
        $fitting.Save((Join-Path $dir 'Fitting.png'),[Drawing.Imaging.ImageFormat]::Png)
    } finally { $g.Dispose(); $fitting.Dispose(); $attr.Dispose(); $ref.Dispose() }
}

# Optional private comparison. Each row uses the same fixed crop and scale.
if ($PreviousDirectory -and (Test-Path -LiteralPath $refPath)) {
    $previous = (Resolve-Path -LiteralPath $PreviousDirectory).Path
    $review = [Drawing.Bitmap]::new(1560,1390)
    $g = [Drawing.Graphics]::FromImage($review)
    try {
        $g.Clear([Drawing.Color]::FromArgb(26,32,38))
        $g.InterpolationMode = 'HighQualityBicubic'
        $g.TextRenderingHint = 'AntiAliasGridFit'
        $views = @('Front','ThreeQuarter','Profile')
        $labels = @('REFERENCE', (Split-Path -Leaf $previous).ToUpperInvariant(), "MUGUET $Edition")
        for ($row=0; $row -lt 3; $row++) {
            $y = 12 + $row*456
            for ($col=0; $col -lt 3; $col++) {
                $x = 20 + $col*512
                $shift = @(0,-21,-39)[$col]
                $source = switch ($row) {
                    0 { $refPath }
                    1 { Join-Path $previous ($views[$col]+'.png') }
                    2 { Join-Path $dir ($views[$col]+'.png') }
                }
                $img = [Drawing.Image]::FromFile($source)
                try {
                    if ($row -eq 0) {
                        $u = $img.Width/1024.0
                        $cx = @(135,386,637)[$col]*$u
                        $top = 222*$u
                    } else {
                        $u = $img.Height/353.0
                        $cx = $img.Width/2
                        $top = 99.5*$u
                    }
                    $roi = [Drawing.RectangleF]::new(($cx+($shift-82.5)*$u),$top,(165*$u),(130*$u))
                    $rect = [Drawing.RectangleF]::new($x,($y+41),495,390)
                    $g.DrawImage($img,$rect,$roi,[Drawing.GraphicsUnit]::Pixel)
                    $title = $labels[$row]+'     '+$dot+'     '+$views[$col].ToUpperInvariant()
                    Add-MuguetType $title ($x-3) $y 21 '#f3f1e1' 'Bold'
                } finally { $img.Dispose() }
            }
        }
        $review.Save((Join-Path $dir 'FaceReview.png'),[Drawing.Imaging.ImageFormat]::Png)
    } finally { $g.Dispose(); $review.Dispose() }
}

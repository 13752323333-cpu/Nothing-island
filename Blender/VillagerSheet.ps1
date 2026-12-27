[CmdletBinding()]
param([string]$Directory = "Build/Villagers")

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$root = (Resolve-Path -LiteralPath $Directory).Path
$names = "苔青","沈简","陶伯","阿棠","洪九","陆婆婆","闻榫"
$jobs = "守苔人","装帧师","老船夫","花匠","铸铃匠","观星人","木匠"
$angles = "正面","斜侧","侧面","背面"
$ink = [Drawing.ColorTranslator]::FromHtml("#F2DDB2")
$muted = [Drawing.ColorTranslator]::FromHtml("#BDCBCA")
$serif = "SimSun"
$sans = "Microsoft YaHei UI"

function Add-IsleText($g, $words, $x, $y, $size, $rgb, $typeface, $bold = $false, $center = $true) {
    $style = if ($bold) { [Drawing.FontStyle]::Bold } else { [Drawing.FontStyle]::Regular }
    $font = [Drawing.Font]::new($typeface, [single]$size, $style, [Drawing.GraphicsUnit]::Pixel)
    $brush = [Drawing.SolidBrush]::new($rgb)
    $format = [Drawing.StringFormat]::new()
    if ($center) { $format.Alignment = [Drawing.StringAlignment]::Center }
    $format.LineAlignment = [Drawing.StringAlignment]::Center
    $g.DrawString($words, $font, $brush, [Drawing.PointF]::new($x, $y), $format)
    $format.Dispose()
    $brush.Dispose()
    $font.Dispose()
}

function Add-IsleLight($g, $x, $y, $width, $height, $color) {
    $path = [Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddEllipse([single]($x-$width/2), [single]($y-$height/2), [single]$width, [single]$height)
    $brush = [Drawing.Drawing2D.PathGradientBrush]::new($path)
    $brush.CenterColor = $color
    $brush.SurroundColors = [Drawing.Color[]]@([Drawing.Color]::FromArgb(0, $color))
    $g.FillPath($brush, $path)
    $brush.Dispose()
    $path.Dispose()
}

function New-IsleBoard($w,$h) {
    $script:board = [Drawing.Bitmap]::new($w,$h,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $script:g = [Drawing.Graphics]::FromImage($board)
    $g.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.TextRenderingHint = [Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $bg = [Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.Rectangle]::new(0,0,$w,$h),
        [Drawing.ColorTranslator]::FromHtml("#1C2A32"), [Drawing.ColorTranslator]::FromHtml("#26363E"),
        [Drawing.Drawing2D.LinearGradientMode]::Vertical)
    $g.FillRectangle($bg,0,0,$w,$h)
    $bg.Dispose()
    Add-IsleLight $g ($w/2) ($h*.46) ($w*2.1) ($h*1.24) ([Drawing.Color]::FromArgb(136,81,104,111))
}
function Save-IsleBoard($name, $small) {
    $board.Save((Join-Path $root ($name+".png")), [Drawing.Imaging.ImageFormat]::Png)
    $preview = [Drawing.Bitmap]::new($small, [int]($board.Height*$small/$board.Width))
    $pg = [Drawing.Graphics]::FromImage($preview)
    $pg.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $pg.DrawImage($board,0,0,$preview.Width,$preview.Height)
    $preview.Save((Join-Path $root ($name+"-preview.png")), [Drawing.Imaging.ImageFormat]::Png)
    $pg.Dispose()
    $preview.Dispose()
    $g.Dispose()
    $board.Dispose()
}

New-IsleBoard 2560 3840
$rule = [Drawing.Pen]::new([Drawing.Color]::FromArgb(119,229,208,171),2)
$mark = [Drawing.SolidBrush]::new($ink)
Add-IsleText $g "空灵岛 · 村民四视图" 1280 86 85 $ink $serif $true
for($j=0;$j -lt 4;$j++){
    Add-IsleText $g $angles[$j] (368+608*$j) 194 33 $muted $sans
}
for($i=0;$i -lt 7;$i++){
    $label = ($i+1).ToString("00")
    $top = 248+$i*510
    Add-IsleText $g $label 82 ($top+13) 30 $ink "Georgia" $false $false
    Add-IsleText $g $names[$i] 154 ($top+13) 38 $ink $serif $true $false
    $end = 154+($names[$i].Length*40)
    Add-IsleText $g ("·  "+$jobs[$i]) ($end+9) ($top+13) 30 $muted $sans $false $false
    $start = $end+47+($jobs[$i].Length*31)
    $g.DrawLine($rule,($start+19),($top+15),2470,($top+15))
    $g.FillEllipse($mark,($start+16),($top+12),6,6)
    for($j=0;$j -lt 4;$j++){
        $x=368+608*$j
        $foot=$top+478
        $height = if ($i -eq 3) {457} elseif ($i -eq 5) {465} else {483}
        $width=[int]($height*.75)
        $topImage=$foot-[int]($height*.941)
        $file = Join-Path $root ("{0}-{1}.png" -f $label,$j)
        $model = [Drawing.Image]::FromFile($file)
        Add-IsleLight $g $x ($foot-203) 558 470 ([Drawing.Color]::FromArgb(56,111,133,135))
        $platform = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(49,190,198,187))
        $g.FillEllipse($platform, ($x-119), ($foot-16), 238, 35)
        $platform.Dispose()
        Add-IsleLight $g $x $foot 216 33 ([Drawing.Color]::FromArgb(230,11,17,23))
        $g.DrawImage($model,[int]($x-$width/2),[int]$topImage,$width,$height)
        $model.Dispose()
    }
}
$mark.Dispose()
$rule.Dispose()
Save-IsleBoard "Villagers" 1024

# Matching headshots use the same eye line, scale and camera as the viewer.
New-IsleBoard 2600 1992
Add-IsleText $g "空灵岛 · 七岛面容" 1300 93 78 $ink $serif $true
$rule = [Drawing.Pen]::new([Drawing.Color]::FromArgb(99,229,208,171),2)
$edge = [Drawing.Pen]::new([Drawing.Color]::FromArgb(56,229,208,171),2)
$base = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(115,10,22,27))
$g.DrawLine($rule,89,96,855,96)
$g.DrawLine($rule,1745,96,2511,96)
for($i=0;$i -lt 7;$i++){
    $x = if($i -lt 4){ 370+620*$i } else { 680+620*($i-4) }
    $y = if($i -lt 4){ 184 } else { 1072 }
    $label = ($i+1).ToString("00")
    $g.FillRectangle($base,($x-288),$y,576,768)
    Add-IsleLight $g $x ($y+408) 583 860 ([Drawing.Color]::FromArgb(155,94,122,124))
    $model = [Drawing.Image]::FromFile((Join-Path $root ($label+"-portrait0.png")))
    $g.DrawImage($model,($x-288),$y,576,768)
    $g.DrawRectangle($edge,($x-288),$y,576,768)
    $model.Dispose()
    Add-IsleText $g $names[$i] ($x-75) ($y+819) 42 $ink $serif $true
    Add-IsleText $g $jobs[$i] ($x+75) ($y+820) 30 $muted $sans
}
$edge.Dispose()
$base.Dispose()
$rule.Dispose()
Save-IsleBoard "Faces" 1300

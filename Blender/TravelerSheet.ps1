[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Directory,
    [ValidateSet('Both','Muguet','Rowan')][string]$Character = 'Both',
    [ValidateSet('Both','Portrait','Views','Details','Client')][string]$Sheet = 'Both',
    [string]$Blender = '5.3',
    [string]$FlightDirectory
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = (Resolve-Path -LiteralPath $Directory).Path

function Add-TravelerText($canvas,$content,$x,$y,$size,$colour,$style='Regular',$alignRight=$false) {
    $font = [Drawing.Font]::new('Segoe UI',$size,[Drawing.FontStyle]$style,[Drawing.GraphicsUnit]::Pixel)
    $brush = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($colour))
    try {
        if ($alignRight) { $x -= $canvas.MeasureString($content,$font).Width }
        $canvas.DrawString($content,$font,$brush,[single]$x,[single]$y)
    } finally { $brush.Dispose(); $font.Dispose() }
}

function Write-TravelerSheet([string]$name,[bool]$portrait,[bool]$base=$false) {
    $dir = Join-Path $root $name
    $tris = [int](Get-Content -LiteralPath (Join-Path $dir 'Triangles.txt') -Raw)
    $count = $tris.ToString('N0',[Globalization.CultureInfo]::InvariantCulture)
    $title = $name.ToUpperInvariant().ToCharArray() -join ' '
    $version = "BLENDER $Blender"
    $dot = [char]0x2022
    $spec = "$count TRIS      /      6 MATERIALS      /      66 BONES      /      $version"
    if ($base) {
        $set = [ordered]@{ BaseFront='FRONT'; BaseTurn='THREE-QUARTER'; BaseProfile='PROFILE'; BaseBack='BACK' }
        $type = 'FOUNDATION'
        $spec = "9,128 BODY QUADS      /      66 BONES      /      $version"
        $right = "FITTING LAYER       $dot       TOP AND BOTTOM HIDDEN"
        $suffix = 'Foundation'
        $height = 1240
    } elseif ($portrait) {
        $set = [ordered]@{ StudyFront='FRONT'; StudyTurn='THREE-QUARTER'; StudySide='PROFILE'; StudyWire='QUAD CAGE' }
        $type = 'PORTRAIT STUDY'
        $right = "SILVER HAIR       $dot       PERIDOT EYES       $dot       LILY OF THE VALLEY"
        $suffix = 'Portrait'
        $height = 1200
    } else {
        $set = [ordered]@{ FullFront='FRONT'; FullTurn='THREE-QUARTER'; FullProfile='PROFILE'; FullBack='BACK' }
        $type = 'FULL FIGURE'
        $right = if ($name -eq 'Muguet') { "IVORY PETALS       $dot       PEARL WINGS" } else { "SAGE LEAVES       $dot       JADE WINGS" }
        $suffix = 'Views'
        $height = 1110
    }
    $margin = 48
    $gap = 18
    $top = 180
    $bottom = $top + $height
    $width = 2*$margin + 3*$gap
    $images = @()
    try {
        foreach ($p in $set.GetEnumerator()) {
            $im = [Drawing.Image]::FromFile((Join-Path $dir ($p.Key+'.png')))
            $w = [int][Math]::Round($im.Width*$height/$im.Height)
            $images += [PSCustomObject]@{ Image = $im; Title = $p.Value; Width = $w }
            $width += $w
        }
        $bmp = [Drawing.Bitmap]::new($width,($bottom+125))
        $g = [Drawing.Graphics]::FromImage($bmp)
        $rule = [Drawing.Pen]::new([Drawing.Color]::FromArgb(65,80,80),1.5)
        try {
            $g.Clear([Drawing.Color]::FromArgb(25,32,36))
            $g.TextRenderingHint = 'AntiAliasGridFit'
            $g.InterpolationMode = 'HighQualityBicubic'
            $g.PixelOffsetMode = 'HighQuality'
            $edge = $width-$margin
            Add-TravelerText $g $title 43 22 54 '#f2efdc' 'Bold'
            Add-TravelerText $g "K O N G L I N G        /        $type" 445 47 23 '#bbcec0'
            Add-TravelerText $g $spec $edge 46 24 '#aabfb6' 'Regular' $true
            $g.DrawLine($rule,$margin,107,$edge,107)
            $x = $margin
            $i = 1
            foreach ($panel in $images) {
                Add-TravelerText $g ('0'+$i) ($x-3) 127 24 '#d3be8e' 'Bold'
                Add-TravelerText $g $panel.Title ($x+55) 125 26 '#e4ebe5' 'Bold'
                $g.DrawImage($panel.Image,$x,$top,$panel.Width,$height)
                $x += $panel.Width+$gap
                $i++
            }
            $g.DrawLine($rule,$margin,($bottom+38),$edge,($bottom+38))
            Add-TravelerText $g 'K O N G L I N G      /      C H A R A C T E R      A T E L I E R' 45 ($bottom+63) 22 '#a9bcb3'
            Add-TravelerText $g $right $edge ($bottom+62) 22 '#d5c39b' 'Regular' $true
            $target = Join-Path $dir "$name-$suffix.png"
            $bmp.Save($target,[Drawing.Imaging.ImageFormat]::Png)
            Write-Output $target
        } finally { $g.Dispose(); $bmp.Dispose(); $rule.Dispose() }
    } finally {
        foreach ($panel in $images) { $panel.Image.Dispose() }
    }
}

foreach ($name in 'Muguet','Rowan') {
    if ($Sheet -notin 'Details','Client' -and ($Character -eq 'Both' -or $Character -eq $name)) {
        if ($Sheet -ne 'Views') { Write-TravelerSheet $name $true }
        if ($Sheet -ne 'Portrait') {
            Write-TravelerSheet $name $false
            Write-TravelerSheet $name $false $true
        }
    }
}

# Keep the eyes on a common baseline in each row. The source cameras
# frame the boy's taller hair closer to the top of the portrait.
function Write-TravelerComparison([string]$study) {
    $unity = $study -in 'Flight','Fitting','InGame','Hands','Eyes'
    $width = 596
    if ($study -eq 'Fitting') {
        $columns = [ordered]@{ Base='BASE'; Top='TOP'; Bottom='BOTTOM'; Dressed='BOTH LAYERS' }
        $title = 'WARDROBE    /    19'
        $detail = 'UNITY      /      SHARED PLAYER RIG'
        $height = 928
        $output = 'Wardrobe.png'
    } elseif ($study -eq 'Eyes') {
        $columns = [ordered]@{ EyesOpen='OPEN'; EyesHalf='HALF BLINK'; EyesClosed='CLOSED'; EyesAngle='THREE-QUARTER' }
        $title = 'EYELIDS    /    19'
        $detail = 'UNITY      /      IDLE BLINK'
        $height = 294
        $output = 'Eyes.png'
    } elseif ($study -eq 'Hands') {
        $columns = [ordered]@{ IdleHand='RELAXED'; GreetingHand='GREETING'; HoverFeet='HOVER'; GlideFeet='GLIDE' }
        $title = 'HANDS  &  FEET    /    19'
        $detail = 'UNITY      /      IN-MOTION CLOSE-UPS'
        $height = 596
        $output = 'Motion.png'
    } elseif ($study -eq 'InGame') {
        $columns = [ordered]@{ FaceFront='PORTRAIT'; FaceAngle='THREE-QUARTER'; Front='HOVER'; Soar='LIFT' }
        $title = 'PLAYER STUDIES    /    19'
        $detail = 'UNITY      /      REAL-TIME MATERIALS'
        $height = 596
        $output = 'Player.png'
    } elseif ($study -eq 'Base') {
        $columns = [ordered]@{ BaseFront='FRONT'; BaseTurn='THREE-QUARTER'; BaseProfile='PROFILE'; BaseWire='QUAD CAGE' }
        $title = 'FOUNDATION    /    19'
        $detail = "BLENDER $Blender      /      9,128 BODY QUADS      /      66 BONES"
        $height = 1090
        $output = 'Foundation.png'
    } elseif ($study -eq 'Flight') {
        $columns = [ordered]@{ Soar='LIFT'; SkimBack='GLIDE'; FlightBack='FLIGHT'; FlightSide='FLIGHT   /   PROFILE' }
        $title = 'FLIGHT STUDIES    /    19'
        $detail = 'UNITY      /      REAL-TIME RIG'
        $height = 596
        $output = 'Flight.png'
    } else {
        $columns = [ordered]@{ StudyFront='FRONT'; StudyTurn='THREE-QUARTER'; StudySide='PROFILE'; StudyWire='QUAD CAGE' }
        $title = 'PORTRAIT STUDIES    /    19'
        $detail = "BLENDER $Blender      /      66 BONES      /      6 MATERIALS"
        $height = 744
        $output = 'Comparison.png'
    }
    $margin = 44
    $gap = 14
    $edge = $margin + 4*$width + 3*$gap
    $bmp = [Drawing.Bitmap]::new(($edge+$margin),(2*$height+332))
    $g = [Drawing.Graphics]::FromImage($bmp)
    $rule = [Drawing.Pen]::new([Drawing.Color]::FromArgb(75,91,89),2)
    try {
        $g.Clear([Drawing.Color]::FromArgb(24,31,35))
        $g.TextRenderingHint = 'AntiAliasGridFit'
        $g.InterpolationMode = 'HighQualityBicubic'
        $g.PixelOffsetMode = 'HighQuality'
        Add-TravelerText $g 'K O N G L I N G' ($margin-4) 24 41 '#f5eed5' 'Bold'
        Add-TravelerText $g $title ($margin+395) 37 26 '#b0c7bc'
        Add-TravelerText $g $detail $edge 37 24 '#b0c7bc' 'Regular' $true
        $g.DrawLine($rule,$margin,102,$edge,102)
        $row = 0
        foreach ($name in 'Muguet','Rowan') {
            $dir = Join-Path $root $name
            $top = 189 + $row * ($height+98)
            $header = $name.ToUpperInvariant()
            $i = 0
            foreach ($entry in $columns.GetEnumerator()) {
                $x = $margin+$i*($width+$gap)
                if ($i -eq 0) {
                    Add-TravelerText $g $header ($x-3) ($top-64) 34 '#f1e8ce' 'Bold'
                    Add-TravelerText $g $entry.Value ($x+255) ($top-54) 25 '#c7d9cd' 'Bold'
                } else {
                    Add-TravelerText $g $entry.Value ($x-2) ($top-54) 25 '#c7d9cd' 'Bold'
                }
                $path = if ($unity) { Join-Path $FlightDirectory ($name+'-'+$entry.Key+'.png') }
                        else { Join-Path $dir ($entry.Key+'.png') }
                $im = [Drawing.Image]::FromFile($path)
                try {
                    $sourceX = $sourceY = 0
                    if ($study -in 'Base','Fitting') {
                        $sourceH = $im.Height
                        $sourceW = [int]($sourceH * $width / $height)
                        $center = switch ($entry.Key) {
                            'BaseTurn'    { .401 }
                            'BaseProfile' { .30 }
                            default       { .5 }
                        }
                        $sourceX = [int][Math]::Max(0,$im.Width*$center-$sourceW/2)
                    } else {
                        $sourceW = $im.Width
                        $sourceH = [int]($sourceW * $height / $width)
                        if (!$unity) { $sourceY = [int]($im.Height * .035 * (1-$row)) }
                        if ($study -eq 'Eyes') { $sourceY = [int](($im.Height-$sourceH)/2) }
                    }
                    $frame = [Drawing.Rectangle]::new($x,$top,$width,$height)
                    $g.DrawImage($im,$frame,$sourceX,$sourceY,$sourceW,$sourceH,[Drawing.GraphicsUnit]::Pixel)
                } finally { $im.Dispose() }
                $i++
            }
            $row++
        }
        $target = Join-Path $root $output
        $bmp.Save($target,[Drawing.Imaging.ImageFormat]::Png)
        Write-Output $target
    } finally { $rule.Dispose(); $g.Dispose(); $bmp.Dispose() }
}

if ($Character -eq 'Both' -and $Sheet -in 'Both','Portrait') { Write-TravelerComparison 'Face' }
if ($Character -eq 'Both' -and $Sheet -in 'Both','Views') { Write-TravelerComparison 'Base' }
# Match the hand cameras and preserve the source aspect ratio for each
# orthographic view. Use the un-subdivided bind mesh for both wire panels.
function Add-TravelerDetail($canvas,$file,$x,$y,$w,$h,$fill=$false) {
    $im = [Drawing.Bitmap]::FromFile($file)
    try {
        $scale = [Math]::Min($w / $im.Width, $h / $im.Height)
        $iw = [int]($scale * $im.Width)
        $ih = [int]($scale * $im.Height)
        if ($fill) {
            $bg = [Drawing.SolidBrush]::new($im.GetPixel(8,8))
            try { $canvas.FillRectangle($bg,$x,$y,$w,$h) } finally { $bg.Dispose() }
        }
        $canvas.DrawImage($im,([int]($x+($w-$iw)/2)),([int]($y+($h-$ih)/2)),$iw,$ih)
    } finally { $im.Dispose() }
}

function Write-TravelerDetails {
    $w = 832
    $h = 664
    $step = $w+18
    $margin = 54
    $edge = $margin + 4*$step - 18
    $bmp = [Drawing.Bitmap]::new(($edge+$margin),1876)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $rule = [Drawing.Pen]::new([Drawing.Color]::FromArgb(77,95,92),2)
    try {
        $g.Clear([Drawing.Color]::FromArgb(24,31,35))
        $g.TextRenderingHint = 'AntiAliasGridFit'
        $g.InterpolationMode = 'HighQualityBicubic'
        $g.PixelOffsetMode = 'HighQuality'
        Add-TravelerText $g 'K O N G L I N G' ($margin-4) 30 54 '#f5eed5' 'Bold'
        Add-TravelerText $g 'HANDS  &  FEET     /     19' ($margin+490) 48 33 '#b0c7bc'
        Add-TravelerText $g "BLENDER $Blender     /     9,128 BODY QUADS     /     66 BONES" $edge 48 30 '#b0c7bc' 'Regular' $true
        $g.DrawLine($rule,$margin,127,$edge,127)
        foreach ($row in 0,1) {
            $y = 238+$row*815
            $caption = if (!$row) { 'PALM    /    BACK' } else { 'INSTEP    /    ARCH    /    SOLE' }
            $section = if (!$row) { 'HAND' } else { 'FOOT' }
            foreach ($col in 0,1,2,3) {
                $x = $margin+$col*$step
                $name = if ($col -lt 2) { 'Muguet' } else { 'Rowan' }
                $dir = Join-Path $root $name
                $wire = $col%2 -eq 1
                $suffix = if ($wire) { 'Wire' } else { '' }
                $label = if ($wire) { 'QUAD CAGE' } else { $caption }
                Add-TravelerText $g ('0'+($row*4+$col+1)) ($x-3) ($y-72) 31 '#cfb780' 'Bold'
                Add-TravelerText $g ($name.ToUpperInvariant()+'     '+$section) ($x+72) ($y-76) 36 '#edf0e6' 'Bold'
                Add-TravelerText $g $label ($x+$w) ($y-67) 24 '#b6cdc0' 'Regular' $true
                if (!$row) {
                    Add-TravelerDetail $g (Join-Path $dir ('Palm'+$suffix+'.png')) $x $y 416 $h $true
                    Add-TravelerDetail $g (Join-Path $dir ('Dorsal'+$suffix+'.png')) ($x+416) $y 416 $h $true
                } elseif ($wire) {
                    Add-TravelerDetail $g (Join-Path $dir 'FootTurnWire.png') $x $y $w $h $true
                } else {
                    Add-TravelerDetail $g (Join-Path $dir 'Instep.png') $x $y 370 $h $true
                    Add-TravelerDetail $g (Join-Path $dir 'Arch.png') ($x+370) $y 462 350 $true
                    Add-TravelerDetail $g (Join-Path $dir 'Sole.png') ($x+370) ($y+350) 462 314 $true
                }
            }
        }
        $g.DrawLine($rule,$margin,1775,$edge,1775)
        Add-TravelerText $g 'K O N G L I N G      /      C H A R A C T E R      A T E L I E R' ($margin-2) 1802 27 '#b0c7bc'
        Add-TravelerText $g 'MUGUET      /      ROWAN          +          BIND POSE' $edge 1802 27 '#d3be8e' 'Regular' $true
        $target = Join-Path $root 'Details.png'
        $bmp.Save($target,[Drawing.Imaging.ImageFormat]::Png)
        Write-Output $target
    } finally { $rule.Dispose(); $g.Dispose(); $bmp.Dispose() }
}

# Use real client captures. Preserve the full height for the two portrait
# columns, trimming equal margins from both sides of a wide frame.
function Write-TravelerClient([bool]$detail) {
    if ($detail) {
        $columns = [ordered]@{ Knuckles='HAND'; Ground='FEET'; Arch='INSTEPS' }
        $widths = 896,896,896
        $h = 576
        $title = 'HANDS  &  FEET     /     IN GAME'
        $output = 'GameDetail.png'
    } else {
        $columns = [ordered]@{ Selection='SELECTION'; OnIsland='IN GAME'; Portrait='PORTRAIT'; Skim='GLIDE' }
        $widths = 896,470,504,896
        $h = 504
        $title = 'SELECTION  &  ISLAND     /     19'
        $output = 'Game.png'
    }
    $pad = 48
    $edge = $pad+($widths | Measure-Object -Sum).Sum+16*($widths.Count-1)
    $height = 2*$h+385
    $bmp = [Drawing.Bitmap]::new([int]($edge+$pad),$height)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $rule = [Drawing.Pen]::new([Drawing.Color]::FromArgb(77,95,92),2)
    try {
        $g.Clear([Drawing.Color]::FromArgb(24,31,35))
        $g.TextRenderingHint = 'AntiAliasGridFit'
        $g.InterpolationMode = 'HighQualityBicubic'
        $g.PixelOffsetMode = 'HighQuality'
        Add-TravelerText $g 'K O N G L I N G' ($pad-3) 28 48 '#f5eed5' 'Bold'
        Add-TravelerText $g $title ($pad+440) 45 29 '#b0c7bc'
        Add-TravelerText $g 'UNITY      /      WINDOWS  x64' $edge 45 28 '#b0c7bc' 'Regular' $true
        $g.DrawLine($rule,$pad,113,$edge,113)
        foreach ($row in 0,1) {
            $name = if (!$row) { 'Muguet' } else { 'Rowan' }
            $dir = Join-Path (Join-Path $root 'Game') $name
            $x = $pad
            $y = 199+$row*($h+85)
            $col = 0
            foreach ($key in $columns.Keys) {
                $w = $widths[$col]
                $im = [Drawing.Image]::FromFile((Join-Path $dir ($key+'.png')))
                try {
                    $srcWidth = [int]($im.Height*$w/$h)
                    if ($im.Width -lt $srcWidth) { throw "Use a wide camera for $name / $key" }
                    $rect = [Drawing.Rectangle]::new([int](($im.Width-$srcWidth)/2),0,$srcWidth,$im.Height)
                    $dst = [Drawing.Rectangle]::new($x,$y,$w,$h)
                    $g.DrawImage($im,$dst,$rect,[Drawing.GraphicsUnit]::Pixel)
                } finally { $im.Dispose() }
                if (!$col) {
                    Add-TravelerText $g ('0'+($row+1)) ($x-3) ($y-58) 29 '#cfb780' 'Bold'
                    Add-TravelerText $g ($name.ToUpperInvariant()) ($x+62) ($y-60) 32 '#edf0e6' 'Bold'
                }
                Add-TravelerText $g $columns[$key] ($x+$w) ($y-54) 25 '#b6cdc0' 'Regular' $true
                $x += $w+16
                $col++
            }
        }
        $g.DrawLine($rule,$pad,($height-73),$edge,($height-73))
        Add-TravelerText $g 'K O N G L I N G      /      C H A R A C T E R      A T E L I E R' ($pad-2) ($height-54) 22 '#b0c7bc'
        Add-TravelerText $g 'MUGUET      /      ROWAN          +          LIVE  CAPTURES' $edge ($height-54) 22 '#d3be8e' 'Regular' $true
        $target = Join-Path $root $output
        $bmp.Save($target,[Drawing.Imaging.ImageFormat]::Png)
        Write-Output $target
    } finally { $rule.Dispose(); $g.Dispose(); $bmp.Dispose() }
}

if ($Sheet -eq 'Client') {
    Write-TravelerClient $false
    Write-TravelerClient $true
}
if ($Character -eq 'Both' -and $Sheet -in 'Both','Details') { Write-TravelerDetails }
if ($FlightDirectory) {
    Write-TravelerComparison 'Flight'
    Write-TravelerComparison 'Fitting'
    Write-TravelerComparison 'InGame'
    Write-TravelerComparison 'Hands'
    Write-TravelerComparison 'Eyes'
}

[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Directory,
    [ValidateSet('Both','Muguet','Rowan')][string]$Character = 'Both',
    [ValidateSet('Both','Portrait','Views')][string]$Sheet = 'Both',
    [string]$Blender = '5.3'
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

function Write-TravelerSheet([string]$name,[bool]$portrait) {
    $dir = Join-Path $root $name
    $tris = [int](Get-Content -LiteralPath (Join-Path $dir 'Triangles.txt') -Raw)
    $count = $tris.ToString('N0',[Globalization.CultureInfo]::InvariantCulture)
    $title = $name.ToUpperInvariant().ToCharArray() -join ' '
    $version = "BLENDER $Blender"
    $dot = [char]0x2022
    $spec = "$count TRIS      /      6 MATERIALS      /      48 BONES      /      $version"
    if ($portrait) {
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
    if ($Character -eq 'Both' -or $Character -eq $name) {
        if ($Sheet -ne 'Views') { Write-TravelerSheet $name $true }
        if ($Sheet -ne 'Portrait') { Write-TravelerSheet $name $false }
    }
}

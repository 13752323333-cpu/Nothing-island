# Join four independent renders at native pixel size. No rescaling of the model.
[CmdletBinding()]
param(
    [Parameter(Position=0)][string]$Directory = 'Build/Travelers28',
    [ValidateSet('Head','Hand','Foot','Jaw')][string[]]$Part = @('Head','Hand','Foot'),
    [ValidateSet('Muguet','Rowan')][string[]]$Character = @('Muguet','Rowan'),
    [switch]$Draft
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$subfolder = if($Draft){'TrialViews'}else{'Views'}
$base = (Resolve-Path -LiteralPath $Directory).ProviderPath
$root = Join-Path $base $subfolder
$stamp = '空灵岛'
if((Split-Path -Leaf $base) -match '^Travelers(\d+)$'){ $stamp += '    /    '+$Matches[1] }
if($Draft -and $Part -contains 'Jaw'){throw 'Jaw needs the actual game captures'}
$names = @{Muguet='铃兰'; Rowan='花楸'}
$labels = @{
    Jaw=@('岛上实拍 · 下颌','斜侧','转向侧面','正侧','另一侧')
    Head=@('头部','正面','斜侧','正侧','背面')
    Hand=@('手部','自然垂手','手背','侧面','掌心')
    Foot=@('足部','双脚','斜侧','足弓','脚底')
}
$ink=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#F5F2E7'))
$metal=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#CDDAAB'))
$dim=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#ABBDBA'))
function Measure-PageUnit([double]$value){
    [int][Math]::Round($value*$unit)
}
function Write-PageText($text,$font,$brush,[int]$x,[int]$y,[bool]$alignRight=$false){
    if($alignRight){$x-=[int]$canvas.MeasureString($text,$font).Width}
    $canvas.DrawString($text,$font,$brush,[single]$x,[single]$y)
}
try {
    foreach($person in $Character){
        foreach($region in $Part){
            $inGame=$region -eq 'Jaw'
            $folder=if($inGame){Join-Path $base "Game/$person"}else{Join-Path $root $person}
            $pictures=@()
            $fonts=@()
            $sheet=$canvas=$null
            try {
                $shots=if($inGame){'ExpressionSide','JawTurn','JawProfile','JawFar'}else{1..4 | ForEach-Object {$region+$_}}
                foreach($shot in $shots){
                    $source=Join-Path $folder ($shot+'.png')
                    $pictures+=[Drawing.Image]::FromFile($source)
                }
                $frameWidth=$pictures[0].Width
                $height=$pictures[0].Height
                # Keep the full vertical frame. Omit only the landscape on
                # either side, with one fixed window for both characters.
                $leftCrop=0
                if($inGame){
                    if($frameWidth -ne 1920 -or $height -ne 1080){throw 'Expected 1920 x 1080 client captures'}
                    $leftCrop=266
                }
                $width=$frameWidth-2*$leftCrop
                $unit=$width/1792.0
                $margin=Measure-PageUnit 72
                $gutter=Measure-PageUnit 16
                $header=Measure-PageUnit 182
                $footer=Measure-PageUnit 151
                $w=2*$margin+4*$width+3*$gutter
                $h=$header+$height+$footer
                $sheet=[Drawing.Bitmap]::new($w,$h,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
                $canvas=[Drawing.Graphics]::FromImage($sheet)
                $canvas.Clear([Drawing.ColorTranslator]::FromHtml('#192124'))
                $canvas.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
                $fonts+= [Drawing.Font]::new('Microsoft YaHei UI',[single](Measure-PageUnit 68),[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
                $fonts+= [Drawing.Font]::new('Microsoft YaHei UI',[single](Measure-PageUnit 51),[Drawing.FontStyle]::Regular,[Drawing.GraphicsUnit]::Pixel)
                $fonts+= [Drawing.Font]::new('Segoe UI Semibold',[single](Measure-PageUnit 47),[Drawing.FontStyle]::Regular,[Drawing.GraphicsUnit]::Pixel)
                $fonts+= [Drawing.Font]::new('Segoe UI',[single](Measure-PageUnit 45),[Drawing.FontStyle]::Regular,[Drawing.GraphicsUnit]::Pixel)
                $caption=$labels[$region]
                Write-PageText ($names[$person]+'   ·   '+$caption[0]) $fonts[0] $ink $margin (Measure-PageUnit 43)
                Write-PageText ($person.ToUpperInvariant()+'     /     '+$region.ToUpperInvariant()+'       01 — 04') $fonts[2] $metal ($w-$margin) (Measure-PageUnit 64) $true
                foreach($i in 0..3){
                    $x=$margin+$i*($width+$gutter)
                    $y=$header+$height+(Measure-PageUnit 31)
                    $src=$pictures[$i]
                    if($src.Width -ne $frameWidth -or $src.Height -ne $height){throw 'Four equal-size render passes are required'}
                    # Blender PNG files carry DPI metadata. Specify the source
                    # AND destination in pixels to avoid a display-DPI transform.
                    $rect=[Drawing.Rectangle]::new($x,$header,$width,$height)
                    $canvas.DrawImage($src,$rect,$leftCrop,0,$width,$height,[Drawing.GraphicsUnit]::Pixel)
                    Write-PageText ('0'+($i+1)) $fonts[3] $metal $x ($y+(Measure-PageUnit 6))
                    Write-PageText $caption[$i+1] $fonts[1] $ink ($x+(Measure-PageUnit 102)) $y
                }
                Write-PageText $stamp $fonts[1] $dim ($w-$margin) $y $true
                $canvas.Dispose()
                $canvas=$null
                $target=Join-Path $folder ($region+'.png')
                $sheet.Save($target,[Drawing.Imaging.ImageFormat]::Png)
                Write-Output "$person $region   ${w}x${h}   $target"
            } finally {
                if($canvas){$canvas.Dispose()}
                if($sheet){$sheet.Dispose()}
                foreach($obj in $pictures+$fonts){$obj.Dispose()}
            }
        }
    }
} finally {
    $ink.Dispose()
    $metal.Dispose()
    $dim.Dispose()
}
if($Part.Count -eq 1 -and $Part[0] -eq 'Jaw'){return}
# A single, uncropped front pair has its own page. Keep it separate
# from the independent four-view head, hand and foot studies.
$left=Join-Path $root 'Muguet/Front.png'
$right=Join-Path $root 'Rowan/Front.png'
if((Test-Path -LiteralPath $left) -and (Test-Path -LiteralPath $right)){
    $pair=$painter=$null
    $actors=@()
    try {
        foreach($source in @($left,$right)){
            $actors+=[Drawing.Image]::FromFile($source)
        }
        $w,$h=$actors[0].Width,$actors[0].Height
        if($actors[1].Width -ne $w -or $actors[1].Height -ne $h){throw 'Front cameras differ'}
        $pair=[Drawing.Bitmap]::new((2*$w),$h,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
        $painter=[Drawing.Graphics]::FromImage($pair)
        foreach($i in 0..1){
            $rect=[Drawing.Rectangle]::new(($i*$w),0,$w,$h)
            $painter.DrawImage($actors[$i],$rect,0,0,$w,$h,[Drawing.GraphicsUnit]::Pixel)
        }
        $painter.Dispose()
        $painter=$null
        $pair.Save((Join-Path $root 'Front.png'),[Drawing.Imaging.ImageFormat]::Png)
    } finally {
        if($painter){$painter.Dispose()}
        if($pair){$pair.Dispose()}
        foreach($obj in $actors){$obj.Dispose()}
    }
}
if(!$Draft -and (Test-Path -LiteralPath "$PSScriptRoot/traveler_views.html")){
    Copy-Item -LiteralPath "$PSScriptRoot/traveler_views.html" -Destination (Join-Path $root 'index.html')
}

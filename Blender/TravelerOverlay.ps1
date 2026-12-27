# Build a self-contained local proof. Keep the user's reference out of the
# public source tree and the distributable game / asset packs.
param(
    [Parameter(Mandatory=$true)][string]$Reference,
    [Parameter(Mandatory=$true)][string]$Root,
    [Parameter(Mandatory=$true)][string]$Output,
    [string]$GameViews,
    [switch]$Draft
)
$ErrorActionPreference='Stop'
$files=@($Reference)
foreach($name in 'Muguet','Rowan') {
    foreach($i in 1..3) {
        $asset=if($Draft) { "$name/Detail$($i+1).png" } else { "Views/$name/Head$i.png" }
        $files+=Join-Path $Root $asset
    }
}
if($GameViews) {
    if($Draft) { throw 'Game views require the full-resolution Blender cameras' }
    foreach($name in 'Muguet','Rowan') {
        foreach($i in 1..3) {
            $files+=Join-Path $GameViews "$name/Head$i.png"
        }
    }
}
# Optional side portraits use exactly the same camera as Head3. Older
# exports may only have the six default portraits. Never mix sources.
$closed=foreach($name in 'Muguet','Rowan') {
    $asset=if($Draft) { "$name/Detail1.png" } else { "Views/$name/HeadRest.png" }
    Join-Path $Root $asset
}
if($GameViews) {
    foreach($name in 'Muguet','Rowan') { $closed+=Join-Path $GameViews "$name/HeadRest.png" }
}
if(-not ($closed | Where-Object { -not (Test-Path -LiteralPath $_ -PathType Leaf) })) {
    $files+=$closed
}
$images=foreach($file in $files) {
    $path=(Resolve-Path -LiteralPath $file).Path
    'data:image/png;base64,'+[Convert]::ToBase64String([IO.File]::ReadAllBytes($path))
}
$template=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'traveler_overlay.html'))
$dest=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if([IO.Path]::GetExtension($dest) -ne '.html') { throw 'Expected an HTML output path' }
$html=$template.Replace('/*REGISTRATION*/null',(ConvertTo-Json -InputObject $images -Compress))
[IO.File]::WriteAllText($dest,$html,[Text.UTF8Encoding]::new($false))
Write-Output $dest

# Reuse the same panel normals and compact swarm as the accepted lighting and formation reviews.
param([switch]$Loop)
$light = Get-Content -Raw "$PSScriptRoot/ReviewBattlefieldLight.cs"
$formation = Get-Content -Raw "$PSScriptRoot/ReviewFormations.cs"
function Get-ReviewSection($source, $from, $to) {
    $start = $source.IndexOf($from)
    $end = $source.IndexOf($to)
    if ($start -lt 0 -or $end -lt $start) { throw "Check the review section starting with $from" }
    $source.Substring($start, $end - $start)
}
$setup = Get-ReviewSection $light 'const string root' 'var paints ='
$scene = Get-ReviewSection $formation 'using System;' '// Unequal populations'
$swarm = Get-ReviewSection $formation 'void Swarm(' 'void Upload('
$scene = $scene.Replace('// Insert lighting setup', $setup).Replace('Temp/DartFormations', 'Temp/DartDrive')
$review = Get-Content -Raw "$PSScriptRoot/ReviewDrive.cs"
$review.Replace('// Insert scene', $scene + $swarm).Replace('bool loop = false;', "bool loop = $($Loop.IsPresent.ToString().ToLowerInvariant());") |
    Set-Content Temp/ReviewDrive.cs -Encoding utf8
unity command --caller plugin --skill unity-pipeline script eval -- --file Temp/ReviewDrive.cs --timeout 200

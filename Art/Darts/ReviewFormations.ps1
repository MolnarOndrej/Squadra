# Reuse Package 02's readable review copy, including the sensor and panel normals.
# The shared model import stays untouched. Run once in each scene in Play Mode.
$light = Get-Content -Raw "$PSScriptRoot/ReviewBattlefieldLight.cs"
$start = $light.IndexOf('const string root')
$end = $light.IndexOf('var paints =')
if ($start -lt 0 -or $end -lt $start) { throw "Check the Package 02 setup boundaries" }
$setup = $light.Substring($start, $end - $start)
$review = Get-Content -Raw "$PSScriptRoot/ReviewFormations.cs"
$review.Replace('// Insert lighting setup', $setup) | Set-Content Temp/ReviewFormations.cs -Encoding utf8
unity command --caller plugin --skill unity-pipeline script eval -- --file Temp/ReviewFormations.cs

Add-Type -AssemblyName System.Drawing
$root = "Temp/DartFormations"
function Write-DartBoard($name,$headers,$rows) {
    $cell = $rows[0][3]
    $width = 28 + ($cell+12)*$headers.Count
    $height = 56
    foreach($row in $rows){$height += $row[4]+54}
    $canvas = [Drawing.Bitmap]::new($width,$height)
    $g = [Drawing.Graphics]::FromImage($canvas)
    $g.Clear([Drawing.Color]::FromArgb(10,14,25))
    $g.TextRenderingHint = 'AntiAliasGridFit'
    $font = [Drawing.Font]::new('Segoe UI',15,[Drawing.FontStyle]::Bold)
    $small = [Drawing.Font]::new('Segoe UI',12)
    $accent = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(108,203,255))
    for($i=0;$i -lt $headers.Count;$i++){
        $x = 20 + ($cell+12)*$i
        $ink = if($headers[$i][0] -eq '24'){$accent}else{[Drawing.Brushes]::White}
        $g.DrawString($headers[$i][1],$font,$ink,$x,14)
    }
    $y=54
    foreach($row in $rows) {
        $g.DrawString($row[5],$small,[Drawing.Brushes]::LightSteelBlue,20,$y)
        $y+=34
        for($i=0;$i -lt $headers.Count;$i++){
            $src = [Drawing.Bitmap]::new((Resolve-Path "$root/$($row[0].Replace('@',$headers[$i][0])).png").Path)
            $tile = $src.Clone([Drawing.Rectangle]::new($row[1],$row[2],$cell,$row[4]),$src.PixelFormat)
            $g.DrawImageUnscaled($tile,(20+($cell+12)*$i),$y)
            $src.Dispose()
            $tile.Dispose()
        }
        $y+=$row[4]+20
    }
    $canvas.Save("$root/$name.png",[Drawing.Imaging.ImageFormat]::Png)
    $font.Dispose()
    $small.Dispose()
    $accent.Dispose()
    $g.Dispose()
    $canvas.Dispose()
}
$sizes = @(@("21","0.21"),@("24","0.24   /   Approved length"),@("28","0.28"))
Write-DartBoard "spacing" @(@("control","Current spacing   /   0.24"),@("24","Proposed spacing   /   0.24")) @(
    @("sandbox-@-opening",932,472,798,545,"SANDBOX    /    10 units high     •     40 in transit, 20 defending, 14 attacking"),
    @("sandbox-@-map",248,636,798,346,"WHOLE MAP    /    16.52 units high     •     Thalassa and the passing fleet"))
Write-DartBoard "sandbox" $sizes @(
    @("sandbox-@-map",785,638,536,308,"SANDBOX    /    Whole map and actual opening     •     16.52 units high"),
    @("sandbox-@-opening",947,490,536,406,"STANDARD VIEW    /    10 units high"),
    @("sandbox-@-closest",861,209,536,395,"CLOSEST    /    3.5 units high"))
Write-DartBoard "mission" $sizes @(
    @("mission-@-map",1450,442,470,452,"FIRST CONTACT    /    Whole map and actual opening     •     13.725 units high"),
    @("mission-@-opening",209,326,470,554,"STANDARD VIEW    /    10 units high"),
    @("mission-@-closest",703,421,470,524,"CLOSEST    /    3.5 units high"))
Write-DartBoard "moon" $sizes @(
    @("sandbox-@-orbit",676,195,568,452,"LUNE    /    300 stationed     •     64 visible in three lanes"),
    @("sandbox-@-battle",676,242,568,658,"LUNE    /    300 vs 300     •     64 visible per side, front toward the count"),
    @("sandbox-@-battle-closest",676,204,568,424,"CLOSEST    /    Between the fronts"))
Write-DartBoard "layers" @(@("24","One plane   /   0.24"),@("layers","Two planes   /   0.24")) @(
    @("sandbox-@-opening",941,509,612,378,"SANDBOX    /    40 in transit     •     34 visible"),
    @("sandbox-@-orbit",654,196,612,454,"LUNE    /    300 stationed     •     64 visible"),
    @("sandbox-@-battle",654,249,612,643,"LUNE    /    300 vs 300     •     64 visible on each side"))
Write-DartBoard "depth" @(@("24","One plane   /   0.24"),@("layers","Two planes   /   0.24")) @(
    @("sandbox-@-closest",120,204,710,642,"TRAVELLING FLEET    /    Closest zoom"),
    @("sandbox-@-orbit-closest",605,28,710,378,"ORBIT    /    Closest zoom"))
$lighting = @(@("layers","Previous   /   Darker below"),@("light","Equal light   /   Same positions"),@("free","Equal light   /   Independent paths"))
Write-DartBoard "light" $lighting @(
    @("sandbox-@-closest",185,166,544,620,"TRAVELLING FLEET    /    Closest zoom"),
    @("sandbox-@-orbit-closest",688,60,544,273,"LUNE    /    Closest zoom"),
    @("sandbox-@-battle-closest",688,190,544,528,"ATTACKERS    /    Closest zoom"))
Write-DartBoard "readability" @(@("layers","Previous   /   Darker below"),@("free","Equal light   /   Independent paths")) @(
    @("sandbox-@-opening",947,494,580,403,"SANDBOX    /    40 in transit"),
    @("sandbox-@-orbit",670,210,580,410,"LUNE    /    300 stationed"),
    @("sandbox-@-battle",670,231,580,638,"LUNE    /    300 vs 300"))
Write-DartBoard "selected" @(@("layers","Previous   /   Darker below"),@("light","Selected   /   Equal light")) @(
    @("sandbox-@-opening",947,494,580,403,"SANDBOX    /    40 in transit"),
    @("sandbox-@-orbit",670,210,580,410,"LUNE    /    300 stationed"),
    @("sandbox-@-battle",670,231,580,638,"LUNE    /    300 vs 300"))

# In-between (breakdown) poses for the victory dance, computed from poses.ps1.
# Dot-source AFTER poses.ps1: adds entries I01..I24 to $Poses and defines $InbetweenKeys.
# Interpolation: hip centre moves linearly; every bone interpolates its angle (shortest way) and length.
# A mirrored step is mirrored anatomically (x -> -x and right <-> left), the same as flipX on the sprite.

# Dance steps: key pose, mirror (same order as VictoryCutscene.Dance)
$DanceSteps = @(
  @('A1_Akimbo', $false), @('A2_Point', $false), @('A2_Point', $true), @('A3_Flamingo', $false), @('A4_CrouchReach', $false),
  @('A5_SidePresent', $false), @('A5_SidePresent', $true), @('A6_DoubleFlex', $false), @('B2_HandsOnHead', $false),
  @('B3_BowLegs', $false), @('A7_KneeSquat', $false), @('A8_LeanBack', $false), @('A8_LeanBack', $true),
  @('B1_GrooveFist', $false), @('B1_GrooveFist', $true), @('B5_ApeBow', $false), @('B6_Sumo', $false),
  @('B7_BowTwist', $false), @('B7_BowTwist', $true), @('A3_Flamingo', $true), @('B8_Palms', $false),
  @('B5_ApeBow', $false), @('B4_ArmsSpread', $false)
)
# transitions: from step i to step i+1, with the fractions of the in-betweens to draw
$Transitions = @()
for ($i = 0; $i -lt $DanceSteps.Count - 1; $i++) {
  $fr = if ($i -eq 0 -or $i -eq $DanceSteps.Count - 2) { @(0.34, 0.67) } else { @(0.5) }
  foreach ($f in $fr) { $Transitions += , @($i, $f) }
}

$Bones = @(  # child, parent ('hc' = hip centre)
  @('rhip', 'hc'), @('lhip', 'hc'), @('neck', 'hc'), @('head', 'neck'), @('rsho', 'neck'), @('lsho', 'neck'),
  @('relb', 'rsho'), @('rhand', 'relb'), @('lelb', 'lsho'), @('lhand', 'lelb'),
  @('rknee', 'rhip'), @('rankle', 'rknee'), @('rtoe', 'rankle'), @('lknee', 'lhip'), @('lankle', 'lknee'), @('ltoe', 'lankle')
)

function Mirror-Joints($j) {
  $m = @{}
  foreach ($k in $j.Keys) {
    $src = if ($k -match '^r(.*)$') { 'l' + $Matches[1] } elseif ($k -match '^l(.*)$') { 'r' + $Matches[1] } else { $k }
    $m[$k] = @((-1 * $j[$src][0]), $j[$src][1])
  }
  $m
}
function Mirror-Order($o) { $o | ForEach-Object { if ($_ -match '^r(.*)$') { 'l' + $Matches[1] } elseif ($_ -match '^l(.*)$') { 'r' + $Matches[1] } else { $_ } } }
function Hc($j) { @((($j.rhip[0] + $j.lhip[0]) / 2), (($j.rhip[1] + $j.lhip[1]) / 2)) }
function Get-Joint($j, $name) { if ($name -eq 'hc') { Hc $j } else { $j[$name] } }

function Lerp-Joints($a, $b, $t) {
  $out = @{}
  $ha = Hc $a; $hb = Hc $b
  $hc = @(($ha[0] + ($hb[0] - $ha[0]) * $t), ($ha[1] + ($hb[1] - $ha[1]) * $t))
  $pos = @{ hc = $hc }
  foreach ($bn in $Bones) {
    $c = $bn[0]; $p = $bn[1]
    $pa = Get-Joint $a $p; $ca = $a[$c]; $pb = Get-Joint $b $p; $cb = $b[$c]
    $va = @(($ca[0] - $pa[0]), ($ca[1] - $pa[1])); $vb = @(($cb[0] - $pb[0]), ($cb[1] - $pb[1]))
    $la = [math]::Sqrt($va[0] * $va[0] + $va[1] * $va[1]); $lb = [math]::Sqrt($vb[0] * $vb[0] + $vb[1] * $vb[1])
    $aa = [math]::Atan2($va[1], $va[0]); $ab = [math]::Atan2($vb[1], $vb[0])
    $d = $ab - $aa; while ($d -gt [math]::PI) { $d -= 2 * [math]::PI }; while ($d -lt -[math]::PI) { $d += 2 * [math]::PI }
    $ang = $aa + $d * $t; $len = $la + ($lb - $la) * $t
    $pp = $pos[$p]
    $pos[$c] = @(($pp[0] + [math]::Cos($ang) * $len), ($pp[1] + [math]::Sin($ang) * $len))
  }
  $minY = [double]::MaxValue
  foreach ($k in @('rankle', 'rtoe', 'lankle', 'ltoe')) { if ($pos[$k][1] -lt $minY) { $minY = $pos[$k][1] } }
  foreach ($k in $pos.Keys) { if ($k -ne 'hc') { $out[$k] = @([math]::Round($pos[$k][0], 1), [math]::Round(($pos[$k][1] - $minY), 1)) } }
  $out
}

function Step-Pose($step) {
  $p = $Poses[$step[0]]
  if ($step[1]) {
    $o = if ($p.order) { $p.order } else { $DefaultOrder }
    @{ j = (Mirror-Joints $p.j); face = (-1 * $p.face); order = @(Mirror-Order $o) }
  } else { @{ j = $p.j; face = $p.face; order = $(if ($p.order) { $p.order } else { $DefaultOrder }) } }
}

$InbetweenKeys = @()
$n = 0
foreach ($tr in $Transitions) {
  $n++
  $from = Step-Pose $DanceSteps[$tr[0]]; $to = Step-Pose $DanceSteps[$tr[0] + 1]; $t = $tr[1]
  $face = $from.face + ($to.face - $from.face) * $t
  $faceI = if ([math]::Abs($face) -lt 0.5) { 0 } elseif ($face -gt 0) { 1 } else { -1 }
  $key = 'I{0:00}' -f $n
  $Poses[$key] = @{ src = "$($DanceSteps[$tr[0]][0])$(if($DanceSteps[$tr[0]][1]){'(m)'}) -> $($DanceSteps[$tr[0]+1][0])$(if($DanceSteps[$tr[0]+1][1]){'(m)'}) @ $t"
    face = $faceI; order = $(if ($t -lt 0.5) { $from.order } else { $to.order }); j = (Lerp-Joints $from.j $to.j $t); from = $tr[0]; fraction = $t }
  $InbetweenKeys += $key
}

# Hand-tuned arms where the angle interpolation folds the forearm back onto the upper arm
$Poses['I08'].j.lelb = @(24.0, 74.0); $Poses['I08'].j.lhand = @(31.0, 86.0)
$Poses['I10'].j.relb = @(-25.0, 80.0); $Poses['I10'].j.rhand = @(-22.0, 66.0)
$Poses['I10'].j.lelb = @(25.0, 80.0); $Poses['I10'].j.lhand = @(22.0, 66.0)
$Poses['I22'].j.relb = @(-14.0, 60.0); $Poses['I22'].j.rhand = @(-9.0, 47.0)
$Poses['I22'].j.lelb = @(12.0, 60.0); $Poses['I22'].j.lhand = @(7.0, 47.0)
param(
    # frame:gx:gy:angle[:behind]  (frame 1-16 of DuelMeleePoses; gx,gy = fist in cell px, top-left origin;
    # angle like DuelSwordRig.Held: 0 = blade down, 90 = forward, 180 = up, >180 = backward; behind 1 = blade under the body)
    [Parameter(Mandatory = $true)][string]$Spec,
    [Parameter(Mandatory = $true)][string]$Out,          # write to the scratchpad, not into the project
    [string]$Sheet = "Assets\_Game\Boss\Resources\DuelTrial\DuelMeleePoses.png",
    [string]$Poses = "Assets\_Game\Boss\Resources\DuelTrial\DuelPoses.png",
    [string]$Blade = "Assets\_Game\Boss\Resources\DuelTrial\OathBlade.png",
    [switch]$EdgeUp                                       # unmirrored blade (rising cut); default = edge down
)
# 2026-12-03 A: preview D's sword (OathBlade) on the DuelMeleePoses frames the way DuelSwordRig draws it in game,
# so grips (DuelSwordRig.Grips) and angles (BossController.Melee.cs) can be checked without Unity.
# Matches DuelSwordRig.PlaceBlade after the sword leaves the stone: sword PPU 221, width x1.34, length x1.07,
# mirrored unless -EdgeUp; pivot (125,115) in the 256x512 sword image; glove patch 12x10 drawn over the hilt.
# First panel = D's Guard (DuelPoses cell 4, grip (-.117,.775), 71 deg) for reference.
# Example: & Assets\_Game\Boss\Tools~\preview_duel_blade.ps1 -Spec "1:144:105:230;5:177:148:71" -Out <scratchpad>\blade.png
Add-Type -AssemblyName System.Drawing
$sheetBmp = [System.Drawing.Bitmap]::new((Resolve-Path $Sheet).Path)
$posesBmp = [System.Drawing.Bitmap]::new((Resolve-Path $Poses).Path)
$bladeBmp = [System.Drawing.Bitmap]::new((Resolve-Path $Blade).Path)
$CW = 384; $CH = 256; $z = 2; $pad = 8
$items = @()
$items += [pscustomobject]@{ Label = "D Guard"; Src = $posesBmp; SX = 0; SY = 256; SW = 256; GX = 128 - 11.7; GY = 223 - 77.5; Ang = 71; Behind = $false }
foreach ($s in $Spec.Split(';')) {
    if ($s.Trim().Length -eq 0) { continue }
    $v = $s.Split(':'); $f = [int]$v[0] - 1
    $items += [pscustomobject]@{ Label = "$($f + 1)"; Src = $sheetBmp; SX = ($f % 4) * $CW; SY = [math]::Floor($f / 4) * $CH; SW = $CW; GX = [double]$v[1]; GY = [double]$v[2]; Ang = [double]$v[3]; Behind = ($v.Count -gt 4 -and $v[4] -eq '1') }
}
$cols = 4; $rows = [math]::Ceiling($items.Count / $cols)
$img = New-Object System.Drawing.Bitmap ($pad + $cols * ($CW * $z + $pad)), ($pad + $rows * ($CH * $z + $pad))
$g = [System.Drawing.Graphics]::FromImage($img)
$g.Clear([System.Drawing.Color]::FromArgb(120, 120, 130))
$g.InterpolationMode = 'HighQualityBilinear'; $g.PixelOffsetMode = 'Half'
$font = New-Object System.Drawing.Font("Arial", 16, [System.Drawing.FontStyle]::Bold)
$sx = 100 / 221 * 1.34; $sy = 100 / 221 * 1.07
$mirror = if ($EdgeUp) { 1 } else { -1 }
for ($i = 0; $i -lt $items.Count; $i++) {
    $it = $items[$i]
    $ox = $pad + ($i % $cols) * ($CW * $z + $pad); $oy = $pad + [math]::Floor($i / $cols) * ($CH * $z + $pad)
    $g.FillRectangle((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(200, 200, 205))), $ox, $oy, $CW * $z, $CH * $z)
    $cellX = $ox + (($CW - $it.SW) / 2) * $z
    $drawBlade = {
        $state = $g.Save()
        $g.TranslateTransform($cellX + $it.GX * $z, $oy + $it.GY * $z)
        $g.RotateTransform(-$it.Ang)
        $g.ScaleTransform($mirror * $sx * $z, $sy * $z)
        $g.DrawImage($bladeBmp, -125, -115, 256, 512)
        $g.Restore($state)
    }
    if ($it.Behind) { & $drawBlade }
    $g.DrawImage($it.Src, (New-Object System.Drawing.Rectangle $cellX, $oy, ($it.SW * $z), ($CH * $z)), (New-Object System.Drawing.Rectangle $it.SX, $it.SY, $it.SW, $CH), 'Pixel')
    if (-not $it.Behind) {
        & $drawBlade
        $pr = New-Object System.Drawing.Rectangle ([int][math]::Round($it.SX + $it.GX - 6)), ([int][math]::Round($it.SY + $it.GY - 5)), 12, 10
        $g.DrawImage($it.Src, (New-Object System.Drawing.RectangleF ($cellX + ($it.GX - 6) * $z), ($oy + ($it.GY - 5) * $z), (12 * $z), (10 * $z)), $pr, 'Pixel')
    }
    $g.DrawLine([System.Drawing.Pens]::LimeGreen, $ox, $oy + 223 * $z, $ox + $CW * $z, $oy + 223 * $z)
    $g.DrawString(("{0}  {1}deg" -f $it.Label, $it.Ang), $font, [System.Drawing.Brushes]::Black, $ox + 4, $oy + 4)
}
$g.Dispose(); $img.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png); $img.Dispose()
$sheetBmp.Dispose(); $posesBmp.Dispose(); $bladeBmp.Dispose()
"saved $Out"

# Contact sheet of the victory dance in playback order (same table as VictoryCutscene.BuildDance).
param([string]$Atlas, [string]$OutPrefix, [int]$PerSheet = 24, [int]$Cols = 6)
Add-Type -AssemblyName System.Drawing

$keyNames = @('插腰', '指', '單腳抬膝', '往前彎腰', '攤手', '秀肌肉', '蹲、手放膝蓋', '往後仰', '握拳擺臀', '雙手放頭上', '外八蹲', '張開雙臂', '彎腰垂手', '大蹲', '扭身', '雙手攤掌')
$beat = 60.0 / 140.0
$steps = New-Object System.Collections.ArrayList
$tw = 1
function Add-Step($b, $frame, $mirror, $tween, $hop) { [void]$steps.Add([pscustomobject]@{ beat = $b; frame = $frame; mirror = $mirror; tween = $tween; hop = $hop }) }
function Hit($b, $pose, [switch]$m, [switch]$h, [switch]$two) {
  if ($two) { Add-Step ($b - 0.3) (15 + $script:tw) $false $true $false; $script:tw++; Add-Step ($b - 0.15) (15 + $script:tw) $false $true $false; $script:tw++ }
  else { Add-Step ($b - 0.25) (15 + $script:tw) $false $true $false; $script:tw++ }
  Add-Step $b $pose ([bool]$m) $false ([bool]$h)
}
Add-Step 0 0 $false $false $false
Add-Step 3.7 16 $false $true $false
Add-Step 3.85 17 $false $true $false
Add-Step 4 1 $false $false $false
Add-Step 4.75 18 $false $true $false
Add-Step 5 1 $true $false $false
Add-Step 5.75 19 $false $true $false
Add-Step 6 2 $false $false $true
Add-Step 7.75 21 $false $true $false
Add-Step 8 4 $false $false $false
Add-Step 8.75 22 $false $true $false
Add-Step 9 4 $true $false $false
Add-Step 9.75 23 $false $true $false
Add-Step 10 5 $false $false $false
Add-Step 10.75 24 $false $true $false
Add-Step 11 9 $false $false $false
Add-Step 14 7 $false $false $false
Add-Step 14.75 28 $false $true $false
Add-Step 15 7 $true $false $false
Add-Step 15.75 29 $false $true $false
Add-Step 16 8 $false $false $false
Add-Step 16.75 30 $false $true $false
Add-Step 17 8 $true $false $false
Add-Step 17.75 30 $true $true $false
Add-Step 18 8 $false $false $false
Add-Step 18.75 30 $false $true $false
Add-Step 19 8 $true $false $false
Add-Step 19.75 17 $false $true $false
Add-Step 20 1 $false $false $false
Add-Step 20.75 18 $false $true $false
Add-Step 21 1 $true $false $false
Add-Step 21.75 35 $false $true $false
Add-Step 22 2 $true $false $true
Add-Step 22.75 36 $false $true $false
Add-Step 23 15 $false $false $false
Add-Step 25.25 39 $false $true $false
Add-Step 25.5 11 $false $false $true

$atlasBmp = New-Object Drawing.Bitmap $Atlas
$cw = 416; $ch = 496; $acols = 8
$cellW = 300; $cellH = 360; $labelH = 54
$fontBig = New-Object Drawing.Font 'Microsoft JhengHei', 13, ([Drawing.FontStyle]::Bold)
$fontSmall = New-Object Drawing.Font 'Microsoft JhengHei', 10
$ink = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(40, 40, 40))
$grey = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(110, 110, 110))
$sheets = [math]::Ceiling($steps.Count / $PerSheet)
for ($sIdx = 0; $sIdx -lt $sheets; $sIdx++) {
  $first = $sIdx * $PerSheet; $last = [math]::Min($steps.Count, $first + $PerSheet) - 1
  $n = $last - $first + 1; $rows = [math]::Ceiling($n / $Cols)
  $out = New-Object Drawing.Bitmap ($Cols * $cellW), ($rows * ($cellH + $labelH))
  $g = [Drawing.Graphics]::FromImage($out)
  $g.Clear([Drawing.Color]::FromArgb(236, 233, 226))
  $g.InterpolationMode = 'HighQualityBicubic'; $g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAliasGridFit'
  for ($i = $first; $i -le $last; $i++) {
    $st = $steps[$i]; $k = $i - $first
    $x = ($k % $Cols) * $cellW; $y = [math]::Floor($k / $Cols) * ($cellH + $labelH)
    $bg = if ($st.tween) { [Drawing.Color]::FromArgb(214, 222, 236) } else { [Drawing.Color]::FromArgb(250, 248, 242) }
    $g.FillRectangle((New-Object Drawing.SolidBrush $bg), $x + 3, $y + 3, $cellW - 6, $cellH + $labelH - 6)
    $border = if ($st.tween) { [Drawing.Color]::FromArgb(90, 120, 190) } else { [Drawing.Color]::FromArgb(190, 120, 60) }
    $g.DrawRectangle((New-Object Drawing.Pen $border, 3), $x + 3, $y + 3, $cellW - 6, $cellH + $labelH - 6)
    # feet line
    $g.DrawLine((New-Object Drawing.Pen ([Drawing.Color]::FromArgb(170, 160, 150)), 1), $x + 10, $y + $cellH - 10, $x + $cellW - 10, $y + $cellH - 10)
    $src = New-Object Drawing.Rectangle (($st.frame % $acols) * $cw), ([math]::Floor($st.frame / $acols) * $ch), $cw, $ch
    $scale = ($cellH - 10) / $ch
    $dw = $cw * $scale; $dh = $ch * $scale
    $dx = $x + ($cellW - $dw) / 2; $dy = $y + $cellH - 10 - ($ch - 8) * $scale
    $state = $g.Save()
    if ($st.mirror) { $g.TranslateTransform($dx + $dw, $dy); $g.ScaleTransform(-1, 1) } else { $g.TranslateTransform($dx, $dy) }
    $g.DrawImage($atlasBmp, (New-Object Drawing.RectangleF 0, 0, $dw, $dh), $src, 'Pixel')
    $g.Restore($state)
    $t = $st.beat * $beat
    if ($st.tween) { $title = "{0}. 過渡 I{1:00}" -f ($i + 1), ($st.frame - 15) } else { $title = "{0}. {1}" -f ($i + 1), $keyNames[$st.frame] }
    $sub = "{0:0.00} 秒" -f $t
    if (-not $st.tween) { $sub += "（第 {0} 拍）" -f $st.beat }
    if ($st.mirror) { $sub += " 反方向" }
    if ($st.hop) { $sub += " 小跳" }
    $g.DrawString($title, $fontBig, $ink, $x + 10, $y + $cellH - 4)
    $g.DrawString($sub, $fontSmall, $grey, $x + 10, $y + $cellH + 24)
  }
  $g.Dispose()
  $path = "{0}_{1}.png" -f $OutPrefix, ($sIdx + 1)
  $out.Save($path); $out.Dispose(); $path
}
$atlasBmp.Dispose()
"steps: $($steps.Count)"

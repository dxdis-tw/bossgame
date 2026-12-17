param(
  [string[]]$Keys,
  [string]$OutPath,
  [int]$Cols = 4,
  [int]$Rows = 2,
  [int]$CellW = 384,
  [int]$CellH = 512,
  [double]$Unit = 4.0,
  [int]$Baseline = 478,
  [switch]$NoNumbers,
  [string]$ExtraScript
)
Add-Type -AssemblyName System.Drawing
. (Join-Path $PSScriptRoot 'poses.ps1')
if ($ExtraScript) { . $ExtraScript }

$W = $Cols * $CellW; $H = $Rows * $CellH
$bmp = New-Object Drawing.Bitmap $W, $H
$g = [Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'AntiAlias'
$g.Clear([Drawing.Color]::White)

$colR = [Drawing.Color]::FromArgb(217, 96, 59)    # character's right side (viewer's left)
$colL = [Drawing.Color]::FromArgb(59, 111, 217)   # character's left side
$colBody = [Drawing.Color]::FromArgb(200, 200, 200)
$ink = [Drawing.Color]::FromArgb(48, 48, 48)

function Get-Pt($p, $ox) { New-Object Drawing.PointF ([float]($ox + $p[0] * $Unit)), ([float]($script:by - $p[1] * $Unit)) }

function Draw-Bone($a, $b, $width, $color, $ox) {
  $pa = Get-Pt $a $ox; $pb = Get-Pt $b $ox
  $outline = New-Object Drawing.Pen $ink, ([float]($width * $Unit + 3))
  $outline.StartCap = 'Round'; $outline.EndCap = 'Round'
  $fill = New-Object Drawing.Pen $color, ([float]($width * $Unit))
  $fill.StartCap = 'Round'; $fill.EndCap = 'Round'
  $g.DrawLine($outline, $pa, $pb); $g.DrawLine($fill, $pa, $pb)
  $outline.Dispose(); $fill.Dispose()
}

function Draw-Dot($p, $r, $color, $ox) {
  $c = Get-Pt $p $ox; $rr = [float]($r * $Unit)
  $br = New-Object Drawing.SolidBrush $color
  $g.FillEllipse($br, $c.X - $rr, $c.Y - $rr, 2 * $rr, 2 * $rr)
  $pen = New-Object Drawing.Pen $ink, 1.5
  $g.DrawEllipse($pen, $c.X - $rr, $c.Y - $rr, 2 * $rr, 2 * $rr)
  $br.Dispose(); $pen.Dispose()
}

function Draw-Part($name, $j, $ox) {
  switch ($name) {
    'rleg' { Draw-Bone $j.rhip $j.rknee 4.4 $colR $ox; Draw-Bone $j.rknee $j.rankle 3.6 $colR $ox; Draw-Bone $j.rankle $j.rtoe 2.8 $colR $ox }
    'lleg' { Draw-Bone $j.lhip $j.lknee 4.4 $colL $ox; Draw-Bone $j.lknee $j.lankle 3.6 $colL $ox; Draw-Bone $j.lankle $j.ltoe 2.8 $colL $ox }
    'rarm' { Draw-Bone $j.rsho $j.relb 3.2 $colR $ox; Draw-Bone $j.relb $j.rhand 2.8 $colR $ox; Draw-Dot $j.rhand 2.5 $colR $ox }
    'larm' { Draw-Bone $j.lsho $j.lelb 3.2 $colL $ox; Draw-Bone $j.lelb $j.lhand 2.8 $colL $ox; Draw-Dot $j.lhand 2.5 $colL $ox }
    'torso' {
      $pts = @((Get-Pt $j.rsho $ox), (Get-Pt $j.lsho $ox), (Get-Pt $j.lhip $ox), (Get-Pt $j.rhip $ox))
      $br = New-Object Drawing.SolidBrush $colBody
      $pen = New-Object Drawing.Pen $ink, 3
      $pen.LineJoin = 'Round'
      $g.FillPolygon($br, [Drawing.PointF[]]$pts); $g.DrawPolygon($pen, [Drawing.PointF[]]$pts)
      $mid = @((($j.rsho[0] + $j.lsho[0]) / 2), (($j.rsho[1] + $j.lsho[1]) / 2))
      Draw-Bone $mid $j.neck 3.0 $colBody $ox
      $br.Dispose(); $pen.Dispose()
    }
  }
}

$numFont = New-Object Drawing.Font 'Arial', 30, ([Drawing.FontStyle]::Bold)
$dash = New-Object Drawing.Pen ([Drawing.Color]::FromArgb(185, 185, 185)), 2
$dash.DashStyle = 'Dash'
$ground = New-Object Drawing.Pen ([Drawing.Color]::FromArgb(150, 150, 150)), 2
$border = New-Object Drawing.Pen ([Drawing.Color]::FromArgb(205, 205, 205)), 2

for ($i = 0; $i -lt $Keys.Count; $i++) {
  $pose = $Poses[$Keys[$i]]
  $j = $pose.j
  $cx = ($i % $Cols) * $CellW; $cy = [math]::Floor($i / $Cols) * $CellH
  $script:by = $cy + $Baseline
  # centre on the midpoint of the two ankles
  $ox = $cx + $CellW / 2 - (($j.rankle[0] + $j.lankle[0]) / 2) * $Unit
  $g.DrawRectangle($border, $cx + 1, $cy + 1, $CellW - 2, $CellH - 2)
  $g.DrawLine($ground, $cx + 24, $script:by, $cx + $CellW - 24, $script:by)
  $g.DrawLine($dash, $cx + 24, $script:by - 100 * $Unit, $cx + $CellW - 24, $script:by - 100 * $Unit)
  if (-not $NoNumbers) { $g.DrawString(("{0}" -f ($i + 1)), $numFont, (New-Object Drawing.SolidBrush $ink), $cx + 10, $cy + 8) }
  $order = if ($pose.order) { $pose.order } else { $DefaultOrder }
  foreach ($part in $order) { Draw-Part $part $j $ox }
  # head with a simple face marker
  Draw-Dot $j.head 6.2 $colBody $ox
  $hc = Get-Pt $j.head $ox
  $eye = New-Object Drawing.SolidBrush $ink
  if ($pose.face -eq 0) {
    $g.FillEllipse($eye, $hc.X - 10, $hc.Y - 4, 6, 6); $g.FillEllipse($eye, $hc.X + 4, $hc.Y - 4, 6, 6)
  } else {
    $s = [float]$pose.face
    $g.FillEllipse($eye, $hc.X + $s * 9 - 3, $hc.Y - 5, 6, 6)
    $nose = [Drawing.PointF[]]@((New-Object Drawing.PointF ($hc.X + $s * 22), ($hc.Y + 2)), (New-Object Drawing.PointF ($hc.X + $s * 14), ($hc.Y - 6)), (New-Object Drawing.PointF ($hc.X + $s * 14), ($hc.Y + 8)))
    $g.FillPolygon($eye, $nose)
  }
  $eye.Dispose()
}
$g.Dispose()
$bmp.Save($OutPath, [Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
"saved $OutPath"

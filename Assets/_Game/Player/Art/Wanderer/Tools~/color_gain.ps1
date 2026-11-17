param([string]$InPath, [string]$OutPath, [double]$GainR, [double]$GainG, [double]$GainB)
# 把整張圖的 R、G、B 各乘上一個倍率（透明度不動），用來把太亮的圖調暗、顏色對齊其他張
Add-Type -AssemblyName System.Drawing
$src = New-Object System.Drawing.Bitmap $InPath
$w = $src.Width; $h = $src.Height
$img = New-Object System.Drawing.Bitmap $w, $h, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$gfx = [System.Drawing.Graphics]::FromImage($img)
$gfx.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
$gfx.DrawImage($src, 0, 0, $w, $h); $gfx.Dispose(); $src.Dispose()
$rect = New-Object System.Drawing.Rectangle 0, 0, $w, $h
$data = $img.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadWrite, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$buf = New-Object byte[] ($data.Stride * $h)
[System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $buf, 0, $buf.Length)
for ($i = 0; $i -lt $buf.Length; $i += 4) {
    if ($buf[$i + 3] -eq 0) { continue }
    $buf[$i]     = [byte][Math]::Min(255, [Math]::Round($buf[$i] * $GainB))
    $buf[$i + 1] = [byte][Math]::Min(255, [Math]::Round($buf[$i + 1] * $GainG))
    $buf[$i + 2] = [byte][Math]::Min(255, [Math]::Round($buf[$i + 2] * $GainR))
}
[System.Runtime.InteropServices.Marshal]::Copy($buf, 0, $data.Scan0, $buf.Length)
$img.UnlockBits($data)
$img.Save($OutPath, [System.Drawing.Imaging.ImageFormat]::Png)
$img.Dispose()
"saved $OutPath"

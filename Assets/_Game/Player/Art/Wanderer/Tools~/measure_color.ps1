param([string[]]$Paths)
# 量每張圖「角色本人」（alpha > 200 的像素）的平均顏色、亮度、對比、飽和度
Add-Type -AssemblyName System.Drawing
foreach ($p in $Paths) {
    $bmp = New-Object System.Drawing.Bitmap $p
    $w = $bmp.Width; $h = $bmp.Height
    $rect = New-Object System.Drawing.Rectangle 0, 0, $w, $h
    $data = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $buf = New-Object byte[] ($data.Stride * $h)
    [System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $buf, 0, $buf.Length)
    $bmp.UnlockBits($data); $bmp.Dispose()
    $n = 0; $sr = 0.0; $sg = 0.0; $sb = 0.0; $sl = 0.0; $sl2 = 0.0; $ss = 0.0
    for ($i = 0; $i -lt $buf.Length; $i += 8) {   # 每隔一個像素取樣，比較快
        if ($buf[$i + 3] -le 200) { continue }
        $b = $buf[$i]; $g = $buf[$i + 1]; $r = $buf[$i + 2]
        $l = 0.299 * $r + 0.587 * $g + 0.114 * $b
        $mx = [Math]::Max($r, [Math]::Max($g, $b)); $mn = [Math]::Min($r, [Math]::Min($g, $b))
        $s = if ($mx -gt 0) { ($mx - $mn) / $mx } else { 0 }
        $sr += $r; $sg += $g; $sb += $b; $sl += $l; $sl2 += $l * $l; $ss += $s; $n++
    }
    $ml = $sl / $n
    "{0,-22} 亮度 {1,6:F1}  對比 {2,5:F1}  飽和 {3,5:F3}  RGB ({4:F0}, {5:F0}, {6:F0})" -f (Split-Path $p -Leaf), $ml, [Math]::Sqrt($sl2 / $n - $ml * $ml), ($ss / $n), ($sr / $n), ($sg / $n), ($sb / $n)
}

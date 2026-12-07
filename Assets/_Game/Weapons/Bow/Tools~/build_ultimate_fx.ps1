# 弓的大招（12-07 照參考影片重做）用的圖。產生 Weapons/Bow/Resources/BowUltimate/ 的：
#   程式畫：BowUlt_Star.png（十字星芒）、BowUlt_Beam.png（光束）、BowUlt_Shade.png（暗場，中間淡、四周暗）
#   Codex 畫的原圖整理：BowUlt_Sigil.png（法陣）、BowUlt_Burst_0～5.png（爆炸 6 格）
#     原圖在 Weapons/Bow/Reference~/（BowUlt_Sigil_Codex.png、BowUlt_Burst_Codex.png），提示詞在 Weapons/Bow/PROMPTS.md
#     整理 = 切開、把亮的部分移到正中間、去掉接近黑色的雜訊、四周慢慢淡成黑色（遊戲裡用「相加」畫，黑色 = 看不見）
#
# 用法（不用開 Unity）：& 'C:\Users\NICK\Desktop\project\bossgame\Assets\_Game\Weapons\Bow\Tools~\build_ultimate_fx.ps1'
#   -Only procedural：只做程式畫的三張；-Only painted：只整理 Codex 的圖
#   換 Codex 的圖：同名蓋掉 Reference~ 的原圖再跑一次
# .meta：第一次跑時自動寫（照 BowUlt_Glow.png.meta：Sprite、pivot 正中間、不壓縮、沒 mipmap；PPU = 圖寬，所以每張圖寬 1 單位）。
#   之後重跑只蓋掉 PNG，.meta 不動（GUID 不變，Unity 裡的參照不會斷）
param(
    [ValidateSet('all', 'procedural', 'painted')]
    [string]$Only = 'all'
)
$ErrorActionPreference = 'Stop'
$bow = Split-Path -Parent $PSScriptRoot
$outDir = Join-Path $bow 'Resources\BowUltimate'
$refDir = Join-Path $bow 'Reference~'

Add-Type -AssemblyName System.Drawing
if (-not ('BowUltFxArt' -as [type])) {
    Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class BowUltFxArt
{
    static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
    static float Smooth(float a, float b, float x) { float t = Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
    static float Gauss(float d, float width) { float q = d / width; return (float)Math.Exp(-q * q); }
    static float Pow(float v, float p) { return (float)Math.Pow(Math.Max(0f, v), p); }
    static byte Byte(float v) { return (byte)Math.Round(Clamp01(v) * 255f); }

    static byte[] Read(Bitmap bmp)
    {
        var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
        var data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var px = new byte[bmp.Width * bmp.Height * 4];
        for (int y = 0; y < bmp.Height; y++)
            Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), px, y * bmp.Width * 4, bmp.Width * 4);
        bmp.UnlockBits(data);
        return px;
    }

    static Bitmap Make(int w, int h, byte[] px)
    {
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        for (int y = 0; y < h; y++)
            Marshal.Copy(px, y * w * 4, IntPtr.Add(data.Scan0, y * data.Stride), w * 4);
        bmp.UnlockBits(data);
        return bmp;
    }

    static void Save(string path, int w, int h, byte[] px)
    {
        using (var bmp = Make(w, h, px)) bmp.Save(path, ImageFormat.Png);
    }

    // 白色＋透明度（BGRA）
    static void SetWhite(byte[] px, int w, int x, int y, float alpha)
    {
        int i = (y * w + x) * 4;
        px[i] = 255; px[i + 1] = 255; px[i + 2] = 255; px[i + 3] = Byte(alpha);
    }

    // 十字星芒：長的橫光、短一點的直光、很淡的斜光、柔和的中心
    public static void Star(string path, int size)
    {
        var px = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float r = (float)Math.Sqrt(dx * dx + dy * dy);
                float core = Gauss(r, 0.07f);
                float glow = 0.4f * Gauss(r, 0.26f) * (1f - Smooth(0.7f, 1f, r));
                float h = Gauss(dy, 0.02f) * Pow(1f - Math.Abs(dx), 2.2f);
                float v = 0.8f * Gauss(dx, 0.022f) * Pow(1f - Math.Abs(dy), 3f);
                float u1 = (dx + dy) * 0.7071f, u2 = (dx - dy) * 0.7071f;
                float d1 = 0.3f * Gauss(u2, 0.014f) * Pow(1f - Math.Abs(u1) * 1.8f, 3f);
                float d2 = 0.3f * Gauss(u1, 0.014f) * Pow(1f - Math.Abs(u2) * 1.8f, 3f);
                SetWhite(px, size, x, y, core + glow + h + v + d1 + d2);
            }
        Save(path, size, size, px);
    }

    // 光束：橫的，中間一條亮線＋外面一層柔光，兩端慢慢淡掉
    public static void Beam(string path, int w, int h)
    {
        var px = new byte[w * h * 4];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, dy = (y + 0.5f) / h * 2f - 1f;
                float taper = Smooth(0f, 0.15f, u) * Smooth(0f, 0.15f, 1f - u);
                float a = (0.45f * Gauss(dy, 0.5f) + 0.75f * Gauss(dy, 0.16f)) * taper * (1f - Smooth(0.85f, 1f, Math.Abs(dy)));
                SetWhite(px, w, x, y, a);
            }
        Save(path, w, h, px);
    }

    // 暗場：白色（遊戲裡染成黑色），中間不透明度 center、越往四周越不透明（像鏡頭暗角）
    public static void Shade(string path, int size, float center)
    {
        var px = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float r = (float)Math.Sqrt(dx * dx + dy * dy);
                SetWhite(px, size, x, y, center + (1f - center) * Smooth(0.45f, 1.05f, r));
            }
        Save(path, size, size, px);
    }

    // Codex 畫的黑底的圖：從原圖切出 (sx, sy, sw, sh) →
    //   1. 每個顏色減掉 black（去掉接近黑色的雜訊）再拉回 0～255
    //   2. 亮度的重心移到正中間（recenter）
    //   3. 離中心超過 maskInner（半徑的幾成）開始淡、到 maskOuter 變全黑（相加的時候才不會看到方形的邊）
    //   4. 縮放成 outSize × outSize（不透明，黑色 = 遊戲裡看不見）
    // 回傳一行說明（重心移了多少、最亮的地方）
    public static string Painted(string inPath, string outPath, int sx, int sy, int sw, int sh, int outSize,
                                 float black, float maskInner, float maskOuter, bool recenter)
    {
        byte[] px;
        using (var src = new Bitmap(inPath))
        using (var cell = new Bitmap(sw, sh, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(cell))
            {
                g.Clear(Color.Black);
                g.DrawImage(src, new Rectangle(0, 0, sw, sh), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
            }
            px = Read(cell);
        }

        // 1. 去雜訊
        float lo = black * 255f, scale = 255f / (255f - lo);
        double sumW = 0, sumX = 0, sumY = 0;
        int peak = 0;
        for (int y = 0; y < sh; y++)
            for (int x = 0; x < sw; x++)
            {
                int i = (y * sw + x) * 4;
                float b = Math.Max(0f, px[i] - lo) * scale, gg = Math.Max(0f, px[i + 1] - lo) * scale, r = Math.Max(0f, px[i + 2] - lo) * scale;
                px[i] = (byte)Math.Min(255f, b); px[i + 1] = (byte)Math.Min(255f, gg); px[i + 2] = (byte)Math.Min(255f, r); px[i + 3] = 255;
                float lum = 0.2126f * r + 0.7152f * gg + 0.0722f * b;
                sumW += lum; sumX += lum * x; sumY += lum * y;
                if (lum > peak) peak = (int)lum;
            }

        // 2. 重心
        float cx = sw * 0.5f, cy = sh * 0.5f;
        if (recenter && sumW > 0) { cx = (float)(sumX / sumW) + 0.5f; cy = (float)(sumY / sumW) + 0.5f; }
        float shiftX = sw * 0.5f - cx, shiftY = sh * 0.5f - cy;

        // 3. 移動＋圓形遮罩（新的圖跟切出來的一樣大，正中間 = 重心）
        var moved = new byte[sw * sh * 4];
        float half = Math.Min(sw, sh) * 0.5f;
        for (int y = 0; y < sh; y++)
            for (int x = 0; x < sw; x++)
            {
                int o = (y * sw + x) * 4;
                moved[o + 3] = 255;
                int fx = (int)Math.Round(x - shiftX), fy = (int)Math.Round(y - shiftY);
                if (fx < 0 || fy < 0 || fx >= sw || fy >= sh) continue;
                float dx = (x + 0.5f - sw * 0.5f) / half, dy = (y + 0.5f - sh * 0.5f) / half;
                float keep = 1f - Smooth(maskInner, maskOuter, (float)Math.Sqrt(dx * dx + dy * dy));
                int i = (fy * sw + fx) * 4;
                moved[o] = (byte)(px[i] * keep); moved[o + 1] = (byte)(px[i + 1] * keep); moved[o + 2] = (byte)(px[i + 2] * keep);
            }

        // 4. 縮放（取正中間的正方形）
        int side = Math.Min(sw, sh);
        using (var square = Make(sw, sh, moved))
        using (var output = new Bitmap(outSize, outSize, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(output))
            {
                g.Clear(Color.Black);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingMode = CompositingMode.SourceCopy;
                using (var attributes = new ImageAttributes())
                {
                    attributes.SetWrapMode(WrapMode.TileFlipXY);   // 邊緣不要混到透明的黑邊
                    g.DrawImage(square, new Rectangle(0, 0, outSize, outSize),
                                (sw - side) * 0.5f, (sh - side) * 0.5f, side, side, GraphicsUnit.Pixel, attributes);
                }
            }
            output.Save(outPath, ImageFormat.Png);
        }
        return string.Format("shift ({0:0.0}, {1:0.0}) px, peak {2}", shiftX, shiftY, peak);
    }
}
'@
}

# 第一次產生這張圖時寫 .meta（照 BowUlt_Glow.png.meta，換新的 GUID、PPU = 圖寬）。已經有了就不動
function Write-SpriteMeta([string]$png, [int]$ppu) {
    $meta = "$png.meta"
    if (Test-Path $meta) { return }
    $template = [IO.File]::ReadAllText((Join-Path $outDir 'BowUlt_Glow.png.meta'))
    $text = $template -replace 'guid: [0-9a-f]{32}', ('guid: ' + [guid]::NewGuid().ToString('N'))
    $text = $text -replace 'spriteID: [0-9a-f]{32}', ('spriteID: ' + [guid]::NewGuid().ToString('N'))
    $text = $text -replace 'spritePixelsToUnits: \d+', "spritePixelsToUnits: $ppu"
    [IO.File]::WriteAllText($meta, $text, (New-Object Text.UTF8Encoding $false))
    Write-Host "  寫了 .meta：$(Split-Path -Leaf $meta)（PPU $ppu）"
}

if ($Only -ne 'painted') {
    Write-Host '程式畫的圖：'
    $p = Join-Path $outDir 'BowUlt_Star.png';  [BowUltFxArt]::Star($p, 256);        Write-SpriteMeta $p 256; Write-Host '  BowUlt_Star.png（256×256）'
    $p = Join-Path $outDir 'BowUlt_Beam.png';  [BowUltFxArt]::Beam($p, 256, 64);    Write-SpriteMeta $p 256; Write-Host '  BowUlt_Beam.png（256×64）'
    # 暗場中間的不透明度：要跟 BowUltimateFx.ShadeCenter 一樣（0.7）
    $p = Join-Path $outDir 'BowUlt_Shade.png'; [BowUltFxArt]::Shade($p, 128, 0.7);  Write-SpriteMeta $p 128; Write-Host '  BowUlt_Shade.png（128×128）'
}

if ($Only -ne 'procedural') {
    Write-Host 'Codex 的圖：'
    $sigil = Join-Path $refDir 'BowUlt_Sigil_Codex.png'
    $img = [System.Drawing.Image]::FromFile($sigil); $w = $img.Width; $h = $img.Height; $img.Dispose()
    $p = Join-Path $outDir 'BowUlt_Sigil.png'
    $info = [BowUltFxArt]::Painted($sigil, $p, 0, 0, $w, $h, 512, 0.03, 0.965, 1.0, $false)   # 法陣用圖的正中間（亮度重心會被中間不對稱的羽毛拉偏，轉起來會晃）
    Write-SpriteMeta $p 512
    Write-Host "  BowUlt_Sigil.png（512×512）$info"

    $sheet = Join-Path $refDir 'BowUlt_Burst_Codex.png'
    $img = [System.Drawing.Image]::FromFile($sheet); $w = $img.Width; $h = $img.Height; $img.Dispose()
    $cw = [int][math]::Floor($w / 3); $ch = [int][math]::Floor($h / 2)
    for ($i = 0; $i -lt 6; $i++) {
        $col = $i % 3; $row = [math]::Floor($i / 3)
        $p = Join-Path $outDir "BowUlt_Burst_$i.png"
        $info = [BowUltFxArt]::Painted($sheet, $p, $col * $cw, $row * $ch, $cw, $ch, 512, 0.03, 0.86, 0.99, $true)
        Write-SpriteMeta $p 512
        Write-Host "  BowUlt_Burst_$i.png（512×512）$info"
    }
}
Write-Host '完成。回到 Unity 點一下讓它讀新的圖。'

# 弓的大招「幻想崩壞箭」用的圖（A，12-03）
#
# 產生到 Assets/_Game/Weapons/Bow/Resources/BowUltimate/（遊戲用 Resources.Load 讀，見 BowUltimateFx.cs）：
#   BowUlt_Sword_0～7.png    螺旋劍 8 張（螺旋紋位置不同，輪流換＝在轉），400×100，PPU 400 → 長 1 單位
#   BowUlt_SwordOutline.png  螺旋劍的深色描邊（8 張的外形疊起來往外擴 3 像素），400×100，PPU 400
#   BowUlt_Glow.png          圓形柔光，64×64，PPU 64 → 直徑 1 單位
#   BowUlt_Ring.png          細圓環，128×128，PPU 128 → 直徑 1 單位
#   BowUlt_Spark.png         細長的光（火花、裂縫），32×8，PPU 32 → 長 1 單位
#   BowUlt_White.png         白色方塊（閃白），4×4，PPU 4 → 1 單位
#
# 以前（12-03 第四輪以前）這些圖是遊戲執行時用程式畫的。第五輪以為螺旋劍「全黑」是這個造成的，改成事先做 PNG；
# 第六輪查出真正原因是材質（SpriteRenderer 共用 Sprites/Default 會沿用前一個的圖，見 BowUltimateFx.cs「共用材質」）。
# PNG 還是保留：不用每次 Play 現做，跟角色圖一樣由 Unity 管理。
#
# 用法：PowerShell 直接執行（不用開 Unity）
#   & "Assets\_Game\Weapons\Bow\Tools~\build_ultimate_art.ps1"
# 會蓋掉同名的 PNG；.meta（匯入設定：Sprite、PPU、不壓縮、沒有 mipmap、pivot 正中間）不動，Unity 切回去時自動重新匯入。
# 要改劍的樣子就改下面 C# 的 SwordPixel 重跑。同一個 PowerShell 視窗改了 C# 再跑會出錯（型別已存在），開新的視窗跑。
# 新增別的圖時：.meta 複製一個現有的，改 guid、spriteID（各 32 個 16 進位字）和 spritePixelsToUnits。

param([string]$OutDir)

if (-not $OutDir) { $OutDir = Join-Path $PSScriptRoot '..\Resources\BowUltimate' }
$OutDir = [System.IO.Path]::GetFullPath($OutDir)

$code = @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace BowUltArt
{
    // 跟 Unity 的 Color 一樣：Lerp 會把 t 夾在 0～1，乘一個數字時 4 個值（含透明度）都乘
    public struct Col
    {
        public float r, g, b, a;
        public Col(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public Col(float r, float g, float b) : this(r, g, b, 1f) { }
        public static Col White { get { return new Col(1f, 1f, 1f, 1f); } }
        public static Col Clear { get { return new Col(0f, 0f, 0f, 0f); } }
        public static Col Lerp(Col x, Col y, float t)
        {
            t = M.Clamp01(t);
            return new Col(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t);
        }
        public static Col operator *(Col c, float k) { return new Col(c.r * k, c.g * k, c.b * k, c.a * k); }
        public Col WithAlpha(float alpha) { return new Col(r, g, b, alpha); }
    }

    // 跟 Unity 的 Mathf 一樣
    public static class M
    {
        public const float PI = (float)Math.PI;
        public static float Abs(float x) { return Math.Abs(x); }
        public static float Sqrt(float x) { return (float)Math.Sqrt(x); }
        public static float Max(float a, float b) { return a > b ? a : b; }
        public static float Min(float a, float b) { return a < b ? a : b; }
        public static float Clamp(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }
        public static float Clamp01(float v) { return Clamp(v, 0f, 1f); }
        public static float Pow(float x, float p) { return (float)Math.Pow(x, p); }
        public static float Exp(float x) { return (float)Math.Exp(x); }
        public static float Asin(float x) { return (float)Math.Asin(x); }
        public static float Cos(float x) { return (float)Math.Cos(x); }
        public static float Floor(float x) { return (float)Math.Floor(x); }
        public static float Sq(float x) { return x * x; }
    }

    public static class Art
    {
        // 螺旋劍：長 400、高 100 像素。下面的尺寸都是像素，x 從柄頭（左）往劍尖（右），y 從中線往上為正
        const int SwordWidth = 400, SwordHeight = 100;
        const int SwordFrameCount = 8;
        const float PommelX = 14f, PommelRadius = 11.5f, GemRadius = 4.2f;              // 柄頭
        const float GripStart = 22f, GripEnd = 70f, GripHalf = 8f, BandHalf = 9.5f;      // 握把、金箍
        const float GuardBack = 66f, GuardFront = 84f, GuardCollar = 13f;                // 護手中間的部分
        const float WingTipX = 93f, WingTipHalf = 46f;                                   // 護手兩翼的尖端
        const float BladeStart = 84f, BladeEnd = 398f, BladeBaseRadius = 19f, BladeTurns = 10f;   // 劍身（BladeEnd 改了要一起改 BowUltimateFx.SwordTipX）

        const int OutlinePixels = 3;                                                    // 描邊往外擴幾個像素
        static readonly Col OutlineColor = new Col(0.03f, 0.05f, 0.14f, 0.85f);        // 描邊的顏色

        public static void BuildAll(string outDir)
        {
            Directory.CreateDirectory(outDir);

            // 圓形柔光
            Save(MakeImage(64, 64, delegate (float u, float v)
            {
                float r = Radius(u, v);
                return Col.White.WithAlpha(M.Pow(M.Clamp01(1f - r), 2.2f));
            }), 64, 64, Path.Combine(outDir, "BowUlt_Glow.png"));

            // 細圓環
            Save(MakeImage(128, 128, delegate (float u, float v)
            {
                float r = Radius(u, v);
                float x = (r - 0.8f) / 0.09f;
                float a = M.Exp(-x * x) * M.Clamp01((1f - r) * 20f);
                return Col.White.WithAlpha(a);
            }), 128, 128, Path.Combine(outDir, "BowUlt_Ring.png"));

            // 細長的光（火花、裂縫）
            Save(MakeImage(32, 8, delegate (float u, float v)
            {
                float du = M.Abs(u * 2f - 1f);
                float dv = M.Abs(v * 2f - 1f);
                return Col.White.WithAlpha(M.Pow(1f - du, 1.2f) * M.Pow(1f - dv, 2f));
            }), 32, 8, Path.Combine(outDir, "BowUlt_Spark.png"));

            // 白色方塊
            Save(MakeImage(4, 4, delegate (float u, float v) { return Col.White; }), 4, 4, Path.Combine(outDir, "BowUlt_White.png"));

            // 螺旋劍 8 張＋描邊
            var union = new float[SwordWidth * SwordHeight];   // 8 張圖疊起來的外形
            for (int f = 0; f < SwordFrameCount; f++)
            {
                float spinOffset = f / (float)SwordFrameCount;
                var pixels = new Col[SwordWidth * SwordHeight];
                for (int py = 0; py < SwordHeight; py++)
                    for (int px = 0; px < SwordWidth; px++)
                    {
                        int i = py * SwordWidth + px;
                        Col c = SwordPixel(px + 0.5f, py + 0.5f - SwordHeight * 0.5f, spinOffset);
                        pixels[i] = c;
                        if (c.a > union[i]) union[i] = c.a;
                    }
                Save(pixels, SwordWidth, SwordHeight, Path.Combine(outDir, "BowUlt_Sword_" + f + ".png"));
            }
            Save(Dilate(union, SwordWidth, SwordHeight, OutlinePixels, OutlineColor), SwordWidth, SwordHeight,
                 Path.Combine(outDir, "BowUlt_SwordOutline.png"));
        }

        // 螺旋劍的一個像素。x、y 是像素（y 以中線為 0），spinOffset = 螺旋紋往前轉了幾圈（0～1）
        static Col SwordPixel(float x, float y, float spinOffset)
        {
            float a = M.Abs(y);

            // 1. 柄頭：金色圓球，中間一顆藍寶石
            float pdx = x - PommelX;
            float pd = M.Sqrt(pdx * pdx + y * y);
            if (pd < PommelRadius + 0.5f)
            {
                float alpha = M.Clamp01(PommelRadius - pd + 0.5f);
                Col c;
                if (pd < GemRadius)
                {
                    float k = 1f - pd / GemRadius;
                    c = Col.Lerp(new Col(0.12f, 0.22f, 0.65f), new Col(0.6f, 0.8f, 1f), k * k);
                }
                else
                {
                    float nz = M.Sqrt(M.Max(0f, PommelRadius * PommelRadius - pd * pd));
                    float nx = pdx / PommelRadius, ny = y / PommelRadius, nzz = nz / PommelRadius;
                    float lx = -0.35f, ly = 0.6f, lz = 0.72f;
                    float ll = M.Sqrt(lx * lx + ly * ly + lz * lz);
                    float lit = M.Max(0f, (nx * lx + ny * ly + nzz * lz) / ll);
                    c = Col.Lerp(new Col(0.45f, 0.33f, 0.12f), new Col(1f, 0.86f, 0.5f), 0.25f + 0.75f * lit);
                    c = Col.Lerp(c, Col.White, M.Pow(lit, 8f) * 0.6f);
                }
                return c.WithAlpha(alpha);
            }

            // 2. 護手：米金色。中間一段＋往劍尖彎的兩翼（尖端在 x = WingTipX、離中線 WingTipHalf），兩翼上有藍色鑲嵌
            float back = GuardBack + 0.42f * a;
            float front = GuardFront + 0.36f * a;
            float wingLimit = WingTipHalf - 2.2f * M.Abs(x - WingTipX);
            float guardLimit = M.Max(GuardCollar, wingLimit);
            if (x > back - 0.5f && x < front + 0.5f && a < guardLimit + 0.5f)
            {
                float edge = M.Min(M.Min(x - back, front - x), guardLimit - a);
                float alpha = M.Clamp01(edge + 0.5f);
                float shade = 0.5f + 0.5f * M.Clamp(y / WingTipHalf, -1f, 1f);   // 上亮下暗
                Col c = Col.Lerp(new Col(0.78f, 0.64f, 0.36f), new Col(0.98f, 0.94f, 0.78f), shade);
                bool inlay = a > 16f && a < 38f && x > back + 3.5f && x < front - 3.5f && a < wingLimit - 3.5f;
                if (inlay) c = Col.Lerp(new Col(0.1f, 0.16f, 0.45f), new Col(0.32f, 0.48f, 0.92f), shade);
                if (edge < 1.6f) c = Col.Lerp(c, new Col(0.45f, 0.35f, 0.18f), 0.6f);   // 描邊
                return c.WithAlpha(alpha);
            }

            // 3. 握把：深藍，三道金箍
            if (x > GripStart - 0.5f && x < GripEnd + 0.5f)
            {
                bool band = M.Abs(x - 32f) < 1.8f || M.Abs(x - 44f) < 1.8f || M.Abs(x - 56f) < 1.8f;
                float half = band ? BandHalf : GripHalf;
                if (a < half + 0.5f)
                {
                    float alpha = M.Clamp01(half - a + 0.5f) * M.Clamp01(M.Min(x - GripStart, GripEnd - x) + 0.5f);
                    float w = M.Clamp(y / half, -1f, 1f);
                    float lit = 0.3f + 0.7f * M.Max(0f, M.Cos(M.Asin(w) - 0.55f));
                    Col c = band
                        ? Col.Lerp(new Col(0.5f, 0.38f, 0.15f), new Col(1f, 0.86f, 0.5f), lit)
                        : Col.Lerp(new Col(0.05f, 0.07f, 0.18f), new Col(0.24f, 0.32f, 0.66f), lit);
                    return c.WithAlpha(alpha);
                }
            }

            // 4. 劍身：銀色，往劍尖一路變細，表面一圈圈螺旋紋。輪廓在螺旋紋經過邊緣的地方稍微凸起
            if (x > BladeStart - 2f && x < BladeEnd + 1f)
            {
                float t = M.Clamp01((x - BladeStart) / (BladeEnd - BladeStart));
                float r = BladeBaseRadius * M.Pow(1f - t, 0.85f) + 0.7f;
                float turnsSoFar = (t + 0.5f * t * t) / 1.5f * BladeTurns;   // 越靠近劍尖螺旋越密（劍尖那邊是劍根的 2 倍密）
                float edgePhase = turnsSoFar + (y >= 0f ? 0.25f : -0.25f) + spinOffset;
                float rEdge = r * (1f + 0.12f * Ridge(edgePhase, 0.07f));
                if (a < rEdge + 0.5f)
                {
                    float alpha = M.Clamp01(rEdge - a + 0.5f);
                    if (x > BladeEnd) alpha *= M.Clamp01(BladeEnd + 1f - x);

                    // 把劍身當成圓錐：從側面看，y 對應到繞著中軸的角度 theta
                    float w = M.Clamp(y / r, -1f, 1f);
                    float theta = M.Asin(w);
                    float phase = turnsSoFar + theta / (2f * M.PI) + spinOffset;
                    float g = phase - M.Floor(phase);
                    float groove = Ridge(phase, 0.045f);                        // 螺旋的凹槽（最暗的細線）
                    float highlight = M.Exp(-M.Sq((g - 0.13f) / 0.1f));         // 凹槽旁邊的亮面
                    float shadow = M.Exp(-M.Sq((g - 0.62f) / 0.16f));           // 另一邊的暗面，看起來比較立體
                    float lit = 0.3f + 0.7f * M.Max(0f, M.Cos(theta - 0.55f));  // 光從斜上方來

                    Col c = Col.Lerp(new Col(0.3f, 0.33f, 0.42f), new Col(0.82f, 0.84f, 0.9f), lit);
                    c = Col.Lerp(c, Col.White, highlight * 0.85f);
                    c = c * (1f - 0.6f * groove - 0.22f * shadow);
                    float rim = M.Clamp01((-w - 0.6f) / 0.4f);                  // 下緣一點藍色反光
                    c = Col.Lerp(c, new Col(0.55f, 0.72f, 1f), rim * 0.35f);
                    return c.WithAlpha(alpha);
                }
            }

            return Col.Clear;
        }

        // phase 靠近整數時接近 1（一圈一次的細線），width 越小線越細
        static float Ridge(float phase, float width)
        {
            float f = phase - M.Floor(phase);
            float d = M.Min(f, 1f - f);
            return M.Exp(-M.Sq(d / width));
        }

        static float Radius(float u, float v)
        {
            float x = u * 2f - 1f, y = v * 2f - 1f;
            return M.Sqrt(x * x + y * y);
        }

        // 把外形往外擴 radius 個像素（圓形），塗成 color：做描邊用
        static Col[] Dilate(float[] alpha, int width, int height, int radius, Col color)
        {
            var result = new Col[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float best = 0f;
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        int yy = y + dy;
                        if (yy < 0 || yy >= height) continue;
                        for (int dx = -radius; dx <= radius; dx++)
                        {
                            if (dx * dx + dy * dy > radius * radius) continue;
                            int xx = x + dx;
                            if (xx < 0 || xx >= width) continue;
                            float a = alpha[yy * width + xx];
                            if (a > best) best = a;
                        }
                    }
                    result[y * width + x] = color.WithAlpha(best * color.a);
                }
            return result;
        }

        // u、v 是 0～1（v = 0 在最下面，跟 Unity 的圖一樣）
        static Col[] MakeImage(int width, int height, Func<float, float, Col> pixel)
        {
            var pixels = new Col[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = pixel((x + 0.5f) / width, (y + 0.5f) / height);
            return pixels;
        }

        static byte ToByte(float v) { return (byte)Math.Round(M.Clamp01(v) * 255f); }

        // pixels 的第 0 列在最下面（Unity 的習慣），PNG 的第 0 列在最上面 → 上下翻過來存
        static void Save(Col[] pixels, int width, int height, string path)
        {
            using (var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            {
                var data = bmp.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                var bytes = new byte[data.Stride * height];
                for (int y = 0; y < height; y++)
                {
                    int row = (height - 1 - y) * data.Stride;
                    for (int x = 0; x < width; x++)
                    {
                        Col c = pixels[y * width + x];
                        int o = row + x * 4;
                        bytes[o] = ToByte(c.b);
                        bytes[o + 1] = ToByte(c.g);
                        bytes[o + 2] = ToByte(c.r);
                        bytes[o + 3] = ToByte(c.a);
                    }
                }
                Marshal.Copy(bytes, 0, data.Scan0, bytes.Length);
                bmp.UnlockBits(data);
                bmp.Save(path, ImageFormat.Png);
            }
        }
    }
}
'@

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition $code
[BowUltArt.Art]::BuildAll($OutDir)
Get-ChildItem $OutDir -Filter 'BowUlt_*.png' | ForEach-Object { "{0,-26} {1,7} bytes" -f $_.Name, $_.Length }

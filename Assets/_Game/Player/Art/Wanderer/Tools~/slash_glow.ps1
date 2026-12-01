param([ValidateSet("Slash", "Sheathe")][string]$Frame, [string]$InPath, [string]$OutPath, [double]$Distance = 0.2)
# 打刀彈刀圖的刀光（2026-11-24）：使用者先說「刀光再做亮一點」，再說「刀光離人遠一點」
#   1. 找出刀身（每一欄暗的像素＝刀身，往上多留 5 像素的刀背亮邊；刀尖再往外收尖幾欄）
#   2. 刀身外面亮、低飽和的像素＝刀光：從原圖拿掉（附近淡淡的光暈、小雜點一起清掉）
#   3. 刀光重做成「原本的筆觸推向白色＋外擴幾像素的白邊＋兩層冷白藍柔光」，太小的碎片不要
#   4. 沿著刀的方向往外推 $Distance 單位（預設 0.2；Slash 刀往上翹 10 度、Sheathe 12 度），畫在角色和刀的後面
#   5. 畫布往右加寬 256 像素（1536 → 1792），推出去的光和柔光才不會被切掉
# 輸入：還沒加光的圖（1536x1024，已經調過亮度的那張）。寬度不是 1536 就不做（避免對已經處理過的圖再做一次）。
# 換了 Slash／Sheathe 的圖之後：
#   - 下面的範圍（刀光、刀身在哪裡、刀的角度）是照 2026-11-24 那兩張量的，新圖要重新量
#   - Weapons/Editor/UchigatanaParryFrameImporter.cs 的對齊點 x 要除以新的寬度（1792）
$code = @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class SlashGlowTool2
{
    static double Smooth(double e0, double e1, double x)
    {
        double t = Math.Max(0, Math.Min(1, (x - e0) / (e1 - e0)));
        return t * t * (3 - 2 * t);
    }

    static float[] Blur(float[] src, int w, int h, double sigma)
    {
        int r = (int)Math.Ceiling(sigma * 3);
        var k = new double[2 * r + 1]; double sum = 0;
        for (int i = -r; i <= r; i++) { k[i + r] = Math.Exp(-i * i / (2 * sigma * sigma)); sum += k[i + r]; }
        for (int i = 0; i < k.Length; i++) k[i] /= sum;
        var tmp = new float[w * h]; var dst = new float[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double s = 0;
                for (int i = -r; i <= r; i++) { int xx = x + i; if (xx < 0 || xx >= w) continue; s += src[y * w + xx] * k[i + r]; }
                tmp[y * w + x] = (float)s;
            }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double s = 0;
                for (int i = -r; i <= r; i++) { int yy = y + i; if (yy < 0 || yy >= h) continue; s += tmp[yy * w + x] * k[i + r]; }
                dst[y * w + x] = (float)s;
            }
        return dst;
    }

    static byte[] Load(string path, out int w, out int h)
    {
        using (var src = new Bitmap(path))
        {
            w = src.Width; h = src.Height;
            using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp)) { g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy; g.DrawImage(src, 0, 0, w, h); }
                var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                var buf = new byte[w * h * 4];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);
                bmp.UnlockBits(data);
                return buf;
            }
        }
    }

    // 範圍（像素，左上角是原點）：刀光在 y [ry0, ry1)，x >= mainX0，或（x >= tailX0 且 y <= tailYMax）；
    // 刀身在 x [bladeX0, bladeX1]；(shiftX, shiftY) 是光要往外推的像素
    public static string Run(string inPath, string outPath, int padRight,
        int ry0, int ry1, int mainX0, int tailX0, int tailYMax,
        int bladeX0, int bladeX1, int tipExtend, double shiftX, double shiftY)
    {
        const double lumLo = 140, lumHi = 185, satMax = 0.30, darkMax = 130;
        const int mTop = 5, minPiece = 400;
        const double sigma1 = 12, peak1 = 0.65, sigma2 = 34, peak2 = 0.35, sigmaCore = 3, peakCore = 2.0, gamma = 0.6;

        int w, h; var src = Load(inPath, out w, out h);
        if (w != 1536) return "寬度是 " + w + "，不是 1536：這張可能已經處理過了，沒有處理";
        int w2 = w + padRight;
        var o = new byte[w2 * h * 4];
        for (int y = 0; y < h; y++) Buffer.BlockCopy(src, y * w * 4, o, y * w2 * 4, w * 4);

        // 1. 刀光遮罩 m（亮、低飽和）
        var m = new float[w2 * h];
        for (int y = Math.Max(0, ry0); y < Math.Min(h, ry1); y++)
            for (int x = 0; x < w; x++)
            {
                if (!(x >= mainX0 || (x >= tailX0 && y <= tailYMax))) continue;
                int i = (y * w2 + x) * 4;
                int b = o[i], g = o[i + 1], r = o[i + 2], a = o[i + 3];
                if (a < 64) continue;
                double lum = 0.299 * r + 0.587 * g + 0.114 * b;
                int mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b));
                double sat = mx == 0 ? 0 : (mx - mn) / (double)mx;
                double wgt = Smooth(lumLo, lumHi, lum) * (1 - Smooth(satMax, satMax + 0.08, sat)) * (a / 255.0);
                if (wgt > 0) m[y * w2 + x] = (float)wgt;
            }

        // 2. 刀身範圍（每一欄：暗像素最上緣 - mTop ～ 不透明像素最下緣）
        var top = new int[w2]; var bot = new int[w2];
        for (int x = 0; x < w2; x++) { top[x] = -1; bot[x] = -1; }
        int lastX = -1;
        for (int x = bladeX0; x <= Math.Min(bladeX1, w - 1); x++)
        {
            int cnt = 0, dmn = int.MaxValue, omx = int.MinValue;
            for (int y = Math.Max(0, ry0); y < Math.Min(h, ry1); y++)
            {
                int i = (y * w2 + x) * 4;
                if (o[i + 3] < 200) continue;
                if (y > omx) omx = y;
                double lum = 0.299 * o[i + 2] + 0.587 * o[i + 1] + 0.114 * o[i];
                if (lum >= darkMax) continue;
                cnt++; if (y < dmn) dmn = y;
            }
            if (cnt >= 2) { top[x] = dmn - mTop; bot[x] = omx; lastX = x; }
        }
        // 中間沒認出來的欄用左右兩邊內插補起來，免得刀身被切出一條縫
        {
            int prev = -1;
            for (int x = bladeX0; x <= lastX; x++)
            {
                if (top[x] < 0) continue;
                if (prev >= 0 && x - prev > 1)
                    for (int k = prev + 1; k < x; k++)
                    {
                        double f = (k - prev) / (double)(x - prev);
                        top[k] = (int)Math.Round(top[prev] + (top[x] - top[prev]) * f);
                        bot[k] = (int)Math.Round(bot[prev] + (bot[x] - bot[prev]) * f);
                    }
                prev = x;
            }
        }
        // 刀尖：最後一欄之後再延伸 tipExtend 欄，上下緣往中間收成尖的
        if (lastX > 0)
            for (int k = 1; k <= tipExtend && lastX + k < w; k++)
            {
                double f = 1 - k / (double)(tipExtend + 1);
                int c = (top[lastX] + bot[lastX]) / 2, half = (int)Math.Ceiling((bot[lastX] - top[lastX]) * 0.5 * f);
                top[lastX + k] = c - half; bot[lastX + k] = c + half;
            }
        Func<int, int, bool> inBlade = (x, y) => x >= 0 && x < w2 && top[x] >= 0 && y >= top[x] && y <= bot[x];
        Func<int, int, bool> inBladeLoose = (x, y) => x >= 0 && x < w2 && top[x] >= 0 && y >= top[x] - 3 && y <= bot[x] + 3;

        // 3. 刀身外面的刀光 T
        var T = new float[w2 * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w2; x++)
            {
                int p = y * w2 + x;
                if (m[p] > 0 && !inBlade(x, y)) T[p] = m[p];
            }

        // 4. 從原圖拿掉刀光（外擴約 4 像素）、附近淡淡的光暈（alpha < 64）、刀身右邊刀身外的淡雜點（alpha < 40）
        var tb = new float[w2 * h];
        for (int p = 0; p < w2 * h; p++) tb[p] = T[p] > 0.02f ? 1f : 0f;
        var near = Blur(tb, w2, h, 2.0);
        var far = Blur(tb, w2, h, 10.0);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w2; x++)
            {
                int p = y * w2 + x, i = p * 4;
                if (o[i + 3] == 0 || inBlade(x, y)) continue;
                if (!(x >= tailX0 - 10 && y >= ry0 - 20 && y < ry1 + 20)) continue;
                bool kill = near[p] > 0.04f || (far[p] > 0.01f && o[i + 3] < 64)
                    || (x >= mainX0 && o[i + 3] < 40 && !inBladeLoose(x, y));
                if (!kill) continue;
                o[i] = o[i + 1] = o[i + 2] = o[i + 3] = 0;
            }

        // 4b. 光只用夠大的刀光塊（小碎片只拿掉、不移出去）
        {
            var lab = new int[w2 * h];
            var queue = new int[w2 * h];
            int cur = 0;
            for (int p0 = 0; p0 < w2 * h; p0++)
            {
                if (T[p0] <= 0.1f || lab[p0] != 0) continue;
                cur++; int qh = 0, qt = 0; queue[qt++] = p0; lab[p0] = cur;
                while (qh < qt)
                {
                    int p = queue[qh++]; int px = p % w2, py = p / w2;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = px + dx, ny = py + dy;
                            if (nx < 0 || ny < 0 || nx >= w2 || ny >= h) continue;
                            int q = ny * w2 + nx;
                            if (T[q] <= 0.1f || lab[q] != 0) continue;
                            lab[q] = cur; queue[qt++] = q;
                        }
                }
                if (qt < minPiece)
                    for (int k = 0; k < qt; k++) lab[queue[k]] = -1;
            }
            for (int p = 0; p < w2 * h; p++)
            {
                if (lab[p] == -1) { T[p] = 0; continue; }
                if (lab[p] != 0 || T[p] <= 0) continue;
                int px = p % w2, py = p / w2; bool keep = false;
                for (int dy = -1; dy <= 1 && !keep; dy++)
                    for (int dx = -1; dx <= 1 && !keep; dx++)
                    {
                        int nx = px + dx, ny = py + dy;
                        if (nx < 0 || ny < 0 || nx >= w2 || ny >= h) continue;
                        if (lab[ny * w2 + nx] > 0) keep = true;
                    }
                if (!keep) T[p] = 0;
            }
        }

        // 5. 光（預乘 alpha），由下往上：柔光 → 白邊 → 刀光本身（原本的筆觸推向白色）
        var g1 = Blur(T, w2, h, sigma1); var g2 = Blur(T, w2, h, sigma2); var gc = Blur(T, w2, h, sigmaCore);
        float max1 = 1e-6f, max2 = 1e-6f;
        for (int p = 0; p < w2 * h; p++) { max1 = Math.Max(max1, g1[p]); max2 = Math.Max(max2, g2[p]); }
        var LR = new float[w2 * h]; var LG = new float[w2 * h]; var LB = new float[w2 * h]; var LA = new float[w2 * h];
        for (int p = 0; p < w2 * h; p++)
        {
            double ga = peak1 * Math.Min(1, Math.Pow(g1[p] / max1, gamma) * 1.6) + peak2 * Math.Min(1, Math.Pow(g2[p] / max2, gamma) * 1.3);
            ga = Math.Min(0.92, ga);
            double fa = Math.Min(1, gc[p] * peakCore);
            double ta = T[p];
            double r = 222 * ga, g = 239 * ga, b = 255 * ga, a = ga;
            r = 246 * fa + r * (1 - fa); g = 250 * fa + g * (1 - fa); b = 255 * fa + b * (1 - fa); a = fa + a * (1 - fa);
            if (ta > 0)
            {
                int x = p % w2, y = p / w2; int si = (y * w + x) * 4;
                double tr = src[si + 2] + (250 - src[si + 2]) * 0.85, tg = src[si + 1] + (253 - src[si + 1]) * 0.85, tbb = src[si] + (255 - src[si]) * 0.85;
                r = tr * ta + r * (1 - ta); g = tg * ta + g * (1 - ta); b = tbb * ta + b * (1 - ta); a = ta + a * (1 - ta);
            }
            if (a <= 0.002) continue;
            LR[p] = (float)r; LG[p] = (float)g; LB[p] = (float)b; LA[p] = (float)a;
        }

        // 6. 光往外推，畫在角色和刀的後面（雙線性取樣）；靠近畫布邊緣淡掉
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w2; x++)
            {
                double sx = x - shiftX, sy = y - shiftY;
                int x0 = (int)Math.Floor(sx), y0 = (int)Math.Floor(sy);
                double fx = sx - x0, fy = sy - y0;
                double pr = 0, pg = 0, pb = 0, pa = 0;
                for (int j = 0; j < 2; j++)
                    for (int k = 0; k < 2; k++)
                    {
                        int xx = x0 + k, yy = y0 + j;
                        if (xx < 0 || yy < 0 || xx >= w2 || yy >= h) continue;
                        double wt = (k == 0 ? 1 - fx : fx) * (j == 0 ? 1 - fy : fy);
                        int q = yy * w2 + xx;
                        pr += LR[q] * wt; pg += LG[q] * wt; pb += LB[q] * wt; pa += LA[q] * wt;
                    }
                if (pa <= 0.002) continue;
                int edge = Math.Min(Math.Min(x, w2 - 1 - x), Math.Min(y, h - 1 - y));
                double fade = Smooth(0, 40, edge);
                pr *= fade; pg *= fade; pb *= fade; pa *= fade;
                if (pa <= 0.002) continue;
                int i = (y * w2 + x) * 4;
                double a = o[i + 3] / 255.0;
                double outA = a + pa * (1 - a);
                o[i] = (byte)Math.Round(Math.Min(255, (o[i] * a + pb * (1 - a)) / outA));
                o[i + 1] = (byte)Math.Round(Math.Min(255, (o[i + 1] * a + pg * (1 - a)) / outA));
                o[i + 2] = (byte)Math.Round(Math.Min(255, (o[i + 2] * a + pr * (1 - a)) / outA));
                o[i + 3] = (byte)Math.Round(outA * 255);
            }

        using (var bmp = new Bitmap(w2, h, PixelFormat.Format32bppArgb))
        {
            var data = bmp.LockBits(new Rectangle(0, 0, w2, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(o, 0, data.Scan0, o.Length);
            bmp.UnlockBits(data);
            bmp.Save(outPath, ImageFormat.Png);
        }
        return "saved " + outPath + " (" + w2 + "x" + h + ")";
    }
}
"@
Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing
$rad = [Math]::PI / 180
if ($Frame -eq "Slash") {
    # PPU 630、刀往上翹 10 度。刀光：刀尖往左上捲回來的那道弧（尾巴到 x 1095）；刀身 x 1150～1500（護手在 1117～1150）
    $d = $Distance * 630; $sx = $d * [Math]::Cos(10 * $rad); $sy = -$d * [Math]::Sin(10 * $rad)
    [SlashGlowTool2]::Run($InPath, $OutPath, 256, 200, 440, 1155, 1095, 322, 1150, 1500, 18, $sx, $sy)
} else {
    # PPU 730、刀往上翹 12 度。刀光：刀尖往上捲的那道弧；刀身 x 1060～1420（護手在 1025～1060）
    $d = $Distance * 730; $sx = $d * [Math]::Cos(12 * $rad); $sy = -$d * [Math]::Sin(12 * $rad)
    [SlashGlowTool2]::Run($InPath, $OutPath, 256, 300, 540, 1065, 1065, 0, 1060, 1420, 16, $sx, $sy)
}

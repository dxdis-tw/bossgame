param(
    [Parameter(Mandatory = $true)][string]$SheetPath,   # Codex 的 2x4 圖（投技 8 格）
    [Parameter(Mandatory = $true)][string]$PosesPath,   # D 的 Resources/DuelTrial/DuelPoses.png（Guard = 第 4 格）
    [Parameter(Mandatory = $true)][string]$OutSheet,    # 輸出 1536x512（4x2 格，每格 384x256）
    [Parameter(Mandatory = $true)][string]$PreviewPath,
    [double]$Scale = 0,                                 # 0 = 自動：第 8 格（站好）的身高縮到跟 D 的 Guard 一樣
    [string]$AirFrames = "1,2,3,4,5",                   # 空中的格：身體重心對齊 Guard 的重心（不是靴底）
    [string]$XShift = "",                               # 某格往右推幾個輸出像素，例 "6:-10,7:5"
    [string]$YShift = "",                               # 某格往下推幾個輸出像素（負數 = 往上），例 "5:-22"
    [string]$Marks = ""                                 # 預覽圖上畫十字（量拳頭用），例 "1:180:40;1:150:140"（格:x:y，格內像素）
)
# 2026-12-14 A：Boss 二階段「裂地騰躍」投技的姿勢（Boss/Resources/DuelTrial/DuelThrowPoses.png）。
# 照 build_duel_melee.ps1（12-03）的做法：每格 384x256、中心點 (192, 223) = 靴底、PPU 100、圖上不畫劍。
# 縮放：第 8 格（站好）的身高 = Guard 的身高（168 像素）。
# 水平：地上的格白頭髮對齊 Guard 的頭；空中的格身體重心對齊 Guard 的重心。
# 垂直：地上的格最低的靴底列對齊第 223 列；空中的格身體重心對齊 Guard 的重心（倒立的格頭在下面，用頭對齊會被裁掉）。
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
public class TImg {
    public int W, H; public byte[] P;  // BGRA straight alpha, stride = W*4
    public TImg(int w, int h) { W = w; H = h; P = new byte[w * h * 4]; }
    public int A(int x, int y) { return P[(y * W + x) * 4 + 3]; }
    public int Luma(int x, int y) { int i = (y * W + x) * 4; return (P[i + 2] * 3 + P[i + 1] * 6 + P[i]) / 10; }
    public static TImg Load(string path) {
        using (var src = new Bitmap(path)) {
            var bmp = src.Clone(new Rectangle(0, 0, src.Width, src.Height), PixelFormat.Format32bppArgb);
            var d = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var img = new TImg(bmp.Width, bmp.Height);
            for (int y = 0; y < img.H; y++) Marshal.Copy(d.Scan0 + y * d.Stride, img.P, y * img.W * 4, img.W * 4);
            bmp.UnlockBits(d); bmp.Dispose();
            return img;
        }
    }
    public TImg Crop(int x0, int y0, int w, int h) {
        var o = new TImg(w, h);
        for (int y = 0; y < h; y++) Buffer.BlockCopy(P, ((y0 + y) * W + x0) * 4, o.P, y * w * 4, w * 4);
        return o;
    }
    public Bitmap ToBitmap() {
        var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        var d = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        for (int y = 0; y < H; y++) Marshal.Copy(P, y * W * 4, d.Scan0 + y * d.Stride, W * 4);
        bmp.UnlockBits(d);
        return bmp;
    }
}
public class TFrame { public TImg Img; public double BootX, FeetY, HairX, HairY, Top, Cx, Cy; public int OffX, OffY; public bool Air; }
public static class DuelThrowBuild {
    // 面積平均縮小（預乘 alpha）；原圖 alpha < 32 的淡霧丟掉
    static TImg CropScale(TImg s, Rectangle r, double k) {
        int dw = (int)Math.Ceiling(r.Width * k), dh = (int)Math.Ceiling(r.Height * k);
        var o = new TImg(dw, dh);
        for (int dy = 0; dy < dh; dy++) for (int dx = 0; dx < dw; dx++) {
            double sx0 = r.X + dx / k, sx1 = r.X + (dx + 1) / k, sy0 = r.Y + dy / k, sy1 = r.Y + (dy + 1) / k;
            double accA = 0, accR = 0, accG = 0, accB = 0, wsum = 0;
            for (int sy = (int)Math.Floor(sy0); sy < Math.Ceiling(sy1); sy++) {
                double wy = Math.Min(sy + 1, sy1) - Math.Max(sy, sy0); if (wy <= 0) continue;
                for (int sx = (int)Math.Floor(sx0); sx < Math.Ceiling(sx1); sx++) {
                    double wx = Math.Min(sx + 1, sx1) - Math.Max(sx, sx0); if (wx <= 0) continue;
                    double w = wx * wy; wsum += w;
                    if (sx < r.X || sy < r.Y || sx >= r.Right || sy >= r.Bottom || sx < 0 || sy < 0 || sx >= s.W || sy >= s.H) continue;
                    int i = (sy * s.W + sx) * 4; int a = s.P[i + 3]; if (a < 32) continue;
                    double af = a / 255.0;
                    accA += w * af; accR += w * af * s.P[i + 2]; accG += w * af * s.P[i + 1]; accB += w * af * s.P[i];
                }
            }
            if (wsum <= 0 || accA <= 0) continue;
            double outA = accA / wsum; if (outA < 4 / 255.0) continue;
            int j = (dy * dw + dx) * 4;
            o.P[j + 3] = (byte)Math.Min(255, Math.Round(outA * 255));
            o.P[j + 2] = (byte)Math.Min(255, Math.Round(accR / accA));
            o.P[j + 1] = (byte)Math.Min(255, Math.Round(accG / accA));
            o.P[j] = (byte)Math.Min(255, Math.Round(accB / accA));
        }
        return o;
    }
    // 每一欄最低的深色實心列；寬度 >= minWidth 的連續欄裡最低的那列 = 靴底
    static void Boots(TImg m, int minWidth, int tol, out double backBootX, out double feetY) {
        var low = new int[m.W]; int lowest = -1;
        for (int x = 0; x < m.W; x++) {
            low[x] = -1;
            for (int y = m.H - 1; y >= 0; y--) if (m.A(x, y) >= 200 && m.Luma(x, y) < 90) { low[x] = y; break; }
        }
        var clusters = new List<int[]>(); int start = -1;
        for (int x = 0; x <= m.W; x++) {
            bool on = x < m.W && low[x] >= 0;
            if (on && start < 0) start = x;
            if (!on && start >= 0) { clusters.Add(new[] { start, x - 1 }); start = -1; }
        }
        foreach (var c in clusters) if (c[1] - c[0] + 1 >= minWidth) for (int x = c[0]; x <= c[1]; x++) lowest = Math.Max(lowest, low[x]);
        feetY = lowest; backBootX = -1; start = -1;
        for (int x = 0; x <= m.W; x++) {
            bool on = x < m.W && low[x] >= lowest - tol;
            if (on && start < 0) start = x;
            if (!on && start >= 0) {
                if (x - start >= minWidth) { backBootX = (start + x - 1) / 2.0; return; }
                start = -1;
            }
        }
    }
    // 最大的一塊白色（白頭髮）的重心
    static void Hair(TImg m, out double hx, out double hy) {
        int W = m.W, H = m.H; var hair = new bool[W, H]; var seen = new bool[W, H];
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) {
            if (m.A(x, y) < 200) continue; int i = (y * W + x) * 4;
            int r = m.P[i + 2], g = m.P[i + 1], b = m.P[i];
            int mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b));
            if (mn >= 140 && mx - mn <= 40) hair[x, y] = true;
        }
        int bestArea = 0; hx = -1; hy = -1; var st = new Stack<int>();
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) {
            if (!hair[x, y] || seen[x, y]) continue;
            int area = 0, x0 = x, x1 = x, y0 = y, y1 = y; long sx = 0, sy = 0;
            st.Push(y * W + x); seen[x, y] = true;
            while (st.Count > 0) {
                int v = st.Pop(), cx = v % W, cy = v / W; area++; sx += cx; sy += cy;
                if (cx < x0) x0 = cx; if (cx > x1) x1 = cx; if (cy < y0) y0 = cy; if (cy > y1) y1 = cy;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) {
                    int nx = cx + dx, ny = cy + dy;
                    if (nx < 0 || ny < 0 || nx >= W || ny >= H || seen[nx, ny] || !hair[nx, ny]) continue;
                    seen[nx, ny] = true; st.Push(ny * W + nx);
                }
            }
            int bw = x1 - x0 + 1, bh = y1 - y0 + 1;
            double aspect = Math.Max(bw, bh) / (double)Math.Min(bw, bh), fill = area / (double)(bw * bh);
            if (area >= 6 && aspect <= 3 && fill >= 0.15 && area > bestArea) { bestArea = area; hx = sx / (double)area; hy = sy / (double)area; }
        }
    }
    // 實心像素（alpha >= 200）的重心
    static void Centroid(TImg m, out double cx, out double cy) {
        double sx = 0, sy = 0, n = 0;
        for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++) if (m.A(x, y) >= 200) { sx += x; sy += y; n++; }
        cx = n > 0 ? sx / n : m.W / 2.0; cy = n > 0 ? sy / n : m.H / 2.0;
    }
    static double TopRow(TImg m) {
        for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++) if (m.A(x, y) >= 64) return y;
        return -1;
    }
    static Rectangle Bounds(TImg s, int x0, int y0, int w, int h) {
        int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
        for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++)
            if (s.A(x, y) >= 32) { if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y; }
        if (maxX < 0) return Rectangle.Empty;
        return new Rectangle(minX - 2, minY - 2, maxX - minX + 5, maxY - minY + 5);
    }
    public const int CW = 384, CH = 256;   // 輸出的一格；中心點在 (CW/2, 223)
    static Dictionary<int, int> ParseShift(string list) {
        var d = new Dictionary<int, int>();
        foreach (var s in list.Split(',')) if (s.Trim().Length > 0) { var kv = s.Split(':'); d[int.Parse(kv[0].Trim())] = int.Parse(kv[1].Trim()); }
        return d;
    }
    public static string Run(string sheetPath, string posesPath, string outSheet, string previewPath,
                             double k, string airList, string shiftList, string yShiftList, string markList) {
        var sb = new StringBuilder();
        var poses = TImg.Load(posesPath);
        var guard = poses.Crop(0, 256, 256, 256);   // Pose.Guard = 第 4 個 = 第 0 欄、第 1 列
        double gBoot, gFeet, gHx, gHy, gCx, gCy; Boots(guard, 4, 6, out gBoot, out gFeet); Hair(guard, out gHx, out gHy); Centroid(guard, out gCx, out gCy);
        double gTop = TopRow(guard), gHeight = gFeet - gTop;
        double wide = (CW - 256) / 2.0;   // Guard（256 寬）放在寬格子的正中間
        gBoot += wide; gHx += wide; gCx += wide;
        sb.AppendLine(string.Format("Guard: feet row {0}, hair ({1:F1},{2:F1}), centroid ({3:F1},{4:F1}), top {5}, height {6}", gFeet, gHx, gHy, gCx, gCy, gTop, gHeight));
        var air = new HashSet<int>(); foreach (var s in airList.Split(',')) if (s.Trim().Length > 0) air.Add(int.Parse(s.Trim()));
        var shift = ParseShift(shiftList);
        var yShift = ParseShift(yShiftList);
        var sheet = TImg.Load(sheetPath);
        int cw = sheet.W / 4, ch = sheet.H / 2;
        if (k <= 0) {   // 第 8 格（站好）的身高 → Guard 的身高
            var r8 = Bounds(sheet, 3 * cw, ch, cw, ch);
            var img8 = CropScale(sheet, r8, 1.0);
            double bx, fy; Boots(img8, 8, 12, out bx, out fy);
            double h = fy - TopRow(img8);
            k = gHeight / h;
            sb.AppendLine(string.Format("sheet {0}x{1}: frame 8 standing height {2:F0} px -> scale {3:F3}", sheet.W, sheet.H, h, k));
        }
        var frames = new TFrame[8];
        for (int f = 0; f < 8; f++) {
            var fr = new TFrame { Air = air.Contains(f + 1) };
            frames[f] = fr;
            var r = Bounds(sheet, f % 4 * cw, f / 4 * ch, cw, ch);
            fr.Img = CropScale(sheet, r, k);
            Boots(fr.Img, 4, 6, out fr.BootX, out fr.FeetY);
            Hair(fr.Img, out fr.HairX, out fr.HairY);
            Centroid(fr.Img, out fr.Cx, out fr.Cy);
            fr.Top = TopRow(fr.Img);
            if (fr.Air) { fr.OffX = (int)Math.Round(gCx - fr.Cx); fr.OffY = (int)Math.Round(gCy - fr.Cy); }
            else { fr.OffX = (int)Math.Round(fr.HairX >= 0 ? gHx - fr.HairX : gBoot - fr.BootX); fr.OffY = (int)Math.Round(gFeet - fr.FeetY); }
            if (shift.ContainsKey(f + 1)) fr.OffX += shift[f + 1];
            if (yShift.ContainsKey(f + 1)) fr.OffY += yShift[f + 1];
        }
        var outImg = new TImg(4 * CW, 2 * CH);
        for (int f = 0; f < 8; f++) {
            var fr = frames[f];
            int ox = f % 4 * CW, oy = f / 4 * CH, clipped = 0, bx0 = 999, by0 = 999, bx1 = -1, by1 = -1;
            for (int y = 0; y < fr.Img.H; y++) for (int x = 0; x < fr.Img.W; x++) {
                if (fr.Img.A(x, y) == 0) continue;
                int X = x + fr.OffX, Y = y + fr.OffY;
                if (X < 0 || Y < 0 || X >= CW || Y >= CH) { clipped++; continue; }
                Buffer.BlockCopy(fr.Img.P, (y * fr.Img.W + x) * 4, outImg.P, ((oy + Y) * outImg.W + ox + X) * 4, 4);
                if (X < bx0) bx0 = X; if (X > bx1) bx1 = X; if (Y < by0) by0 = Y; if (Y > by1) by1 = Y;
            }
            sb.AppendLine(string.Format("frame {0}: {1}{2}x{3}, feet {4} hair ({5:F1},{6:F1}) centroid ({7:F1},{8:F1}) -> offset ({9},{10}); cell bbox x {11}-{12} y {13}-{14}; clipped px {15}",
                f + 1, fr.Air ? "AIR " : "", fr.Img.W, fr.Img.H, fr.FeetY, fr.HairX, fr.HairY, fr.Cx, fr.Cy, fr.OffX, fr.OffY, bx0, bx1, by0, by1, clipped));
        }
        using (var bmp = outImg.ToBitmap()) bmp.Save(outSheet, ImageFormat.Png);
        // 預覽（2 倍）：灰底、淡淡的 Guard、綠色靴底線、紅色中心點、每 20 像素的格線、量拳頭用的十字
        var marks = new List<int[]>();
        foreach (var s in markList.Split(';')) if (s.Trim().Length > 0) { var p = s.Split(':'); marks.Add(new[] { int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2]) }); }
        int z = 2, pad = 8, pcw = CW * z, pch = CH * z, gx = (int)Math.Round(wide) * z;
        using (var prev = new Bitmap(pad + 4 * (pcw + pad), pad + 2 * (pch + pad)))
        using (var g = Graphics.FromImage(prev))
        using (var sheetBmp = outImg.ToBitmap())
        using (var guardBmp = guard.ToBitmap())
        using (var font = new Font("Arial", 16, FontStyle.Bold))
        using (var small = new Font("Arial", 9))
        using (var grid = new Pen(Color.FromArgb(60, 0, 0, 255)))
        using (var grid100 = new Pen(Color.FromArgb(120, 0, 0, 255)))
        using (var markPen = new Pen(Color.FromArgb(255, 0, 255), 2)) {
            g.Clear(Color.FromArgb(150, 150, 150));
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            var ghost = new ImageAttributes(); ghost.SetColorMatrix(new ColorMatrix { Matrix33 = 0.25f });
            for (int f = 0; f < 8; f++) {
                int px = pad + f % 4 * (pcw + pad), py = pad + f / 4 * (pch + pad);
                g.FillRectangle(new SolidBrush(Color.FromArgb(215, 215, 215)), px, py, pcw, pch);
                g.DrawImage(guardBmp, new Rectangle(px + gx, py, 256 * z, pch), 0, 0, 256, 256, GraphicsUnit.Pixel, ghost);
                g.DrawImage(sheetBmp, new Rectangle(px, py, pcw, pch), f % 4 * CW, f / 4 * CH, CW, CH, GraphicsUnit.Pixel);
                for (int v = 0; v <= CW; v += 20) g.DrawLine(v % 100 == 0 ? grid100 : grid, px + v * z, py, px + v * z, py + pch);
                for (int v = 0; v <= CH; v += 20) g.DrawLine(v % 100 == 0 ? grid100 : grid, px, py + v * z, px + pcw, py + v * z);
                for (int v = 0; v <= CW; v += 100) g.DrawString(v.ToString(), small, Brushes.Blue, px + v * z + 1, py + pch - 14);
                for (int v = 0; v <= CH; v += 100) g.DrawString(v.ToString(), small, Brushes.Blue, px + 1, py + v * z + 1);
                int cx = px + CW / 2 * z;
                g.DrawLine(Pens.Green, px, py + 223 * z, px + pcw, py + 223 * z);
                g.DrawLine(Pens.Red, cx - 8, py + 223 * z, cx + 8, py + 223 * z);
                g.DrawLine(Pens.Red, cx, py + 223 * z - 8, cx, py + 223 * z + 8);
                foreach (var m in marks) if (m[0] == f + 1) {
                    int mx = px + m[1] * z, my = py + m[2] * z;
                    g.DrawLine(markPen, mx - 10, my, mx + 10, my); g.DrawLine(markPen, mx, my - 10, mx, my + 10);
                }
                g.DrawString((f + 1).ToString(), font, Brushes.Black, px + 4, py + 4);
            }
            prev.Save(previewPath, ImageFormat.Png);
        }
        return sb.ToString();
    }
}
"@
[DuelThrowBuild]::Run($SheetPath, $PosesPath, $OutSheet, $PreviewPath, $Scale, $AirFrames, $XShift, $YShift, $Marks)

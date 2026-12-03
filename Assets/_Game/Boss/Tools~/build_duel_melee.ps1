param(
    [Parameter(Mandatory = $true)][string]$SheetA,      # 2x4 sheet: frames 1-8 (slash + backstep)
    [Parameter(Mandatory = $true)][string]$SheetB,      # 2x4 sheet: frames 9-16 (jump slam)
    [Parameter(Mandatory = $true)][string]$PosesPath,   # D's Resources/DuelTrial/DuelPoses.png (Guard = cell 4)
    [Parameter(Mandatory = $true)][string]$OutSheet,    # 1024x1024 output, same layout as DuelPoses.png
    [Parameter(Mandatory = $true)][string]$PreviewPath,
    [double]$ScaleA = 0,                                # 0 = auto: frame 5 standing height -> Guard height
    [double]$ScaleB = 0,                                # 0 = auto: frame 16 standing height -> Guard height
    [string]$AirFrames = "7,11,12,13",                  # 1-based; vertically aligned by the head instead of the boots
    [string]$Skip = "",                                 # 1-based frames to leave empty (bad AI cells)
    [string]$XShift = ""                                # manual horizontal nudges in output px, e.g. "2:10,4:10"
)
# Builds Boss/Resources/DuelTrial/DuelMeleePoses.png from two AI sheets (2026-12-03, A for the phase-two melee moves).
# Output: 4x4 cells of 384x256 (wider than D's 256 so lunges are not clipped), pivot (0.5, 33/256) = boots on row 223,
# PPU 100, no sword drawn. DuelSwordRig reads it with the same cell size.
# Horizontal: white-hair centroid -> Guard's hair (D's poses keep the head near the same x and let legs/cloak spread).
# Vertical: ground frames lowest boot row -> Guard's feet row; air frames hair -> Guard's hair.
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
public class DImg {
    public int W, H; public byte[] P;  // BGRA straight alpha, stride = W*4
    public DImg(int w, int h) { W = w; H = h; P = new byte[w * h * 4]; }
    public int A(int x, int y) { return P[(y * W + x) * 4 + 3]; }
    public int Luma(int x, int y) { int i = (y * W + x) * 4; return (P[i + 2] * 3 + P[i + 1] * 6 + P[i]) / 10; }
    public static DImg Load(string path) {
        using (var src = new Bitmap(path)) {
            var bmp = src.Clone(new Rectangle(0, 0, src.Width, src.Height), PixelFormat.Format32bppArgb);
            var d = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var img = new DImg(bmp.Width, bmp.Height);
            for (int y = 0; y < img.H; y++) Marshal.Copy(d.Scan0 + y * d.Stride, img.P, y * img.W * 4, img.W * 4);
            bmp.UnlockBits(d); bmp.Dispose();
            return img;
        }
    }
    public DImg Crop(int x0, int y0, int w, int h) {
        var o = new DImg(w, h);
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
public class DFrame { public DImg Img; public double BootX, FeetY, HairX, HairY, Top; public int OffX, OffY; public bool Air, Empty; }
public static class DuelMeleeBuild {
    // Area-average downscale with premultiplied alpha; alpha < 32 in the source is haze and is dropped.
    static DImg CropScale(DImg s, Rectangle r, double k) {
        int dw = (int)Math.Ceiling(r.Width * k), dh = (int)Math.Ceiling(r.Height * k);
        var o = new DImg(dw, dh);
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
    // Lowest dark opaque row of each column; clusters of >= minWidth columns within tol of the lowest.
    static void Boots(DImg m, int minWidth, int tol, out double backBootX, out double feetY) {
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
    // Centroid of the largest compact near-white blob (the white hair).
    static void Hair(DImg m, out double hx, out double hy) {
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
    static double TopRow(DImg m) {
        for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++) if (m.A(x, y) >= 64) return y;
        return -1;
    }
    static Rectangle Bounds(DImg s, int x0, int y0, int w, int h) {
        int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
        for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++)
            if (s.A(x, y) >= 32) { if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y; }
        if (maxX < 0) return Rectangle.Empty;
        return new Rectangle(minX - 2, minY - 2, maxX - minX + 5, maxY - minY + 5);
    }
    // Standing height (top row -> boots) of one cell at scale 1, to pick the scale automatically.
    static double StandingHeight(DImg sheet, int cell) {
        int cw = sheet.W / 4, ch = sheet.H / 2;
        var r = Bounds(sheet, cell % 4 * cw, cell / 4 * ch, cw, ch);
        var img = CropScale(sheet, r, 1.0);
        double bx, fy; Boots(img, 8, 12, out bx, out fy);
        return fy - TopRow(img);
    }
    public const int CW = 384, CH = 256;   // output cell; pivot at (CW/2, 223)
    public static string Run(string sheetA, string sheetB, string posesPath, string outSheet, string previewPath,
                             double kA, double kB, string airList, string skipList, string shiftList) {
        var sb = new StringBuilder();
        var poses = DImg.Load(posesPath);
        var guard = poses.Crop(0, 256, 256, 256);   // Pose.Guard = index 4 = column 0, row 1
        double gBoot, gFeet, gHx, gHy; Boots(guard, 4, 6, out gBoot, out gFeet); Hair(guard, out gHx, out gHy);
        double gTop = TopRow(guard), gHeight = gFeet - gTop;
        sb.AppendLine(string.Format("Guard: back boot x {0:F1}, feet row {1}, hair ({2:F1},{3:F1}), top {4}, height {5}", gBoot, gFeet, gHx, gHy, gTop, gHeight));
        double wide = (CW - 256) / 2.0;   // Guard (256 wide) placed in the middle of a wide cell
        gBoot += wide; gHx += wide;
        var air = new HashSet<int>(); foreach (var s in airList.Split(',')) if (s.Trim().Length > 0) air.Add(int.Parse(s.Trim()));
        var skip = new HashSet<int>(); foreach (var s in skipList.Split(',')) if (s.Trim().Length > 0) skip.Add(int.Parse(s.Trim()));
        var shift = new Dictionary<int, int>();
        foreach (var s in shiftList.Split(',')) if (s.Trim().Length > 0) { var kv = s.Split(':'); shift[int.Parse(kv[0].Trim())] = int.Parse(kv[1].Trim()); }
        var sheets = new[] { DImg.Load(sheetA), DImg.Load(sheetB) };
        var scales = new[] { kA, kB };
        int[] standing = { 4, 7 };   // frame 5 (RECOVER) and frame 16 (READY), 0-based within each sheet
        for (int s = 0; s < 2; s++) if (scales[s] <= 0) {
            double h = StandingHeight(sheets[s], standing[s]);
            scales[s] = gHeight / h;
            sb.AppendLine(string.Format("sheet {0}: {1}x{2}, standing height {3:F0} px -> scale {4:F3}", s == 0 ? "A" : "B", sheets[s].W, sheets[s].H, h, scales[s]));
        }
        var frames = new DFrame[16];
        for (int f = 0; f < 16; f++) {
            var sheet = sheets[f / 8]; int cell = f % 8; double k = scales[f / 8];
            int cw = sheet.W / 4, ch = sheet.H / 2;
            var fr = new DFrame { Air = air.Contains(f + 1), Empty = skip.Contains(f + 1) };
            frames[f] = fr;
            if (fr.Empty) continue;
            var r = Bounds(sheet, cell % 4 * cw, cell / 4 * ch, cw, ch);
            if (r.IsEmpty) { fr.Empty = true; continue; }
            fr.Img = CropScale(sheet, r, k);
            Boots(fr.Img, 4, 6, out fr.BootX, out fr.FeetY);
            Hair(fr.Img, out fr.HairX, out fr.HairY);
            fr.Top = TopRow(fr.Img);
            // x: head over Guard's head (fallback: back boot); y: boots on the floor row, or head height in the air
            fr.OffX = (int)Math.Round(fr.HairX >= 0 ? gHx - fr.HairX : gBoot - fr.BootX);
            if (shift.ContainsKey(f + 1)) fr.OffX += shift[f + 1];
            if (fr.Air && fr.HairY >= 0) fr.OffY = (int)Math.Round(gHy - fr.HairY);
            else if (fr.Air) fr.OffY = (int)Math.Round(gTop - fr.Top);
            else fr.OffY = (int)Math.Round(gFeet - fr.FeetY);
        }
        var outImg = new DImg(4 * CW, 4 * CH);
        for (int f = 0; f < 16; f++) {
            var fr = frames[f];
            if (fr.Empty) { sb.AppendLine(string.Format("frame {0,2}: EMPTY", f + 1)); continue; }
            int ox = f % 4 * CW, oy = f / 4 * CH, clipped = 0, bx0 = 999, by0 = 999, bx1 = -1, by1 = -1;
            for (int y = 0; y < fr.Img.H; y++) for (int x = 0; x < fr.Img.W; x++) {
                if (fr.Img.A(x, y) == 0) continue;
                int X = x + fr.OffX, Y = y + fr.OffY;
                if (X < 0 || Y < 0 || X >= CW || Y >= CH) { clipped++; continue; }
                Buffer.BlockCopy(fr.Img.P, (y * fr.Img.W + x) * 4, outImg.P, ((oy + Y) * outImg.W + ox + X) * 4, 4);
                if (X < bx0) bx0 = X; if (X > bx1) bx1 = X; if (Y < by0) by0 = Y; if (Y > by1) by1 = Y;
            }
            sb.AppendLine(string.Format("frame {0,2}: {1}{2}x{3}, boot {4:F1} feet {5} hair ({6:F1},{7:F1}) -> offset ({8},{9}); cell bbox x {10}-{11} y {12}-{13}; clipped px {14}",
                f + 1, fr.Air ? "AIR " : "", fr.Img.W, fr.Img.H, fr.BootX, fr.FeetY, fr.HairX, fr.HairY, fr.OffX, fr.OffY, bx0, bx1, by0, by1, clipped));
        }
        using (var bmp = outImg.ToBitmap()) bmp.Save(outSheet, ImageFormat.Png);
        // Preview at 2x: each cell on grey, Guard ghost, green feet line, red pivot cross, frame number.
        int z = 2, pad = 8, pcw = CW * z, pch = CH * z, gx = (int)Math.Round(wide) * z;
        using (var prev = new Bitmap(pad + 4 * (pcw + pad), pad + 4 * (pch + pad)))
        using (var g = Graphics.FromImage(prev))
        using (var sheetBmp = outImg.ToBitmap())
        using (var guardBmp = guard.ToBitmap())
        using (var font = new Font("Arial", 16, FontStyle.Bold)) {
            g.Clear(Color.FromArgb(150, 150, 150));
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            var ghost = new ImageAttributes(); ghost.SetColorMatrix(new ColorMatrix { Matrix33 = 0.25f });
            for (int f = 0; f < 16; f++) {
                int px = pad + f % 4 * (pcw + pad), py = pad + f / 4 * (pch + pad);
                g.FillRectangle(new SolidBrush(Color.FromArgb(215, 215, 215)), px, py, pcw, pch);
                g.DrawImage(guardBmp, new Rectangle(px + gx, py, 256 * z, pch), 0, 0, 256, 256, GraphicsUnit.Pixel, ghost);
                g.DrawImage(sheetBmp, new Rectangle(px, py, pcw, pch), f % 4 * CW, f / 4 * CH, CW, CH, GraphicsUnit.Pixel);
                int cx = px + CW / 2 * z;
                g.DrawLine(Pens.Green, px, py + 223 * z, px + pcw, py + 223 * z);
                g.DrawLine(Pens.Red, cx - 8, py + 223 * z, cx + 8, py + 223 * z);
                g.DrawLine(Pens.Red, cx, py + 223 * z - 8, cx, py + 223 * z + 8);
                g.DrawString((f + 1).ToString(), font, Brushes.Black, px + 4, py + 4);
            }
            prev.Save(previewPath, ImageFormat.Png);
        }
        return sb.ToString();
    }
}
"@
[DuelMeleeBuild]::Run($SheetA, $SheetB, $PosesPath, $OutSheet, $PreviewPath, $ScaleA, $ScaleB, $AirFrames, $Skip, $XShift)

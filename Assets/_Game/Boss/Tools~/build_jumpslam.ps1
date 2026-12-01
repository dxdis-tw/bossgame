param(
    [Parameter(Mandatory = $true)][string]$SheetPath,
    [Parameter(Mandatory = $true)][string]$IdlePath,
    [Parameter(Mandatory = $true)][string]$OutDir,
    [Parameter(Mandatory = $true)][string]$PreviewPath,
    [double]$Scale = 0.67,
    [int]$CanvasW = 320,
    [int]$CanvasH = 360,
    [string]$SourcePoints = ""   # "frame,x,y;frame,x,y" (frame 1-8, sheet coords) -> printed as canvas coords + Unity offset
)
# Cut the 2x4 Jump Slam sheet into 8 frames, scale (area average, premultiplied alpha), align and save.
# Ground frames 1,2,7,8: back boot centre -> Idle back boot centre, lowest boot row -> Idle feet row (centre + 79).
# Air frames 3-6: hair centroid -> frame 2's hair centroid.
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
public class Img {
    public int W, H; public byte[] P;  // BGRA straight alpha, stride = W*4
    public Img(int w, int h) { W = w; H = h; P = new byte[w * h * 4]; }
    public int A(int x, int y) { return P[(y * W + x) * 4 + 3]; }
    public int Luma(int x, int y) { int i = (y * W + x) * 4; return (P[i + 2] * 3 + P[i + 1] * 6 + P[i]) / 10; }
    public static Img Load(string path) {
        using (var src = new Bitmap(path)) {
            var bmp = src.Clone(new Rectangle(0, 0, src.Width, src.Height), PixelFormat.Format32bppArgb);
            var d = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var img = new Img(bmp.Width, bmp.Height);
            for (int y = 0; y < img.H; y++) Marshal.Copy(d.Scan0 + y * d.Stride, img.P, y * img.W * 4, img.W * 4);
            bmp.UnlockBits(d); bmp.Dispose();
            return img;
        }
    }
    public Bitmap ToBitmap() {
        var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        var d = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        for (int y = 0; y < H; y++) Marshal.Copy(P, y * W * 4, d.Scan0 + y * d.Stride, W * 4);
        bmp.UnlockBits(d);
        return bmp;
    }
}
public class Frame {
    public Img Img; public double SrcX0, SrcY0;  // sheet coords of the crop origin (before scaling)
    public double BootX, FeetY, HairX, HairY; public int OffX, OffY;
}
public static class JumpSlamBuild {
    static Img CropScale(Img s, Rectangle r, double k) {
        int dw = (int)Math.Ceiling(r.Width * k), dh = (int)Math.Ceiling(r.Height * k);
        var o = new Img(dw, dh);
        for (int dy = 0; dy < dh; dy++) for (int dx = 0; dx < dw; dx++) {
            double sx0 = r.X + dx / k, sx1 = r.X + (dx + 1) / k, sy0 = r.Y + dy / k, sy1 = r.Y + (dy + 1) / k;
            double accA = 0, accR = 0, accG = 0, accB = 0, wsum = 0;
            for (int sy = (int)Math.Floor(sy0); sy < Math.Ceiling(sy1); sy++) {
                double wy = Math.Min(sy + 1, sy1) - Math.Max(sy, sy0); if (wy <= 0) continue;
                for (int sx = (int)Math.Floor(sx0); sx < Math.Ceiling(sx1); sx++) {
                    double wx = Math.Min(sx + 1, sx1) - Math.Max(sx, sx0); if (wx <= 0) continue;
                    double w = wx * wy; wsum += w;
                    if (sx < r.X || sy < r.Y || sx >= r.Right || sy >= r.Bottom || sx >= s.W || sy >= s.H) continue;
                    int i = (sy * s.W + sx) * 4; int a = s.P[i + 3]; if (a < 32) continue;  // faint haze removed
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
    static void Boots(Img m, int minWidth, int tol, out double backBootX, out double feetY) {
        var low = new int[m.W]; int lowest = -1;
        for (int x = 0; x < m.W; x++) {
            low[x] = -1;
            for (int y = m.H - 1; y >= 0; y--) if (m.A(x, y) >= 200 && m.Luma(x, y) < 90) { low[x] = y; break; }
        }
        // lowest among clusters wide enough (ignore thin blade tips)
        var clusters = new List<int[]>();
        int start = -1;
        for (int x = 0; x <= m.W; x++) {
            bool on = x < m.W && low[x] >= 0;
            if (on && start < 0) start = x;
            if (!on && start >= 0) { clusters.Add(new[] { start, x - 1 }); start = -1; }
        }
        foreach (var c in clusters) if (c[1] - c[0] + 1 >= minWidth) for (int x = c[0]; x <= c[1]; x++) lowest = Math.Max(lowest, low[x]);
        feetY = lowest; backBootX = -1;
        start = -1;
        for (int x = 0; x <= m.W; x++) {
            bool on = x < m.W && low[x] >= lowest - tol;
            if (on && start < 0) start = x;
            if (!on && start >= 0) {
                if (x - start >= minWidth) { backBootX = (start + x - 1) / 2.0; return; }  // leftmost = back boot (facing right)
                start = -1;
            }
        }
    }
    static void Hair(Img m, out double hx, out double hy) {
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
            if (area >= 6 && aspect <= 2.5 && fill >= 0.2 && area > bestArea) { bestArea = area; hx = sx / (double)area; hy = sy / (double)area; }
        }
    }
    public static string Run(string sheetPath, string idlePath, string outDir, string previewPath, double k, int cw, int ch, string points) {
        var sb = new StringBuilder();
        var sheet = Img.Load(sheetPath); var idle = Img.Load(idlePath);
        double idleBoot, idleFeet; Boots(idle, 4, 6, out idleBoot, out idleFeet);
        double idleHx, idleHy; Hair(idle, out idleHx, out idleHy);
        // Idle is 320x200 with its pivot at the image centre -> relative to centre
        double idleBootRel = idleBoot - idle.W / 2.0, idleFeetRel = idleFeet - idle.H / 2.0;
        sb.AppendLine(string.Format("Idle: back boot x {0:F1} (rel {1:F1}), feet row {2} (rel {3:F1}), hair ({4:F1},{5:F1})", idleBoot, idleBootRel, idleFeet, idleFeetRel, idleHx, idleHy));
        int cols = 4, cellW = sheet.W / cols, cellH = sheet.H / 2;
        var frames = new Frame[8];
        for (int f = 0; f < 8; f++) {
            int c = f % cols, rr = f / cols;
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            for (int y = rr * cellH; y < (rr + 1) * cellH; y++) for (int x = c * cellW; x < (c + 1) * cellW; x++)
                if (sheet.A(x, y) >= 32) { if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y; }
            var rect = new Rectangle(minX - 2, minY - 2, maxX - minX + 5, maxY - minY + 5);
            var fr = new Frame { Img = CropScale(sheet, rect, k), SrcX0 = rect.X, SrcY0 = rect.Y };
            Boots(fr.Img, 4, 6, out fr.BootX, out fr.FeetY);
            Hair(fr.Img, out fr.HairX, out fr.HairY);
            frames[f] = fr;
        }
        double cx = cw / 2.0, cy = ch / 2.0;
        int[] ground = { 0, 1, 6, 7 };
        foreach (int f in ground) {
            var fr = frames[f];
            fr.OffX = (int)Math.Round(cx + idleBootRel - fr.BootX);
            fr.OffY = (int)Math.Round(cy + idleFeetRel - fr.FeetY);
        }
        double refHx = frames[1].OffX + frames[1].HairX, refHy = frames[1].OffY + frames[1].HairY;
        for (int f = 2; f <= 5; f++) {
            var fr = frames[f];
            fr.OffX = (int)Math.Round(refHx - fr.HairX);
            fr.OffY = (int)Math.Round(refHy - fr.HairY);
        }
        System.IO.Directory.CreateDirectory(outDir);
        var canvases = new Img[8];
        for (int f = 0; f < 8; f++) {
            var fr = frames[f]; var cv = new Img(cw, ch); int clipped = 0;
            int bx0 = int.MaxValue, by0 = int.MaxValue, bx1 = -1, by1 = -1;
            for (int y = 0; y < fr.Img.H; y++) for (int x = 0; x < fr.Img.W; x++) {
                if (fr.Img.A(x, y) == 0) continue;
                int X = x + fr.OffX, Y = y + fr.OffY;
                if (X < 0 || Y < 0 || X >= cw || Y >= ch) { clipped++; continue; }
                Buffer.BlockCopy(fr.Img.P, (y * fr.Img.W + x) * 4, cv.P, (Y * cw + X) * 4, 4);
                if (X < bx0) bx0 = X; if (X > bx1) bx1 = X; if (Y < by0) by0 = Y; if (Y > by1) by1 = Y;
            }
            canvases[f] = cv;
            using (var bmp = cv.ToBitmap()) bmp.Save(System.IO.Path.Combine(outDir, "Boss_JumpSlam_0" + (f + 1) + ".png"), ImageFormat.Png);
            sb.AppendLine(string.Format("frame {0}: scaled {1}x{2}, bootX {3:F1} feetY {4} hair ({5:F1},{6:F1}) -> offset ({7},{8}); canvas bbox x {9}-{10} y {11}-{12}; clipped px {13}",
                f + 1, fr.Img.W, fr.Img.H, fr.BootX, fr.FeetY, fr.HairX, fr.HairY, fr.OffX, fr.OffY, bx0, bx1, by0, by1, clipped));
        }
        if (!string.IsNullOrEmpty(points)) foreach (var p in points.Split(';')) {
            var v = p.Split(','); int f = int.Parse(v[0]) - 1; double sx = double.Parse(v[1]), sy = double.Parse(v[2]);
            var fr = frames[f];
            double X = (sx - fr.SrcX0) * k + fr.OffX, Y = (sy - fr.SrcY0) * k + fr.OffY;
            sb.AppendLine(string.Format("point frame {0} sheet ({1},{2}) -> canvas ({3:F1},{4:F1}) -> Unity offset from centre ({5:F2}, {6:F2}) units",
                f + 1, sx, sy, X, Y, (X - cx) / 100.0, (cy - Y) / 100.0));
        }
        // Preview: Idle (in a same-size canvas) + 8 frames, ground line at feet row, centre cross. Second row: Idle ghost over each frame.
        int pad = 10, n = 9;
        using (var prev = new Bitmap(pad + n * (cw + pad), pad + 2 * (ch + pad)))
        using (var g = Graphics.FromImage(prev)) {
            g.Clear(Color.FromArgb(200, 200, 200));
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            var idleCanvas = new Img(cw, ch);
            int iox = (int)Math.Round(cx - idle.W / 2.0), ioy = (int)Math.Round(cy - idle.H / 2.0);
            for (int y = 0; y < idle.H; y++) for (int x = 0; x < idle.W; x++) {
                int X = x + iox, Y = y + ioy; if (X < 0 || Y < 0 || X >= cw || Y >= ch) continue;
                Buffer.BlockCopy(idle.P, (y * idle.W + x) * 4, idleCanvas.P, (Y * cw + X) * 4, 4);
            }
            using (var idleBmp = idleCanvas.ToBitmap()) {
                var ghost = new ImageAttributes();
                ghost.SetColorMatrix(new ColorMatrix { Matrix33 = 0.35f });
                for (int i = 0; i < n; i++) {
                    int ox = pad + i * (cw + pad);
                    for (int row = 0; row < 2; row++) {
                        int oy = pad + row * (ch + pad);
                        g.FillRectangle(new SolidBrush(Color.FromArgb(225, 225, 225)), ox, oy, cw, ch);
                        if (i == 0) g.DrawImage(idleBmp, ox, oy, cw, ch);
                        else {
                            using (var fb = canvases[i - 1].ToBitmap()) g.DrawImage(fb, ox, oy, cw, ch);
                            if (row == 1) g.DrawImage(idleBmp, new Rectangle(ox, oy, cw, ch), 0, 0, cw, ch, GraphicsUnit.Pixel, ghost);
                        }
                        int feetLine = oy + (int)Math.Round(cy + idleFeetRel) + 1;
                        g.DrawLine(Pens.Green, ox, feetLine, ox + cw, feetLine);
                        g.DrawLine(Pens.Red, ox + (int)cx - 5, oy + (int)cy, ox + (int)cx + 5, oy + (int)cy);
                        g.DrawLine(Pens.Red, ox + (int)cx, oy + (int)cy - 5, ox + (int)cx, oy + (int)cy + 5);
                    }
                }
            }
            prev.Save(previewPath, ImageFormat.Png);
        }
        return sb.ToString();
    }
}
"@
[JumpSlamBuild]::Run($SheetPath, $IdlePath, $OutDir, $PreviewPath, $Scale, $CanvasW, $CanvasH, $SourcePoints)

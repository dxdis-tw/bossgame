param(
    [Parameter(Mandatory = $true)][string]$SheetPath,
    [Parameter(Mandatory = $true)][string]$IdlePath,
    [Parameter(Mandatory = $true)][string]$OutDir,
    [Parameter(Mandatory = $true)][string]$PreviewPath,
    [double]$Scale = 0.44,
    [int]$CanvasW = 360,
    [int]$CanvasH = 360,
    [string]$XShift = "",        # "frame:px;frame:px" nudge a frame left/right after alignment
    [string]$SourcePoints = ""   # "frame,x,y;frame,x,y" (frame 1-8, sheet coords) -> printed as canvas coords + Unity offset
)
# 12-13 A: cut Codex's 2x4 escape-move sheet (Boss phase 1, see Boss/PROMPTS.md) into 8 frames.
# Characters are found as connected regions (alpha >= 32), not by grid cells: frame 8's cloak reaches into frame 7's cell.
# Small pieces (a scarf strip) join the nearest character. Scale = area average with premultiplied alpha.
# Alignment (pivot = canvas centre, like every Boss sprite):
#   ground frames 1, 5, 6     : lowest solid row -> Idle feet row; centre of the support (boots/hands on the ground) -> Idle's
#   take-off frames 2, 7      : lowest solid row -> Idle feet row; body centroid x -> Idle's centroid x
#   air frames 3, 4, 8        : body centroid -> Idle's body centroid
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
public class EImg {
    public int W, H; public byte[] P;  // BGRA straight alpha, stride = W*4
    public EImg(int w, int h) { W = w; H = h; P = new byte[w * h * 4]; }
    public int A(int x, int y) { return P[(y * W + x) * 4 + 3]; }
    public static EImg Load(string path) {
        using (var src = new Bitmap(path)) {
            var bmp = src.Clone(new Rectangle(0, 0, src.Width, src.Height), PixelFormat.Format32bppArgb);
            var d = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var img = new EImg(bmp.Width, bmp.Height);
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
public class EFrame { public EImg Img; public int SrcX0, SrcY0; public int OffX, OffY; public double Cx, Cy, BaseX; public int Bottom; }
public static class EscapeBuild {
    // Lowest solid row, centre of the columns that reach it (within tol), alpha-weighted centroid.
    static void Measure(EImg m, int tol, out int bottom, out double baseX, out double cx, out double cy) {
        bottom = -1; var low = new int[m.W];
        for (int x = 0; x < m.W; x++) {
            low[x] = -1;
            for (int y = m.H - 1; y >= 0; y--) if (m.A(x, y) >= 200) { low[x] = y; break; }
            if (low[x] > bottom) bottom = low[x];
        }
        int x0 = -1, x1 = -1;
        for (int x = 0; x < m.W; x++) if (low[x] >= 0 && low[x] >= bottom - tol) { if (x0 < 0) x0 = x; x1 = x; }
        baseX = (x0 + x1) / 2.0;
        double sa = 0, sx = 0, sy = 0;
        for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++) { int a = m.A(x, y); if (a < 32) continue; sa += a; sx += a * x; sy += a * y; }
        cx = sa > 0 ? sx / sa : m.W / 2.0; cy = sa > 0 ? sy / sa : m.H / 2.0;
    }
    static EImg CropScale(EImg s, int[] lab, int keep, Rectangle r, double k) {
        int dw = (int)Math.Ceiling(r.Width * k), dh = (int)Math.Ceiling(r.Height * k);
        var o = new EImg(dw, dh);
        for (int dy = 0; dy < dh; dy++) for (int dx = 0; dx < dw; dx++) {
            double sx0 = r.X + dx / k, sx1 = r.X + (dx + 1) / k, sy0 = r.Y + dy / k, sy1 = r.Y + (dy + 1) / k;
            double accA = 0, accR = 0, accG = 0, accB = 0, wsum = 0;
            for (int sy = (int)Math.Floor(sy0); sy < Math.Ceiling(sy1); sy++) {
                double wy = Math.Min(sy + 1, sy1) - Math.Max(sy, sy0); if (wy <= 0) continue;
                for (int sx = (int)Math.Floor(sx0); sx < Math.Ceiling(sx1); sx++) {
                    double wx = Math.Min(sx + 1, sx1) - Math.Max(sx, sx0); if (wx <= 0) continue;
                    double w = wx * wy; wsum += w;
                    if (sx < 0 || sy < 0 || sx >= s.W || sy >= s.H) continue;
                    int li = sy * s.W + sx; if (lab[li] != keep) continue;  // only this character (faint haze has no label)
                    int i = li * 4; double af = s.P[i + 3] / 255.0;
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
    public static string Run(string sheetPath, string idlePath, string outDir, string previewPath, double k, int cw, int ch, string xshift, string points) {
        var sb = new StringBuilder();
        var sheet = EImg.Load(sheetPath); var idle = EImg.Load(idlePath);
        int W = sheet.W, H = sheet.H;
        // 1. connected regions, alpha >= 32
        var lab = new int[W * H]; int n = 0; var st = new Stack<int>();
        var area = new List<int> { 0 }; var bx0 = new List<int> { 0 }; var by0 = new List<int> { 0 }; var bx1 = new List<int> { 0 }; var by1 = new List<int> { 0 };
        var csx = new List<long> { 0 }; var csy = new List<long> { 0 };
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) {
            int idx = y * W + x; if (lab[idx] != 0 || sheet.P[idx * 4 + 3] < 32) continue;
            n++; int a = 0, x0 = x, x1 = x, y0 = y, y1 = y; long sx = 0, sy = 0; lab[idx] = n; st.Push(idx);
            while (st.Count > 0) {
                int v = st.Pop(), cx = v % W, cy = v / W; a++; sx += cx; sy += cy;
                if (cx < x0) x0 = cx; if (cx > x1) x1 = cx; if (cy < y0) y0 = cy; if (cy > y1) y1 = cy;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) {
                    int nx = cx + dx, ny = cy + dy; if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                    int ni = ny * W + nx; if (lab[ni] != 0 || sheet.P[ni * 4 + 3] < 32) continue;
                    lab[ni] = n; st.Push(ni);
                }
            }
            area.Add(a); bx0.Add(x0); by0.Add(y0); bx1.Add(x1); by1.Add(y1); csx.Add(sx); csy.Add(sy);
        }
        // 2. the 8 biggest regions are the characters; smaller pieces join the character whose box is nearest
        var order = new List<int>(); for (int i = 1; i <= n; i++) order.Add(i);
        order.Sort((a, b) => area[b].CompareTo(area[a]));
        if (order.Count < 8) throw new Exception("found only " + order.Count + " regions");
        var chars = order.GetRange(0, 8);
        var owner = new int[n + 1]; foreach (int c in chars) owner[c] = c;
        for (int i = 8; i < order.Count; i++) {
            int r = order[i]; double px = csx[r] / (double)area[r], py = csy[r] / (double)area[r]; double best = double.MaxValue;
            foreach (int c in chars) {
                double dx = Math.Max(0, Math.Max(bx0[c] - px, px - bx1[c])), dy = Math.Max(0, Math.Max(by0[c] - py, py - by1[c]));
                double d = dx * dx + dy * dy; if (d < best) { best = d; owner[r] = c; }
            }
            int o = owner[r];
            bx0[o] = Math.Min(bx0[o], bx0[r]); by0[o] = Math.Min(by0[o], by0[r]); bx1[o] = Math.Max(bx1[o], bx1[r]); by1[o] = Math.Max(by1[o], by1[r]);
            sb.AppendLine(string.Format("piece area {0} at ({1:F0},{2:F0}) -> character at ({3},{4})", area[r], px, py, csx[o] / area[o], csy[o] / area[o]));
        }
        for (int i = 0; i < lab.Length; i++) if (lab[i] != 0) lab[i] = owner[lab[i]];
        // reading order: top row then bottom row, left to right (row by centroid y)
        chars.Sort((a, b) => {
            int ra = csy[a] / area[a] < H / 2 ? 0 : 1, rb = csy[b] / area[b] < H / 2 ? 0 : 1;
            return ra != rb ? ra.CompareTo(rb) : (csx[a] / area[a]).CompareTo(csx[b] / area[b]);
        });
        // 3. Idle reference (320x200, pivot at its centre)
        int iBottom; double iBase, iCx, iCy; Measure(idle, 6, out iBottom, out iBase, out iCx, out iCy);
        double feetRel = iBottom - idle.H / 2.0, baseRel = iBase - idle.W / 2.0, cxRel = iCx - idle.W / 2.0, cyRel = iCy - idle.H / 2.0;
        sb.AppendLine(string.Format("Idle: feet row {0} (rel {1:F1}), support centre rel {2:F1}, centroid rel ({3:F1},{4:F1})", iBottom, feetRel, baseRel, cxRel, cyRel));
        var shifts = new Dictionary<int, int>();
        if (!string.IsNullOrEmpty(xshift)) foreach (var s in xshift.Split(';')) { var v = s.Split(':'); shifts[int.Parse(v[0])] = int.Parse(v[1]); }
        double ccx = cw / 2.0, ccy = ch / 2.0;
        var frames = new EFrame[8];
        System.IO.Directory.CreateDirectory(outDir);
        var canvases = new EImg[8];
        for (int f = 0; f < 8; f++) {
            int c = chars[f];
            var rect = new Rectangle(bx0[c] - 2, by0[c] - 2, bx1[c] - bx0[c] + 5, by1[c] - by0[c] + 5);
            var fr = new EFrame { Img = CropScale(sheet, lab, c, rect, k), SrcX0 = rect.X, SrcY0 = rect.Y };
            Measure(fr.Img, 6, out fr.Bottom, out fr.BaseX, out fr.Cx, out fr.Cy);
            int num = f + 1;
            if (num == 1 || num == 5 || num == 6) { fr.OffX = (int)Math.Round(ccx + baseRel - fr.BaseX); fr.OffY = (int)Math.Round(ccy + feetRel - fr.Bottom); }
            else if (num == 2 || num == 7) { fr.OffX = (int)Math.Round(ccx + cxRel - fr.Cx); fr.OffY = (int)Math.Round(ccy + feetRel - fr.Bottom); }
            else { fr.OffX = (int)Math.Round(ccx + cxRel - fr.Cx); fr.OffY = (int)Math.Round(ccy + cyRel - fr.Cy); }
            int shift; if (shifts.TryGetValue(num, out shift)) fr.OffX += shift;
            frames[f] = fr;
            var cv = new EImg(cw, ch); int clipped = 0; int ex0 = int.MaxValue, ey0 = int.MaxValue, ex1 = -1, ey1 = -1;
            for (int y = 0; y < fr.Img.H; y++) for (int x = 0; x < fr.Img.W; x++) {
                if (fr.Img.A(x, y) == 0) continue;
                int X = x + fr.OffX, Y = y + fr.OffY;
                if (X < 0 || Y < 0 || X >= cw || Y >= ch) { clipped++; continue; }
                Buffer.BlockCopy(fr.Img.P, (y * fr.Img.W + x) * 4, cv.P, (Y * cw + X) * 4, 4);
                if (X < ex0) ex0 = X; if (X > ex1) ex1 = X; if (Y < ey0) ey0 = Y; if (Y > ey1) ey1 = Y;
            }
            canvases[f] = cv;
            using (var bmp = cv.ToBitmap()) bmp.Save(System.IO.Path.Combine(outDir, "Boss_Escape_0" + num + ".png"), ImageFormat.Png);
            sb.AppendLine(string.Format("frame {0}: sheet box x {1}-{2} y {3}-{4} -> scaled {5}x{6}, offset ({7},{8}); canvas box x {9}-{10} y {11}-{12}; clipped px {13}",
                num, bx0[c], bx1[c], by0[c], by1[c], fr.Img.W, fr.Img.H, fr.OffX, fr.OffY, ex0, ex1, ey0, ey1, clipped));
        }
        if (!string.IsNullOrEmpty(points)) foreach (var p in points.Split(';')) {
            var v = p.Split(','); int f = int.Parse(v[0]) - 1; double sx = double.Parse(v[1]), sy = double.Parse(v[2]);
            var fr = frames[f];
            double X = (sx - fr.SrcX0) * k + fr.OffX, Y = (sy - fr.SrcY0) * k + fr.OffY;
            sb.AppendLine(string.Format("point frame {0} sheet ({1},{2}) -> canvas ({3:F1},{4:F1}) -> Unity offset from centre ({5:F2}, {6:F2})",
                f + 1, sx, sy, X, Y, (X - ccx) / 100.0, (ccy - Y) / 100.0));
        }
        // 4. preview: Idle + 8 frames; second row with the Idle as a ghost. Green = feet row, red cross = pivot.
        int pad = 10, cols = 9;
        using (var prev = new Bitmap(pad + cols * (cw + pad), pad + 2 * (ch + pad)))
        using (var g = Graphics.FromImage(prev)) {
            g.Clear(Color.FromArgb(200, 200, 200));
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            var idleCanvas = new EImg(cw, ch);
            int iox = (int)Math.Round(ccx - idle.W / 2.0), ioy = (int)Math.Round(ccy - idle.H / 2.0);
            for (int y = 0; y < idle.H; y++) for (int x = 0; x < idle.W; x++) {
                int X = x + iox, Y = y + ioy; if (X < 0 || Y < 0 || X >= cw || Y >= ch) continue;
                Buffer.BlockCopy(idle.P, (y * idle.W + x) * 4, idleCanvas.P, (Y * cw + X) * 4, 4);
            }
            using (var idleBmp = idleCanvas.ToBitmap()) {
                var ghost = new ImageAttributes(); ghost.SetColorMatrix(new ColorMatrix { Matrix33 = 0.35f });
                for (int i = 0; i < cols; i++) {
                    int ox = pad + i * (cw + pad);
                    for (int row = 0; row < 2; row++) {
                        int oy = pad + row * (ch + pad);
                        g.FillRectangle(new SolidBrush(Color.FromArgb(225, 225, 225)), ox, oy, cw, ch);
                        if (i == 0) g.DrawImage(idleBmp, ox, oy, cw, ch);
                        else {
                            using (var fb = canvases[i - 1].ToBitmap()) g.DrawImage(fb, ox, oy, cw, ch);
                            if (row == 1) g.DrawImage(idleBmp, new Rectangle(ox, oy, cw, ch), 0, 0, cw, ch, GraphicsUnit.Pixel, ghost);
                        }
                        int feetLine = oy + (int)Math.Round(ccy + feetRel) + 1;
                        g.DrawLine(Pens.Green, ox, feetLine, ox + cw, feetLine);
                        g.DrawLine(Pens.Red, ox + (int)ccx - 5, oy + (int)ccy, ox + (int)ccx + 5, oy + (int)ccy);
                        g.DrawLine(Pens.Red, ox + (int)ccx, oy + (int)ccy - 5, ox + (int)ccx, oy + (int)ccy + 5);
                        g.DrawString(i == 0 ? "Idle" : i.ToString(), SystemFonts.DefaultFont, Brushes.Black, ox + 3, oy + 3);
                    }
                }
            }
            prev.Save(previewPath, ImageFormat.Png);
        }
        return sb.ToString();
    }
}
"@
[EscapeBuild]::Run($SheetPath, $IdlePath, $OutDir, $PreviewPath, $Scale, $CanvasW, $CanvasH, $XShift, $SourcePoints)

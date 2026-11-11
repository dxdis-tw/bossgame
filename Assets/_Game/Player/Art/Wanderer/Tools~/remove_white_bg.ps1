# Remove a flat white background from an AI image (keeps the exact pose).
# 1) Flood fill from the image border through "near white" pixels -> background region (interior light cloth is kept).
# 2) Pixels in the background region and a thin band next to it get "color to alpha" against white,
#    so anti-aliased edges become semi-transparent instead of leaving a white halo.
# Source file is never modified; output goes to OutPath.
# 1b) Enclosed holes (e.g. gap between braid and cloak): components of very white pixels (<= ClearTol) not touching
#     the border are also background when they are at least MinHole pixels (small white highlights are kept).
param([string]$InPath, [string]$OutPath, [int]$FillTol = 40, [int]$ClearTol = 15, [int]$Band = 2, [int]$MinHole = 60)

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class WhiteBgRemover
{
    static int Dist(byte[] px, int i) { return Math.Max(255 - px[i + 2], Math.Max(255 - px[i + 1], 255 - px[i])); }

    public static string Run(string inPath, string outPath, int fillTol, int clearTol, int band, int minHole)
    {
        Bitmap bmp;
        using (var src = new Bitmap(inPath))
        {
            bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp)) g.DrawImage(src, 0, 0, src.Width, src.Height);
        }
        int w = bmp.Width, h = bmp.Height;
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        int stride = data.Stride;
        byte[] px = new byte[stride * h];
        Marshal.Copy(data.Scan0, px, 0, px.Length);

        // 1) flood fill background from border
        int[] d = new int[w * h];
        for (int k = 0; k < d.Length; k++) d[k] = int.MaxValue;   // distance (in pixels) to background region
        var q = new Queue<int>();
        for (int x = 0; x < w; x++) { TrySeed(px, stride, w, x, 0, fillTol, d, q); TrySeed(px, stride, w, x, h - 1, fillTol, d, q); }
        for (int y = 0; y < h; y++) { TrySeed(px, stride, w, 0, y, fillTol, d, q); TrySeed(px, stride, w, w - 1, y, fillTol, d, q); }
        int bgCount = 0;
        while (q.Count > 0)
        {
            int p = q.Dequeue(); bgCount++;
            int x = p % w, y = p / w;
            for (int n = 0; n < 4; n++)
            {
                int nx = x + (n == 0 ? 1 : n == 1 ? -1 : 0), ny = y + (n == 2 ? 1 : n == 3 ? -1 : 0);
                if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                int np = ny * w + nx;
                if (d[np] == 0) continue;
                if (Dist(px, ny * stride + nx * 4) <= fillTol) { d[np] = 0; q.Enqueue(np); }
            }
        }
        // 1b) enclosed white holes
        int holes = 0, holePixels = 0;
        bool[] seen = new bool[w * h];
        for (int start = 0; start < d.Length; start++)
        {
            if (d[start] == 0 || seen[start]) continue;
            int sx = start % w, sy = start / w;
            if (Dist(px, sy * stride + sx * 4) > clearTol) continue;
            var comp = new List<int>();
            var cq = new Queue<int>();
            cq.Enqueue(start); seen[start] = true;
            while (cq.Count > 0)
            {
                int p = cq.Dequeue(); comp.Add(p);
                int x = p % w, y = p / w;
                for (int n = 0; n < 4; n++)
                {
                    int nx = x + (n == 0 ? 1 : n == 1 ? -1 : 0), ny = y + (n == 2 ? 1 : n == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    int np = ny * w + nx;
                    if (seen[np] || d[np] == 0) continue;
                    if (Dist(px, ny * stride + nx * 4) <= fillTol) { seen[np] = true; cq.Enqueue(np); }
                }
            }
            if (comp.Count >= minHole) { holes++; holePixels += comp.Count; foreach (int p in comp) d[p] = 0; }
        }

        // 2) band around background (BFS distance)
        var q2 = new Queue<int>();
        for (int p = 0; p < d.Length; p++) if (d[p] == 0) q2.Enqueue(p);
        while (q2.Count > 0)
        {
            int p = q2.Dequeue();
            if (d[p] >= band) continue;
            int x = p % w, y = p / w;
            for (int n = 0; n < 4; n++)
            {
                int nx = x + (n == 0 ? 1 : n == 1 ? -1 : 0), ny = y + (n == 2 ? 1 : n == 3 ? -1 : 0);
                if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                int np = ny * w + nx;
                if (d[np] > d[p] + 1) { d[np] = d[p] + 1; q2.Enqueue(np); }
            }
        }
        // 3) color to alpha (against white) in background + band
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int p = y * w + x;
                if (d[p] > band) continue;
                int i = y * stride + x * 4;
                int dist = Dist(px, i);
                if (d[p] == 0 && dist <= clearTol) { px[i] = px[i + 1] = px[i + 2] = 0; px[i + 3] = 0; continue; }
                double a = dist / 255.0;
                if (a <= 0) { px[i + 3] = 0; continue; }
                for (int c = 0; c < 3; c++)
                {
                    double v = 255 - (255 - px[i + c]) / a;
                    px[i + c] = (byte)Math.Max(0, Math.Min(255, Math.Round(v)));
                }
                px[i + 3] = (byte)Math.Round(a * 255);
            }
        Marshal.Copy(px, 0, data.Scan0, px.Length);
        bmp.UnlockBits(data);
        bmp.Save(outPath, ImageFormat.Png);
        bmp.Dispose();
        return "background pixels: " + bgCount + " / " + (w * h) + "; enclosed holes removed: " + holes + " (" + holePixels + " px)";
    }

    static void TrySeed(byte[] px, int stride, int w, int x, int y, int tol, int[] d, Queue<int> q)
    {
        int p = y * w + x;
        if (d[p] == 0) return;
        if (Dist(px, y * stride + x * 4) <= tol) { d[p] = 0; q.Enqueue(p); }
    }
}
"@

[WhiteBgRemover]::Run($InPath, $OutPath, $FillTol, $ClearTol, $Band, $MinHole)

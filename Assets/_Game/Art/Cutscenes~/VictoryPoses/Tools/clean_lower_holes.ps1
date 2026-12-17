# On one cropped figure: remove enclosed light, neutral components (leftover white background
# trapped between legs and cloak) but only in the lower part of the figure, so teeth and eye whites stay.
param([string]$InPath, [string]$OutPath, [double]$FromTop = 0.45, [int]$MinLight = 170, [int]$MaxSat = 24, [int]$MinArea = 3)

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Imaging; using System.Runtime.InteropServices;
public static class LowerHoles {
  public static string Run(string inPath, string outPath, double fromTop, int minLight, int maxSat, int minArea) {
    Bitmap bmp; using (var src = new Bitmap(inPath)) { bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb); using (var g = Graphics.FromImage(bmp)) g.DrawImage(src, 0, 0, src.Width, src.Height); }
    int w = bmp.Width, h = bmp.Height;
    var d = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
    int s = d.Stride; byte[] px = new byte[s * h]; Marshal.Copy(d.Scan0, px, 0, px.Length);
    Func<int, bool> light = (i) => { int b = px[i], g = px[i + 1], r = px[i + 2]; int mn = Math.Min(r, Math.Min(g, b)), mx = Math.Max(r, Math.Max(g, b)); return px[i + 3] >= 32 && mn >= minLight && mx - mn <= maxSat; };
    int y0 = (int)(h * fromTop); bool[] seen = new bool[w * h]; int comps = 0, removed = 0; var q = new Queue<int>(); var list = new List<int>();
    for (int y = y0; y < h; y++) for (int x = 0; x < w; x++) {
      int p = y * w + x; if (seen[p] || !light(y * s + x * 4)) continue;
      list.Clear(); q.Enqueue(p); seen[p] = true;
      while (q.Count > 0) { int t = q.Dequeue(); list.Add(t); int tx = t % w, ty = t / w;
        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { int nx = tx + dx, ny = ty + dy; if (nx < 0 || ny < y0 || nx >= w || ny >= h) continue; int np = ny * w + nx; if (seen[np] || !light(ny * s + nx * 4)) continue; seen[np] = true; q.Enqueue(np); } }
      if (list.Count < minArea) continue;
      comps++; foreach (int t in list) { px[(t / w) * s + (t % w) * 4 + 3] = 0; removed++; }
    }
    Marshal.Copy(px, 0, d.Scan0, px.Length); bmp.UnlockBits(d); bmp.Save(outPath, ImageFormat.Png); bmp.Dispose();
    return "holes " + comps + ", px " + removed;
  }
}
"@
[LowerHoles]::Run($InPath, $OutPath, $FromTop, $MinLight, $MaxSat, $MinArea)

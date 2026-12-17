# After white-background removal: starting from transparent pixels, clear connected
# light and neutral (low saturation) pixels, i.e. leftover white background.
# Skin and linen are warm (higher saturation) and are kept.
param([string]$InPath, [string]$OutPath, [int]$MinLight = 170, [int]$MaxSat = 24, [int]$AlphaCut = 16)

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Imaging; using System.Runtime.InteropServices;
public static class SpeckCleaner {
  public static string Run(string inPath, string outPath, int minLight, int maxSat, int alphaCut) {
    Bitmap bmp;
    using (var src = new Bitmap(inPath)) { bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb); using (var g = Graphics.FromImage(bmp)) g.DrawImage(src, 0, 0, src.Width, src.Height); }
    int w = bmp.Width, h = bmp.Height;
    var d = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
    int s = d.Stride; byte[] px = new byte[s * h]; Marshal.Copy(d.Scan0, px, 0, px.Length);
    var q = new Queue<int>(); bool[] done = new bool[w * h];
    // seeds: transparent pixels
    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (px[y * s + x * 4 + 3] < alphaCut) { done[y * w + x] = true; q.Enqueue(y * w + x); }
    int removed = 0;
    while (q.Count > 0) {
      int p = q.Dequeue(); int x = p % w, y = p / w;
      for (int n = 0; n < 8; n++) {
        int dx = n == 0 ? 1 : n == 1 ? -1 : n == 2 ? 0 : n == 3 ? 0 : n == 4 ? 1 : n == 5 ? 1 : n == 6 ? -1 : -1;
        int dy = n == 0 ? 0 : n == 1 ? 0 : n == 2 ? 1 : n == 3 ? -1 : n == 4 ? 1 : n == 5 ? -1 : n == 6 ? 1 : -1;
        int nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
        int np = ny * w + nx; if (done[np]) continue;
        int i = ny * s + nx * 4; int b = px[i], g = px[i + 1], r = px[i + 2];
        int mn = Math.Min(r, Math.Min(g, b)), mx = Math.Max(r, Math.Max(g, b));
        int a = px[i + 3];
        if (mn >= minLight && mx - mn <= maxSat) { done[np] = true; px[i + 3] = 0; removed++; q.Enqueue(np); }
        else if (a < 200) { done[np] = true; q.Enqueue(np); }   // pass through the semi-transparent rim
      }
    }
    Marshal.Copy(px, 0, d.Scan0, px.Length); bmp.UnlockBits(d); bmp.Save(outPath, ImageFormat.Png); bmp.Dispose();
    return "removed " + removed + " light neutral pixels";
  }
}
"@
[SpeckCleaner]::Run($InPath, $OutPath, $MinLight, $MaxSat, $AlphaCut)

# Find the 8 figures on a 4x2 Codex pose sheet (1536x1024) by connected alpha components.
# Writes one cropped PNG per figure (only that figure's pixels) and prints bbox / feet info.
param([string]$SheetPath, [string]$OutDir, [string]$Prefix, [int]$AlphaMin = 32, [int]$MinFigure = 3000, [int]$MinPiece = 12)

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Imaging; using System.Runtime.InteropServices; using System.Text;
public static class FigureFinder {
  public static string Run(string sheet, string outDir, string prefix, int alphaMin, int minFigure, int minPiece) {
    Bitmap bmp;
    using (var src = new Bitmap(sheet)) { bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb); using (var g = Graphics.FromImage(bmp)) g.DrawImage(src, 0, 0, src.Width, src.Height); }
    int w = bmp.Width, h = bmp.Height;
    var d = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
    int s = d.Stride; byte[] px = new byte[s * h]; Marshal.Copy(d.Scan0, px, 0, px.Length); bmp.UnlockBits(d); bmp.Dispose();
    int[] lab = new int[w * h]; for (int k = 0; k < lab.Length; k++) lab[k] = -1;
    var comps = new List<int[]>(); // minx,miny,maxx,maxy,area,sumx,sumy
    var q = new Queue<int>();
    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
      int p = y * w + x; if (lab[p] >= 0 || px[y * s + x * 4 + 3] < alphaMin) continue;
      int id = comps.Count; var c = new int[] { x, y, x, y, 0, 0, 0 }; comps.Add(c);
      lab[p] = id; q.Enqueue(p);
      while (q.Count > 0) {
        int t = q.Dequeue(); int tx = t % w, ty = t / w;
        c[0] = Math.Min(c[0], tx); c[1] = Math.Min(c[1], ty); c[2] = Math.Max(c[2], tx); c[3] = Math.Max(c[3], ty); c[4]++; c[5] += tx; c[6] += ty;
        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) {
          int nx = tx + dx, ny = ty + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
          int np = ny * w + nx; if (lab[np] >= 0 || px[ny * s + nx * 4 + 3] < alphaMin) continue;
          lab[np] = id; q.Enqueue(np);
        }
      }
    }
    var figs = new List<int>(); for (int i = 0; i < comps.Count; i++) if (comps[i][4] >= minFigure) figs.Add(i);
    var owner = new int[comps.Count]; int dropped = 0, merged = 0;
    for (int i = 0; i < comps.Count; i++) {
      if (comps[i][4] >= minFigure) { owner[i] = i; continue; }
      if (comps[i][4] < minPiece) { owner[i] = -1; dropped += comps[i][4]; continue; }
      double best = double.MaxValue; int bi = -1; var c = comps[i]; double cx = (c[0] + c[2]) / 2.0, cy = (c[1] + c[3]) / 2.0;
      foreach (int f in figs) { var F = comps[f]; double dx = Math.Max(0, Math.Max(F[0] - cx, cx - F[2])), dy = Math.Max(0, Math.Max(F[1] - cy, cy - F[3])); double dd = dx * dx + dy * dy; if (dd < best) { best = dd; bi = f; } }
      if (best > 40 * 40) { owner[i] = -1; dropped += c[4]; } else { owner[i] = bi; merged++; }
    }
    var sb = new StringBuilder(); sb.AppendLine("components " + comps.Count + ", figures " + figs.Count + ", merged pieces " + merged + ", dropped px " + dropped);
    foreach (int f in figs) {
      int minx = int.MaxValue, miny = int.MaxValue, maxx = -1, maxy = -1;
      for (int i = 0; i < comps.Count; i++) if (owner[i] == f) { var c = comps[i]; minx = Math.Min(minx, c[0]); miny = Math.Min(miny, c[1]); maxx = Math.Max(maxx, c[2]); maxy = Math.Max(maxy, c[3]); }
      var F = comps[f]; double gx = (double)F[5] / F[4], gy = (double)F[6] / F[4];
      int col = (int)(gx / (w / 4.0)), row = (int)(gy / (h / 2.0)); int cell = row * 4 + col + 1;
      int bw = maxx - minx + 1, bh = maxy - miny + 1;
      var o = new Bitmap(bw, bh, PixelFormat.Format32bppArgb);
      var od = o.LockBits(new Rectangle(0, 0, bw, bh), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); byte[] ob = new byte[od.Stride * bh];
      // feet: opaque pixels in the bottom 5% of the figure
      int footBand = Math.Max(4, bh / 20); long fsum = 0; int fcount = 0;
      for (int y = miny; y <= maxy; y++) for (int x = minx; x <= maxx; x++) {
        int p = y * w + x; if (lab[p] < 0 || owner[lab[p]] != f) continue;
        int si = y * s + x * 4, oi = (y - miny) * od.Stride + (x - minx) * 4;
        ob[oi] = px[si]; ob[oi + 1] = px[si + 1]; ob[oi + 2] = px[si + 2]; ob[oi + 3] = px[si + 3];
        if (y > maxy - footBand && px[si + 3] >= 128) { fsum += x; fcount++; }
      }
      Marshal.Copy(ob, 0, od.Scan0, ob.Length); o.UnlockBits(od);
      string name = prefix + cell.ToString();
      o.Save(System.IO.Path.Combine(outDir, name + ".png"), ImageFormat.Png); o.Dispose();
      double footX = fcount > 0 ? (double)fsum / fcount : (minx + maxx) / 2.0;
      sb.AppendLine(string.Format("{0}: bbox x {1}-{2} y {3}-{4}  w {5} h {6}  feetX {7:0.0} (rel {8:0.0})  area {9}", name, minx, maxx, miny, maxy, bw, bh, footX, footX - minx, F[4]));
    }
    return sb.ToString();
  }
}
"@
New-Item -ItemType Directory -Force $OutDir | Out-Null
[FigureFinder]::Run($SheetPath, $OutDir, $Prefix, $AlphaMin, $MinFigure, $MinPiece)

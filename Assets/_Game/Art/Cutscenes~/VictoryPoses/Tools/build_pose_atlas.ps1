# Pack cropped pose PNGs into one atlas (Cols columns, as many rows as needed).
# Each pose: the centre of its feet goes to the horizontal middle of the cell,
# its lowest opaque row (at least 8 px wide) sits FootMargin px above the bottom of the cell.
# -Names: figure file names without .png, in atlas order. -Scales: per-sheet scale, e.g. "C=1.02,D=0.98" (key = first letter).
param([string]$FigDir, [string]$OutPath, [string]$PreviewPath, [string[]]$Names, [int]$Cols = 4,
  [int]$CellW = 416, [int]$CellH = 496, [int]$FootMargin = 8, [string]$Scales = '')

if (-not $Names) { $Names = @(1..8 | ForEach-Object { "A$_" }) + @(1..8 | ForEach-Object { "B$_" }) }
$scaleKeys = @(); $scaleVals = @()
foreach ($pair in ($Scales -split ',')) { if ($pair -match '^\s*(\w)\s*=\s*([0-9.]+)\s*$') { $scaleKeys += $Matches[1]; $scaleVals += [double]$Matches[2] } }

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.Runtime.InteropServices; using System.Text;
public static class PoseAtlas2 {
  static byte[] Read(Bitmap b, out int stride) {
    var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
    stride = d.Stride; var px = new byte[d.Stride * b.Height]; Marshal.Copy(d.Scan0, px, 0, px.Length); b.UnlockBits(d); return px;
  }
  public static string Run(string figDir, string[] names, int cols, string outPath, string previewPath, int cw, int ch, int footMargin, string[] scaleKeys, double[] scaleVals) {
    var sb = new StringBuilder();
    int rows = (names.Length + cols - 1) / cols;
    var atlas = new Bitmap(cw * cols, ch * rows, PixelFormat.Format32bppArgb);
    using (var g = Graphics.FromImage(atlas)) {
      g.Clear(Color.Transparent);
      g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.CompositingMode = CompositingMode.SourceCopy;
      for (int i = 0; i < names.Length; i++) {
        string name = names[i];
        Bitmap src = new Bitmap(System.IO.Path.Combine(figDir, name + ".png"));
        double sc = 1.0;
        for (int k = 0; k < scaleKeys.Length; k++) if (name.StartsWith(scaleKeys[k])) sc = scaleVals[k];
        int w = src.Width, h = src.Height, stride; var px = Read(src, out stride);
        int bottom = -1; for (int y = h - 1; y >= 0 && bottom < 0; y--) { int cnt = 0; for (int x = 0; x < w; x++) if (px[y * stride + x * 4 + 3] >= 32) cnt++; if (cnt >= 8) bottom = y; }
        int band = Math.Max(4, h / 20); long sum = 0; int n = 0;
        for (int y = Math.Max(0, bottom - band + 1); y <= bottom; y++) for (int x = 0; x < w; x++) if (px[y * stride + x * 4 + 3] >= 128) { sum += x; n++; }
        double footX = n > 0 ? (double)sum / n : w / 2.0;
        int col = i % cols, row = i / cols;
        double dw = w * sc, dh = h * sc;
        double left = col * cw + cw / 2.0 - footX * sc;
        double top = row * ch + ch - footMargin - (bottom + 1) * sc;
        g.DrawImage(src, new RectangleF((float)left, (float)top, (float)dw, (float)dh));
        bool over = left < col * cw || left + dw > (col + 1) * cw || top < row * ch;
        sb.AppendLine(string.Format("{0} -> cell {1}: size {2}x{3} scale {4:0.000} footX {5:0.0}  margins L {6:0} R {7:0} T {8:0}{9}", name, i, w, h, sc, footX,
          left - col * cw, (col + 1) * cw - (left + dw), top - row * ch, over ? "  OVERFLOW" : ""));
        src.Dispose();
      }
    }
    atlas.Save(outPath, ImageFormat.Png);
    var prev = new Bitmap(atlas.Width, atlas.Height, PixelFormat.Format32bppArgb);
    using (var g = Graphics.FromImage(prev)) {
      for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) {
        bool dark = (r + c) % 2 == 0;
        using (var br = new SolidBrush(dark ? Color.FromArgb(40, 44, 60) : Color.FromArgb(205, 200, 190))) g.FillRectangle(br, c * cw, r * ch, cw, ch);
        using (var pen = new Pen(Color.FromArgb(200, 255, 80, 80), 1)) { g.DrawLine(pen, c * cw, r * ch + ch - footMargin, (c + 1) * cw, r * ch + ch - footMargin); g.DrawLine(pen, c * cw + cw / 2, r * ch + ch - 40, c * cw + cw / 2, r * ch + ch); }
      }
      g.DrawImage(atlas, 0, 0, atlas.Width, atlas.Height);
    }
    prev.Save(previewPath, ImageFormat.Png); prev.Dispose(); atlas.Dispose();
    return sb.ToString();
  }
}
"@
[PoseAtlas2]::Run($FigDir, [string[]]$Names, $Cols, $OutPath, $PreviewPath, $CellW, $CellH, $FootMargin, [string[]]$scaleKeys, [double[]]$scaleVals)

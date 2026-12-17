# 清掉圖集裡白底去背留下的亮邊，必要時清掉被圍住的白洞。直接改圖集（先自己備份）。
# 用法：
#   & defringe_cells.ps1 -Atlas VictoryPoses.png -Cells '8,9,10,11,12,13,14,15' -HoleCell 9 -HoleRect '118,40,172,100;240,45,292,100'
#   加 -PreviewDir 資料夾：不改圖集，輸出每格修改前後的對照（深色底、放大）和白洞的範圍
# 做法（每一格各自算）：
#   1. 白洞（只在 -HoleCell 的 -HoleRect 範圍裡；好幾塊用分號隔開，每塊是格內的 x0,y0,x1,y1）：從「很亮、幾乎沒顏色」的像素開始，往「亮而沒顏色」的像素擴散，整塊設成透明。
#      只在指定範圍裡做，不會碰到牙齒、眼白。
#   2. 亮邊：離透明區 -Band 像素以內、而且比附近身體裡面亮的像素，顏色換成附近身體裡面的平均顏色（透明度不變）。
#      比較暗的描邊不動。離身體很遠、很淡的雜點（透明度 < 64、附近沒有身體）直接清掉。
param(
  [Parameter(Mandatory)][string]$Atlas,
  [int]$Cols = 8, [int]$Rows = 5,
  [Parameter(Mandatory)][string]$Cells,
  [int]$Band = 2,
  [int]$HoleCell = -1,
  [string]$HoleRect = '',
  [string]$PreviewDir = ''
)
$code = @'
using System; using System.Drawing; using System.Drawing.Imaging; using System.Runtime.InteropServices; using System.Collections.Generic;
public static class Defringe {
  static double Luma(byte[] p, int i) { return .299*p[i+2] + .587*p[i+1] + .114*p[i]; }
  static double Sat(byte[] p, int i) { int mx = Math.Max(p[i], Math.Max(p[i+1], p[i+2])), mn = Math.Min(p[i], Math.Min(p[i+1], p[i+2])); return mx == 0 ? 0 : (mx - mn) / (double)mx; }
  public static string Run(string atlasPath, int cols, int rows, int[] cells, int band, int holeCell, int[] hole, string previewDir) {
    var bmp = new Bitmap(atlasPath); int W = bmp.Width, H = bmp.Height;
    var bd = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
    var px = new byte[W*H*4]; Marshal.Copy(bd.Scan0, px, 0, px.Length); bmp.UnlockBits(bd); bmp.Dispose();
    var before = (byte[])px.Clone();
    int cw = W/cols, ch = H/rows; var log = new System.Text.StringBuilder();
    foreach (int c in cells) {
      int ox = c%cols*cw, oy = c/cols*ch;
      Func<int,int,int> I = (x, y) => ((oy+y)*W + ox + x)*4;
      int holeCleared = 0;
      if (c == holeCell && hole != null) for (int h = 0; h + 3 < hole.Length; h += 4) {
        int hx0 = hole[h], hy0 = hole[h+1], hx1 = hole[h+2], hy1 = hole[h+3];
        var seen = new bool[cw*ch]; var q = new Queue<int>();
        for (int y = hy0; y <= hy1; y++) for (int x = hx0; x <= hx1; x++) {
          int i = I(x, y); if (px[i+3] > 0 && Luma(px, i) > 200 && Sat(px, i) < .16) { seen[y*cw+x] = true; q.Enqueue(y*cw+x); } }
        while (q.Count > 0) {
          int p = q.Dequeue(), x = p%cw, y = p/cw; int i = I(x, y); px[i+3] = 0; holeCleared++;
          for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) {
            int nx = x+dx, ny = y+dy; if (nx < hx0 || ny < hy0 || nx > hx1 || ny > hy1) continue;
            int np = ny*cw+nx; if (seen[np]) continue; int ni = I(nx, ny);
            if (px[ni+3] > 0 && Luma(px, ni) > 170 && Sat(px, ni) < .22) { seen[np] = true; q.Enqueue(np); } }
        }
      }
      // 離透明區（透明度 < 128）的距離（8 方向），最多算到 8
      var dist = new int[cw*ch]; for (int k = 0; k < dist.Length; k++) dist[k] = 99;
      var dq = new Queue<int>();
      for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++) if (px[I(x, y)+3] < 128) { dist[y*cw+x] = 0; dq.Enqueue(y*cw+x); }
      while (dq.Count > 0) { int p = dq.Dequeue(), x = p%cw, y = p/cw; if (dist[p] >= 8) continue;
        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { int nx = x+dx, ny = y+dy;
          if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) continue; int np = ny*cw+nx; if (dist[np] > dist[p]+1) { dist[np] = dist[p]+1; dq.Enqueue(np); } } }
      int recolored = 0, specks = 0; var src = (byte[])px.Clone(); const int R = 5;
      for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++) {
        int i = I(x, y); if (src[i+3] == 0 || dist[y*cw+x] > band) continue;
        double sr = 0, sg = 0, sb = 0; int n = 0;
        for (int need = band+1; need >= 2 && n < 3; need--) { sr = sg = sb = 0; n = 0;
          for (int yy = Math.Max(0, y-R); yy <= Math.Min(ch-1, y+R); yy++) for (int xx = Math.Max(0, x-R); xx <= Math.Min(cw-1, x+R); xx++) {
            int j = I(xx, yy); if (src[j+3] >= 250 && dist[yy*cw+xx] >= need) { sb += src[j]; sg += src[j+1]; sr += src[j+2]; n++; } } }
        if (n < 3) { if (src[i+3] < 64) { px[i+3] = 0; specks++; } continue; }
        double ar = sr/n, ag = sg/n, ab = sb/n, al = .299*ar + .587*ag + .114*ab;
        if (Luma(src, i) > al + 12) { px[i] = (byte)ab; px[i+1] = (byte)ag; px[i+2] = (byte)ar; recolored++; }
      }
      log.AppendLine(string.Format("cell {0,2}: 白洞清掉 {1}、亮邊換色 {2}、雜點清掉 {3}", c, holeCleared, recolored, specks));
    }
    if (!string.IsNullOrEmpty(previewDir)) {
      foreach (int c in cells) {
        int ox = c%cols*cw, oy = c/cols*ch, s = 2;
        var o = new Bitmap(cw*s*2 + 8, ch*s);
        var a = Cell(before, W, ox, oy, cw, ch); var b = Cell(px, W, ox, oy, cw, ch);
        using (var g = Graphics.FromImage(o)) {
          g.Clear(Color.Gray); g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
          var bg = new SolidBrush(Color.FromArgb(20, 24, 32));
          g.FillRectangle(bg, 0, 0, cw*s, ch*s); g.DrawImage(a, new Rectangle(0, 0, cw*s, ch*s));
          g.FillRectangle(bg, cw*s+8, 0, cw*s, ch*s); g.DrawImage(b, new Rectangle(cw*s+8, 0, cw*s, ch*s));
          if (c == holeCell && hole != null) for (int h = 0; h + 3 < hole.Length; h += 4) g.DrawRectangle(Pens.Lime, hole[h]*s, hole[h+1]*s, (hole[h+2]-hole[h])*s, (hole[h+3]-hole[h+1])*s);
        }
        o.Save(System.IO.Path.Combine(previewDir, "cell" + c + ".png"), ImageFormat.Png);
      }
    } else {
      var outBmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
      var od = outBmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
      Marshal.Copy(px, 0, od.Scan0, px.Length); outBmp.UnlockBits(od); outBmp.Save(atlasPath, ImageFormat.Png); outBmp.Dispose();
    }
    return log.ToString();
  }
  static Bitmap Cell(byte[] px, int W, int ox, int oy, int cw, int ch) {
    var b = new Bitmap(cw, ch, PixelFormat.Format32bppArgb);
    var d = b.LockBits(new Rectangle(0, 0, cw, ch), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
    for (int y = 0; y < ch; y++) Marshal.Copy(px, ((oy+y)*W + ox)*4, d.Scan0 + y*d.Stride, cw*4);
    b.UnlockBits(d); return b;
  }
}
'@
Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing
$cellList = $Cells.Split(',') | ForEach-Object { [int]$_.Trim() }
$rect = $null; if ($HoleRect) { $rect = [int[]]($HoleRect.Split(';,') | Where-Object { $_.Trim() } | ForEach-Object { [int]$_.Trim() }) }
if ($PreviewDir) { New-Item -ItemType Directory -Force $PreviewDir | Out-Null }
[Defringe]::Run((Resolve-Path $Atlas).Path, $Cols, $Rows, [int[]]$cellList, $Band, $HoleCell, $rect, $PreviewDir)

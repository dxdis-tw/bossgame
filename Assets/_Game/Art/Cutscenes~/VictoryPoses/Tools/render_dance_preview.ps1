# Render a preview video of the new victory dance with the same timing math as VictoryCutscene.Sample().
param([string]$Atlas, [string]$FrameDir, [int]$Fps = 30)

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging;
public static class DancePreview {
  const float Beat = 60f / 140f, Duration = 12f;
  const float PopSquash = .09f, PopStretch = .07f, PopDecay = .07f, PopPeriod = .2f, BeatBounce = .35f, TurnTime = .09f, HopTime = .28f, HopHeight = .1f;
  static readonly string[] Names = { "HandsOnHips","Point","Flamingo","CrouchReach","Present","DoubleFlex","KneeSquat","LeanBack","Groove","HandsOnHead","BowLegged","ArmsSpread","DanglingBow","WideSquat","Twist","TaDa" };
  // same table as VictoryCutscene.BuildDance(): key poses 0..15, in-betweens 16..39 (I01..I24)
  static System.Collections.Generic.List<float> B = new System.Collections.Generic.List<float>();
  static System.Collections.Generic.List<int> P = new System.Collections.Generic.List<int>();
  static System.Collections.Generic.List<bool> M = new System.Collections.Generic.List<bool>(), H = new System.Collections.Generic.List<bool>(), T = new System.Collections.Generic.List<bool>();
  static int tw = 1;
  static void Add(float b, int p, bool m, bool h, bool t) { B.Add(b); P.Add(p); M.Add(m); H.Add(h); T.Add(t); }
  static void Hit(float beat, int pose, bool m = false, bool h = false, bool two = false) {
    if (two) { Add(beat - .3f, 15 + tw++, false, false, true); Add(beat - .15f, 15 + tw++, false, false, true); }
    else Add(beat - .25f, 15 + tw++, false, false, true);
    Add(beat, pose, m, h, false);
  }
  static void Build() {
    B.Clear(); P.Clear(); M.Clear(); H.Clear(); T.Clear(); tw = 1;
    Add(0, 0, false, false, false);
    Add(3.7f, 16, false, false, true);
    Add(3.85f, 17, false, false, true);
    Add(4f, 1, false, false, false);
    Add(4.75f, 18, false, false, true);
    Add(5f, 1, true, false, false);
    Add(5.75f, 19, false, false, true);
    Add(6f, 2, false, true, false);
    Add(7.75f, 21, false, false, true);
    Add(8f, 4, false, false, false);
    Add(8.75f, 22, false, false, true);
    Add(9f, 4, true, false, false);
    Add(9.75f, 23, false, false, true);
    Add(10f, 5, false, false, false);
    Add(10.75f, 24, false, false, true);
    Add(11f, 9, false, false, false);
    Add(14f, 7, false, false, false);
    Add(14.75f, 28, false, false, true);
    Add(15f, 7, true, false, false);
    Add(15.75f, 29, false, false, true);
    Add(16f, 8, false, false, false);
    Add(16.75f, 30, false, false, true);
    Add(17f, 8, true, false, false);
    Add(17.75f, 30, true, false, true);
    Add(18f, 8, false, false, false);
    Add(18.75f, 30, false, false, true);
    Add(19f, 8, true, false, false);
    Add(19.75f, 17, false, false, true);
    Add(20f, 1, false, false, false);
    Add(20.75f, 18, false, false, true);
    Add(21f, 1, true, false, false);
    Add(21.75f, 35, false, false, true);
    Add(22f, 2, true, true, false);
    Add(22.75f, 36, false, false, true);
    Add(23f, 15, false, false, false);
    Add(25.25f, 39, false, false, true);
    Add(25.5f, 11, false, true, false);
  }
  static float Spring(float s) { return s < 0 ? 0 : (float)(Math.Exp(-s / PopDecay) * Math.Cos(2 * Math.PI * s / PopPeriod)); }
  public static int Run(string atlasPath, string dir, int fps) {
    Build(); var atlas = new Bitmap(atlasPath); int cols = 8, rws = 5; int cw = atlas.Width / cols, ch = atlas.Height / rws;
    var cells = new Bitmap[cols * rws];
    for (int i = 0; i < cols * rws; i++) { cells[i] = new Bitmap(cw, ch, PixelFormat.Format32bppArgb); using (var g = Graphics.FromImage(cells[i])) g.DrawImage(atlas, new Rectangle(0, 0, cw, ch), new Rectangle(i % cols * cw, i / cols * ch, cw, ch), GraphicsUnit.Pixel); }
    int W = 720, Hh = 720; float feetX = W / 2f, feetY = 650f, standing = 456f, scale = 1f;
    int frames = (int)(Duration * fps);
    var font = new Font("Segoe UI", 14f);
    for (int f = 0; f < frames; f++) {
      float t = f / (float)fps, beats = t / Beat;
      int idx = 0; while (idx + 1 < B.Count && B[idx + 1] <= beats) idx++;
      
      float sincePose = (beats - B[idx]) * Beat, sinceBeat = (beats - (float)Math.Floor(beats)) * Beat;
      float pop = T[idx] ? 0 : Spring(sincePose), bounce = BeatBounce * Spring(sinceBeat);
      float k = T[idx] ? 0 : (Math.Abs(pop) >= Math.Abs(bounce) ? pop : bounce);
      float sx = 1 + PopStretch * k, sy = 1 - PopSquash * k;
      float lift = 0; if (H[idx] && sincePose < HopTime) { float u = sincePose / HopTime; lift = HopHeight * standing * 4 * u * (1 - u); }
      using (var bmp = new Bitmap(W, Hh, PixelFormat.Format24bppRgb))
      using (var g = Graphics.FromImage(bmp)) {
        g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        using (var bg = new LinearGradientBrush(new Rectangle(0, 0, W, Hh), Color.FromArgb(52, 58, 74), Color.FromArgb(26, 28, 36), 90f)) g.FillRectangle(bg, 0, 0, W, Hh);
        using (var fl = new SolidBrush(Color.FromArgb(38, 34, 32))) g.FillRectangle(fl, 0, feetY, W, Hh - feetY);
        var st = g.Save();
        g.TranslateTransform(feetX, feetY - lift);
        g.ScaleTransform(sx * scale * (M[idx] ? -1 : 1), sy * scale);
        g.DrawImage(cells[P[idx]], new RectangleF(-cw / 2f, -(ch - 8), cw, ch));
        g.Restore(st);
        int beatNo = (int)Math.Floor(beats);
        using (var br = new SolidBrush(Color.FromArgb(170, 230, 220, 200)))
          g.DrawString(string.Format("{0:0.00}s  beat {1}  {2}{3}", t, beatNo, (P[idx] < 16 ? Names[P[idx]] : string.Format("tween I{0:00}", P[idx] - 15)), M[idx] ? " (mirror)" : ""), font, br, 12, 10);
        // beat light
        float flash = (float)Math.Max(0, 1 - sinceBeat / .15f);
        using (var bl = new SolidBrush(Color.FromArgb((int)(60 + 195 * flash), 255, 200, 90))) g.FillEllipse(bl, W - 34, 14, 18, 18);
        bmp.Save(System.IO.Path.Combine(dir, string.Format("f{0:000}.png", f)), ImageFormat.Png);
      }
    }
    atlas.Dispose(); foreach (var c in cells) c.Dispose();
    return frames;
  }
}
"@
New-Item -ItemType Directory -Force $FrameDir | Out-Null
Get-ChildItem $FrameDir -Filter 'f*.png' | Remove-Item
[DancePreview]::Run($Atlas, $FrameDir, $Fps)

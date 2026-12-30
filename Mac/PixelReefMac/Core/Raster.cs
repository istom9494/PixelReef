using System;

namespace PixelReef.Core;

// A plain RGBA pixel buffer with the few primitives the art needs. Colours are 0xRRGGBB like the Windows build;
// the WinForms version drew through GDI+ in aliased mode, so everything here is hard-edged too.
public sealed class Pix {
 public readonly int W, H;
 public readonly byte[] Px; // RGBA, 4 bytes per pixel, rows top to bottom
 public Pix(int w, int h) { W = w; H = h; Px = new byte[w * h * 4]; }

 public static int R(int c) => (c >> 16) & 255;
 public static int G(int c) => (c >> 8) & 255;
 public static int B(int c) => c & 255;
 public static int Rgb(int r, int g, int b) => (r << 16) | (g << 8) | b;

 // Lighten (amount>0) or darken (amount<0) towards white or black, as the WinForms Light() did.
 public static int Light(int c, int amount) {
  int k = Math.Abs(amount), target = amount < 0 ? 0 : 255;
  return Rgb((R(c) * (100 - k) + target * k) / 100, (G(c) * (100 - k) + target * k) / 100, (B(c) * (100 - k) + target * k) / 100);
 }

 public void Clear(int argb) {
  byte a = (byte)((argb >> 24) & 255), r = (byte)R(argb), g = (byte)G(argb), b = (byte)B(argb);
  for (int i = 0; i < Px.Length; i += 4) { Px[i] = r; Px[i + 1] = g; Px[i + 2] = b; Px[i + 3] = a; }
 }

 public bool Inside(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;

 public void Set(int x, int y, int rgb, int a = 255) {
  if ((uint)x >= (uint)W || (uint)y >= (uint)H) return;
  int i = (y * W + x) * 4; Px[i] = (byte)R(rgb); Px[i + 1] = (byte)G(rgb); Px[i + 2] = (byte)B(rgb); Px[i + 3] = (byte)a;
 }
 public int GetRgb(int x, int y) { int i = (y * W + x) * 4; return (Px[i] << 16) | (Px[i + 1] << 8) | Px[i + 2]; }
 public int GetAlpha(int x, int y) => Px[(y * W + x) * 4 + 3];

 // Opaque rectangle, the old B().
 public void Rect(int x, int y, int w, int h, int rgb) {
  int x0 = Math.Max(0, x), y0 = Math.Max(0, y), x1 = Math.Min(W, x + w), y1 = Math.Min(H, y + h);
  for (int yy = y0; yy < y1; yy++) { int i = (yy * W + x0) * 4; for (int xx = x0; xx < x1; xx++, i += 4) { Px[i] = (byte)R(rgb); Px[i + 1] = (byte)G(rgb); Px[i + 2] = (byte)B(rgb); Px[i + 3] = 255; } }
 }
 // Rectangle blended with the given alpha, like a semi-transparent SolidBrush.
 public void RectA(int x, int y, int w, int h, int argb) {
  int x0 = Math.Max(0, x), y0 = Math.Max(0, y), x1 = Math.Min(W, x + w), y1 = Math.Min(H, y + h);
  int a = (argb >> 24) & 255; if (a <= 0) return; int r = R(argb), g = G(argb), b = B(argb);
  for (int yy = y0; yy < y1; yy++) for (int xx = x0; xx < x1; xx++) {
   int i = (yy * W + xx) * 4, da = Px[i + 3]; if (da == 0) { Px[i] = (byte)r; Px[i + 1] = (byte)g; Px[i + 2] = (byte)b; Px[i + 3] = (byte)a; continue; }
   int inv = 255 - a; Px[i] = (byte)((r * a + Px[i] * inv) / 255); Px[i + 1] = (byte)((g * a + Px[i + 1] * inv) / 255); Px[i + 2] = (byte)((b * a + Px[i + 2] * inv) / 255); Px[i + 3] = (byte)(a + da * inv / 255);
  }
 }
 // Vertical linear gradient over rows y0..y1 (colours beyond the ends stay at the end colour).
 public void Gradient(int y0, int y1, int from, int to) {
  for (int y = 0; y < H; y++) {
   double t = y1 == y0 ? 1 : Math.Max(0, Math.Min(1, (y - y0) / (double)(y1 - y0)));
   int rgb = Rgb((int)(R(from) + (R(to) - R(from)) * t), (int)(G(from) + (G(to) - G(from)) * t), (int)(B(from) + (B(to) - B(from)) * t));
   int i = y * W * 4; for (int x = 0; x < W; x++, i += 4) { Px[i] = (byte)R(rgb); Px[i + 1] = (byte)G(rgb); Px[i + 2] = (byte)B(rgb); Px[i + 3] = 255; }
  }
 }

 // Even-odd scanline fill on pixel centres; the WinForms art was drawn with GDI+ aliased polygons, which this approximates closely.
 public void Poly(int rgb, params int[] xy) {
  int n = xy.Length / 2; if (n < 3) return;
  int ymin = int.MaxValue, ymax = int.MinValue;
  for (int k = 0; k < n; k++) { ymin = Math.Min(ymin, xy[2 * k + 1]); ymax = Math.Max(ymax, xy[2 * k + 1]); }
  var xs = new double[n];
  for (int y = Math.Max(0, ymin); y <= Math.Min(H - 1, ymax); y++) {
   double cy = y + 0.5; int m = 0;
   for (int k = 0; k < n; k++) {
    int k2 = (k + 1) % n; int ax = xy[2 * k], ay = xy[2 * k + 1], bx = xy[2 * k2], by = xy[2 * k2 + 1];
    if ((ay <= cy && by > cy) || (by <= cy && ay > cy)) xs[m++] = ax + (cy - ay) * (bx - ax) / (double)(by - ay);
   }
   if (m < 2) continue; Array.Sort(xs, 0, m);
   for (int k = 0; k + 1 < m; k += 2) {
    int x0 = (int)Math.Ceiling(xs[k] - 0.5), x1 = (int)Math.Floor(xs[k + 1] - 0.5);
    if (x1 >= x0) Rect(x0, y, x1 - x0 + 1, 1, rgb);
   }
  }
 }

 static bool InEllipse(int x, int y, double ex, double ey, double ew, double eh) {
  double cx = ex + ew / 2, cy = ey + eh / 2, dx = (x + 0.5 - cx) / (ew / 2), dy = (y + 0.5 - cy) / (eh / 2); return dx * dx + dy * dy <= 1.0;
 }
 public void Ellipse(int x, int y, int w, int h, int rgb) {
  for (int yy = Math.Max(0, y); yy <= Math.Min(H - 1, y + h); yy++) for (int xx = Math.Max(0, x); xx <= Math.Min(W - 1, x + w); xx++) if (InEllipse(xx, yy, x, y, w, h)) Set(xx, yy, rgb);
 }
 // One-pixel ring: inside the ellipse but not inside the ellipse shrunk by one on every side.
 public void EllipseOutline(int x, int y, int w, int h, int rgb) {
  for (int yy = Math.Max(0, y); yy <= Math.Min(H - 1, y + h); yy++) for (int xx = Math.Max(0, x); xx <= Math.Min(W - 1, x + w); xx++)
   if (InEllipse(xx, yy, x, y, w, h) && !InEllipse(xx, yy, x + 1, y + 1, w - 2, h - 2)) Set(xx, yy, rgb);
 }
 public void Line(int x1, int y1, int x2, int y2, int rgb) {
  int dx = Math.Abs(x2 - x1), dy = -Math.Abs(y2 - y1), sx = x1 < x2 ? 1 : -1, sy = y1 < y2 ? 1 : -1, err = dx + dy;
  for (; ; ) {
   Set(x1, y1, rgb); if (x1 == x2 && y1 == y2) break; int e2 = 2 * err; if (e2 >= dy) { err += dy; x1 += sx; } if (e2 <= dx) { err += dx; y1 += sy; }
  }
 }

 // Nearest-neighbour copy of a source rectangle into a destination rectangle (GDI+ NearestNeighbor with PixelOffsetMode.Half).
 // The source index tables are cached per size pair, because the wallpaper stretches a 640x400 garden to the
 // whole screen every frame.
 static readonly System.Collections.Generic.Dictionary<long, int[]> maps = new System.Collections.Generic.Dictionary<long, int[]>(16);
 static int[] Map(int dst, int src) {
  long key = ((long)dst << 32) | (uint)src; if (maps.TryGetValue(key, out var m)) return m;
  m = new int[dst]; for (int i = 0; i < dst; i++) m[i] = Math.Min(src - 1, (int)((i + 0.5) * src / dst));
  if (maps.Count > 64) maps.Clear(); maps.Add(key, m); return m;
 }
 public void Blit(Pix src, int dx, int dy, int dw, int dh, int sx, int sy, int sw, int sh, bool flipX = false, bool flipY = false) {
  if (dw <= 0 || dh <= 0 || sw <= 0 || sh <= 0) return;
  int[] mx = Map(dw, sw), my = Map(dh, sh); byte[] sp = src.Px, dp = Px; int sw4 = src.W * 4, dw4 = W * 4;
  int y0 = Math.Max(0, -dy), y1 = Math.Min(dh, H - dy), x0 = Math.Max(0, -dx), x1 = Math.Min(dw, W - dx);
  for (int y = y0; y < y1; y++) {
   int ry = my[y]; if (flipY) ry = sh - 1 - ry; int srow = ((sy + ry) * src.W + sx) * 4, drow = (dy + y) * dw4 + dx * 4;
   if (!flipX) for (int x = x0; x < x1; x++) { int si = srow + mx[x] * 4; if (sp[si + 3] == 0) continue; int di = drow + x * 4; dp[di] = sp[si]; dp[di + 1] = sp[si + 1]; dp[di + 2] = sp[si + 2]; dp[di + 3] = sp[si + 3]; }
   else for (int x = x0; x < x1; x++) { int si = srow + (sw - 1 - mx[x]) * 4; if (sp[si + 3] == 0) continue; int di = drow + x * 4; dp[di] = sp[si]; dp[di + 1] = sp[si + 1]; dp[di + 2] = sp[si + 2]; dp[di + 3] = sp[si + 3]; }
  }
 }
 public void Blit(Pix src, int dx, int dy) => Blit(src, dx, dy, src.W, src.H, 0, 0, src.W, src.H);

 public void FlipX() {
  for (int y = 0; y < H; y++) for (int x = 0; x < W / 2; x++) {
   int a = (y * W + x) * 4, b = (y * W + W - 1 - x) * 4;
   for (int k = 0; k < 4; k++) { byte t = Px[a + k]; Px[a + k] = Px[b + k]; Px[b + k] = t; }
  }
 }
 public void FlipY() {
  for (int y = 0; y < H / 2; y++) for (int x = 0; x < W; x++) {
   int a = (y * W + x) * 4, b = ((H - 1 - y) * W + x) * 4;
   for (int k = 0; k < 4; k++) { byte t = Px[a + k]; Px[a + k] = Px[b + k]; Px[b + k] = t; }
  }
 }
 // Multiply every alpha (the glass slider's ColorMatrix).
 public void ScaleAlpha(double factor) {
  for (int i = 3; i < Px.Length; i += 4) Px[i] = (byte)Math.Max(0, Math.Min(255, (int)(Px[i] * factor)));
 }
 public Pix Clone() { var c = new Pix(W, H); Array.Copy(Px, c.Px, Px.Length); return c; }
}

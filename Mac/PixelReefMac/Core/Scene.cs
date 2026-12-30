using System;

namespace PixelReef.Core;

// Everything that is drawn: the 164x104 scenery, the 640x400 wallpaper garden, the rims, and the per-frame
// composition of both views. Drawing goes through B()/Poly() on a current target, with an optional mirror for rims.
public sealed class Scene {
 readonly Tank tank;
 public readonly Pix scene = new Pix(164, 104), reef = new Pix(164, 104), backing = new Pix(164, 104), frame = new Pix(164, 104), lagoon = new Pix(640, 400);
 public Pix garden; public readonly Pix[] thumbs = new Pix[10];
 int[] anchors = new int[0];
 Pix screen; int screenW, screenH;
 Pix g; bool mirror;

 public Scene(Tank t) { tank = t; }

 // ---- drawing primitives on the current target -----------------------------------------------
 void Target(Pix p) { g = p; mirror = false; }
 void B(int x, int y, int w, int h, int c) { if (mirror) g.Rect(164 - x - w, y, w, h, c); else g.Rect(x, y, w, h, c); }
 void Poly(int color, params int[] xy) {
  if (mirror) { var m = (int[])xy.Clone(); for (int k = 0; k < m.Length; k += 2) m[k] = 164 - m[k]; g.Poly(color, m); } else g.Poly(color, xy);
 }
 void Rock(int x, int y, int w, int h) {
  for (int j = 0; j < h; j++) {
   int d = (int)(w * (.35 + .65 * j / h) + 2 * Math.Sin(j * .31)) / 2 * 2;
   B(x - d - 1, y + j, 2 * d + 3, 2, 0x173454); B(x - d, y + j, d, 1, 0x537d98); B(x, y + j, d + 1, 1, 0x335174); B(x - d, y + j, 3, 1, 0x83aabd);
   if (j < 4) B(x - d, y + j, d * 2, 1, j < 2 ? 0x9bdc72 : 0x47ad77); if (j % 11 == 6) B(x - 3, y + j, d / 2 + 3, 2, 0x27395a);
  }
 }
 void Plant(int x, int h) {
  for (int j = 0; j < h; j++) {
   int p = x + (int)(j * .1 * Math.Sin(j * .17 + x + tank.t * .04)); B(p, 90 - j, 2, 2, 0x166560);
   if (j % 6 == 0) for (int k = 0; k < 6; k++) { int a = p + (j % 12 == 0 ? k : -k); B(a, 90 - j - k, 3, 4, 0x146459); B(a, 89 - j - k, 2, 3, j % 12 == 0 ? 0x3bc581 : 0x83df74); B(a, 89 - j - k, 1, 1, 0xc5f288); }
  }
 }
 public void Scenery() { Build(scene, false); Build(reef, true); Backing(); }
 void Build(Pix img, bool clear) {
  Target(img);
  if (clear) img.Clear(0); else {
   img.Gradient(0, 100, 0x51e4de, 0x123369);
   foreach (int x in new[] { 34, 43, 96, 119, 153 }) for (int y = 6; y < 80; y++) img.RectA(x - y / 3, y, x % 2 == 0 ? 5 : 14, 1, (25 << 24) | 0xd7fff0);
  }
  for (int x = 0; x < 164; x++) {
   int y = 70 + (int)(7 * Math.Sin(x * .08) + 3 * Math.Cos(x * .21)); if (!clear) { B(x, y, 1, 32, 0x15557c); continue; }
   int s = 86 + (int)(2 * Math.Sin(x * .12)); B(x, s, 1, 20, 0xb77965); B(x, s, 1, 7, 0xf4bc7c); B(x, s, 1, 2, 0xffe4a6);
  }
  if (!clear) return; for (int i = 0; i < 143; i++) B(tank.rng.Next(164), tank.rng.Next(89, 98), tank.rng.Next(1, 4), 1, i % 2 == 0 ? 0xffdc95 : 0x985f63);
  if (tank.decor) DrawRocks(tank.landscape);
 }
 void Backing() {
  var b = new Pix(164, 104); b.Blit(scene, 0, 0); b.ScaleAlpha(Math.Max(1 / 255.0, 1 - tank.glass / 100.0)); b.Blit(reef, 0, 0); Array.Copy(b.Px, backing.Px, b.Px.Length);
 }

 // ---- 640x400 wallpaper scenery ----------------------------------------------------------------
 void Bluff(int x, int y, int w, int h, Random r) {
  double sx = w / 80.0, sy = h / 80.0;
  Action<int, int[]> tp = (color, q) => { var m = new int[q.Length]; for (int k = 0; k < q.Length; k += 2) { m[k] = (int)Math.Round(x + q[k] * sx); m[k + 1] = (int)Math.Round(y + q[k + 1] * sy); } g.Poly(color, m); };
  Action<int, int, int, int, int> tb = (a, b, rw, rh, c) => g.Rect((int)Math.Round(x + a * sx), (int)Math.Round(y + b * sy), Math.Max(1, (int)Math.Round(rw * sx)), Math.Max(1, (int)Math.Round(rh * sy)), c);
  tp(0x182d46, new[] { -41, 0, -37, -27, -29, -35, -28, -57, -15, -76, 5, -81, 21, -73, 24, -57, 32, -49, 42, -8, 39, 0 });
  tp(0x395971, new[] { -38, -3, -33, -25, -23, -36, -24, -56, -13, -74, 5, -78, 18, -70, 28, -45, 38, -5 });
  tp(0x62899a, new[] { -35, -8, -22, -42, -23, -56, -11, -73, 3, -76, -5, -48, -1, -31, -16, -27 });
  tp(0x263e59, new[] { 1, -4, 10, -41, 5, -73, 18, -68, 21, -53, 28, -42, 38, -5 });
  tp(0x88aab0, new[] { -21, -50, -12, -71, 3, -76, -6, -67, -12, -51 });
  tp(0x1c344c, new[] { -32, -19, -13, -29, 8, -31, 18, -36, 7, -27, -11, -25 });
  for (int j = 0; j < 22; j++) { int a = r.Next(-18, 19), b = r.Next(-58, -6); tb(a, b, r.Next(1, 6), r.Next(1, 3), a < 0 ? 0x81a2a6 : 0x243c57); }
  for (int j = -16; j <= 16; j++) { int top = -80 + Math.Abs(j - 3) / 3 + r.Next(3); tb(j, top, 1, r.Next(4, 10), 0x267160); tb(j, top, 1, r.Next(2, 5), 0x69b766); if (j % 3 == 0) tb(j, top, 2, 1, 0xc5df81); }
 }
 void SetPiece(int id) {
  var r = new Random(1087 + id); int[] bases = null;
  Action<int, int, int, int, int> oval = (cx, cy, rx, ry, color) => { for (int j = -ry; j <= ry; j++) { int h = (int)(rx * Math.Sqrt(1 - j * j / (double)(ry * ry))); B(cx - h, cy + j, 2 * h + 1, 1, color); } };
  Action<int, int, int, int, int, int> branch = (x, y, X, Y, width, color) => {
   int n = Math.Max(Math.Abs(X - x), Math.Abs(Y - y));
   for (int j = 0; j <= n; j++) { double f = j / (double)n; int px = x + (int)((X - x) * f), py = y + (int)((Y - y) * f), k = Math.Max(1, (int)(width * (1 - .79 * f))); B(px - k, py - k, k * 2 + 1, k * 2 + 1, color); B(px - k, py - k, k + 1, 2, Pix.Light(color, 33)); }
  };
  switch (id) {
   case 1:
    bases = new[] { 54, 122, 184, 465, 555 }; Bluff(106, 371, 145, 192, r); Bluff(176, 368, 86, 129, r); Bluff(539, 371, 116, 141, r); Bluff(465, 372, 89, 75, r);
    for (int j = 0; j < 20; j++) { int x = 114 + j; B(x, 233 + r.Next(8), 1, 119, j % 5 == 0 ? 0xc5fdfa : j % 3 == 0 ? 0x69d6e3 : 0x338da8); } for (int j = 0; j < 24; j++) oval(123 + r.Next(-24, 25), 348 + r.Next(-6, 4), r.Next(2, 7), 2, 0xc2f8ee); break;
   case 2:
    bases = new[] { 54, 123, 187, 462, 543 };
    for (int j = 0; j < 23; j++) {
     int x = bases[j % 5] + r.Next(-27, 27), y = 366, h = r.Next(43, 146), k = r.Next(9, 23), m = x + r.Next(-31, 32); if (j > 14) h /= 2;
     Poly(0x352c61, x - k, y, m - k, y - h + 26, m, y - h, m + k, y - h + 20, x + k, y); Poly(0x7844b2, x - k + 2, y, m - k + 2, y - h + 26, m, y - h + 3, x, y); Poly(0xba8fee, m, y - h + 3, m + k - 2, y - h + 21, x + 1, y); Poly(0xe3d2ff, m, y - h + 3, m - k + 2, y - h + 26, m, y - h + 32, m + k - 2, y - h + 21); branch(m - k + 3, y - h + 28, x - k + 4, y - 12, 1, 0xc8bbff);
    } break;
   case 3:
    bases = new[] { 88, 194, 460, 553 };
    foreach (int x in new[] { 85, 460 }) {
     int y = x == 85 ? 298 : 321; for (int j = 0; j < 2; j++) for (int k = 368; k > y; k -= 11) { int u = x + j * 97 + r.Next(-2, 3); B(u - 17, k - 11, 34, 12, 0x563b44); B(u - 16, k - 10, 29, 9, 0xba7353); B(u - 15, k - 10, 18, 2, 0xfbb586); B(u + 5, k - 10, 6, 9, 0x8a5245); }
     for (int j = 0; j < 19; j++) { double z = j * Math.PI / 18; int u = x + 48 + (int)(48 * Math.Cos(z)), v = y - (int)(48 * Math.Sin(z)); B(u - 12, v - 13, 25, 26, 0x563640); B(u - 11, v - 12, 22, 22, 0xb36348); B(u - 10, v - 12, 17, 4, 0xf4a776); B(u - 10, v - 14, r.Next(7, 20), 4, 0x739352); }
    } break;
   case 4:
    bases = new[] { 42, 119, 166, 214, 282, 506 }; branch(92, 358, 268, 264, 25, 0x563942); branch(236, 283, 405, 220, 12, 0x784732); branch(194, 307, 160, 194, 13, 0x694137); branch(166, 221, 98, 201, 6, 0x855738); branch(159, 195, 179, 156, 4, 0x80503a); branch(322, 253, 358, 183, 6, 0x80503a); branch(320, 251, 400, 266, 5, 0x774536);
    branch(130, 328, 42, 319, 12, 0x593431); branch(42, 319, 28, 361, 8, 0x583537); branch(163, 316, 215, 326, 11, 0x633d31); branch(215, 326, 238, 364, 8, 0x633d31); branch(238, 282, 281, 320, 8, 0x644033); branch(281, 320, 302, 363, 6, 0x61392c); foreach (int x in new[] { 22, 64, 198, 248, 302 }) branch(130, 330, x, 368, 15, 0x633d31);
    for (int j = 0; j < 69; j++) { int u = r.Next(102, 287); oval(u, 392 - u / 2 - r.Next(8, 18), r.Next(3, 10), r.Next(2, 5), j % 2 == 0 ? 0x428353 : 0x76ad58); } foreach (int u in new[] { 42, 214, 282 }) Bluff(u, 359, 32, 38, r); Bluff(512, 373, 98, 65, r); break;
   case 5:
    bases = new[] { 65, 134, 220, 424, 516, 589 };
    foreach (int x in bases) { int col = x % 3 == 0 ? 0xa14486 : x % 2 == 0 ? 0xd15250 : 0xe99032; for (int j = 0; j < 9; j++) { int u = x + r.Next(-34, 34), v = 330 - r.Next(14, 75); branch(x, 364, u, v, 7, col); for (int k = -1; k <= 1; k++) { int xx = u + k * r.Next(5, 19), yy = v - r.Next(13, 44); branch(u, v, xx, yy, 4, col); oval(xx, yy, 3, 4, 0xffcf99); } } } break;
   case 6:
    bases = new[] { 86, 156, 230, 308, 489 }; branch(178, 344, 195, 169, 5, 0x604237); branch(116, 209, 253, 222, 4, 0x925633); Poly(0xe2bd87, 125, 211, 184, 217, 174, 294, 154, 271, 147, 280, 138, 256, 111, 260); Poly(0xffdfa6, 200, 222, 248, 226, 278, 289, 235, 275, 222, 286, 194, 269);
    Poly(0x422d39, 49, 278, 331, 311, 271, 370, 105, 371); for (int j = 0; j < 7; j++) { int x = 57 + j * 9, y = 282 + j * 11; Poly(j % 2 == 0 ? 0xa15b3e : 0x774334, x, y, 323 - j * 9, y + 30, 315 - j * 9, y + 39, x + 7, y + 9); } for (int j = 0; j < 6; j++) { oval(115 + j * 29, 311 + j * 3, 9, 9, 0xe8b353); oval(115 + j * 29, 311 + j * 3, 6, 6, 0x263248); }
    B(445, 322, 73, 39, 0x753e2a); B(442, 324, 79, 5, 0xfbd06c); foreach (int x in new[] { 454, 480, 500 }) B(x, 322, 5, 39, 0xc18a3c); for (int j = 0; j < 33; j++) oval(r.Next(446, 520), r.Next(312, 323), 4, 2, 0xffdc70); break;
   case 7:
    bases = new[] { 62, 153, 243, 427, 552 };
    foreach (int x in bases) { int y = r.Next(203, 311); branch(x, 362, x - 12, y, 4, 0x39765b); oval(x - 12, y, 46, 10, 0x24674a); oval(x - 15, y - 4, 40, 7, 0x79b45a); for (int j = -4; j <= 4; j++) { int u = x - 12 + j * 8, v = y - 47 + Math.Abs(j) * 7; Poly(0xca497d, x - 24, y - 6, u, v, u + 8, v + 9, x - 5, y - 5); branch(x - 12, y - 7, u, v + 2, 4, 0xff9eb4); } oval(x - 12, y - 9, 10, 4, 0xffdb67); } break;
   case 8:
    bases = new[] { 71, 146, 211, 437, 520, 583 };
    foreach (int x in bases) { int y = r.Next(231, 313), k = r.Next(24, 46); Poly(0x6960a2, x - 11, 365, x - 4, y, x + 5, y, x + 14, 366); branch(x - 4, 355, x, y, 3, 0x94dbec); oval(x, y, k, 13, 0x42dadf); for (int j = 0; j < k; j++) { int h = (int)Math.Sqrt(k * k - j * j); B(x - h, y - j, 2 * h, 1, j < 5 ? 0x97fffa : j < 17 ? 0x347ebb : 0x47529b); } for (int j = 0; j < 16; j++) oval(x + r.Next(-k / 2, k / 2), y - r.Next(6, k * 3 / 4), 2, 1, 0xa3fbff); } break;
   case 9:
    bases = new[] { 83, 203, 453, 547 };
    foreach (int x in new[] { 83, 453 }) {
     int y = x == 83 ? 196 : 249, k = x == 83 ? 120 : 94;
     foreach (int u in new[] { x, x + k }) { B(u - 10, y, 20, 365 - y, 0x762e34); B(u - 8, y, 10, 365 - y, 0xd65332); B(u - 8, y, 2, 365 - y, 0xffb05c); B(u - 14, 329, 28, 34, 0x34414d); }
     B(x - 21, y + 29, k + 42, 10, 0xd05b32); B(x - 32, y, 64 + k, 14, 0xa5402a);
     for (int j = -43; j <= k + 43; j++) { int h = Math.Max(0, Math.Abs(j - k / 2) - k / 2) / 3; B(x + j, y - 8 - h, 1, 11, 0x26233d); B(x + j, y - 9 - h, 1, 2, 0x807489); }
     foreach (int u in new[] { x + 22, x + k - 22 }) { B(u, y + 37, 2, 18, 0x583831); oval(u, y + 61, 9, 14, 0xd1472f); oval(u, y + 61, 5, 12, 0xffbd48); B(u - 5, y + 74, 11, 3, 0x422839); }
    } break;
  }
  // Root every cluster below the sand crest, breaking up the contact line.
  anchors = bases; foreach (int x in bases) for (int j = 0; j < 6; j++) { int u = x + r.Next(-34, 35), k = r.Next(9, 27); Bluff(u, 365, k, r.Next(17, 38), r); }
 }
 // The sand follows the actual contact points of the scene.
 void Ground(int id) {
  var r = new Random(900 + id); var crest = new int[640];
  for (int x = 0; x < 640; x++) {
   double ridge = 0; foreach (int center in anchors) { double dist = (x - center) / 45.0; ridge = Math.Max(ridge, Math.Exp(-dist * dist)); }
   int y = crest[x] = 350 + (int)(5 * Math.Sin(.025 * x) + 2 * Math.Cos(.069 * x) - ridge * 8) + r.Next(3);
   bool cool = id == 2 || id == 8;
   B(x, y, 1, 70, cool ? 0x463f57 : 0x74505a); B(x, y, 1, 35 + r.Next(7), cool ? 0x695970 : 0xa87362);
   B(x, y, 1, 19 + r.Next(6), cool ? 0x93879b : 0xd29871); B(x, y, 1, 8 + r.Next(4), cool ? 0xb7acc2 : 0xedb981);
   B(x, y, 1, 2, cool ? 0xe0d1da : 0xffdeaa);
   if (ridge > .32) { B(x, y, 1, 3 + r.Next(4), cool ? 0x686076 : 0xa97859); if (r.Next(4) == 0) B(x, y - 1, 2, 2, cool ? 0xaa9db9 : 0xe3b476); }
  }
  for (int j = 0; j < 930; j++) { int x = r.Next(640), y = r.Next(crest[x] + 3, 400); B(x, y, r.Next(1, 4), 1, j % 3 == 0 ? 0xf3c38e : 0x855d5a); }
  foreach (int center in anchors) for (int j = 0; j < 28; j++) {
   int x = Math.Max(6, Math.Min(633, center + r.Next(-46, 47))), y = crest[x] + r.Next(2, 22), k = r.Next(2, 9);
   B(x - k, y, k * 2 + 4, 2, 0x795854); B(x - k, y - k / 2, k * 2, k / 2 + 1, 0x425362); B(x - k + 1, y - k / 2 - 1, k, 2, 0x92a4a0);
   if (j % 5 == 0) { int h = r.Next(7, 18); if (!tank.plants) continue; Poly(0x196254, x - 3, y, x - 9, y - h, x, y - 4, x + 5, y - h - 3, x + 3, y); B(x - 1, y - 7, 1, 6, 0x8eca67); }
  }
 }
 void Bed(int id) { SetPiece(id); Ground(id); }
 void GalleryBed(int id) {
  var outer = g; var om = mirror;
  if (thumbs[id] == null) {
   var img = new Pix(640, 400); Target(img); img.Clear(0); Bed(id);
   thumbs[id] = new Pix(164, 104); thumbs[id].Blit(img, 0, 0, 164, 104, 0, 0, 640, 400);
  }
  g = outer; mirror = om; outer.Blit(thumbs[id], 0, 0);
 }
 void Coast() {
  var r = new Random(378); garden = new Pix(640, 400);
  Target(garden); garden.Clear(0);
  if (!tank.decor) { anchors = new int[0]; Ground(0); return; }
  if (tank.landscape != 0) { Bed(tank.landscape); return; }
  Bluff(93, 360, 105, 116, r); Bluff(157, 360, 84, 88, r); Bluff(521, 360, 89, 64, r); Bluff(583, 360, 80, 91, r);
  for (int j = 0; j < 59; j++) { int hw = 15 + (int)(19 * Math.Sqrt(1 - Math.Pow(j / 59.0, 2))); B(129 - hw, 355 - j, hw * 2, 1, 0x132439); B(133 - hw, 355 - j, hw * 2 - 7, 1, 0x0b1d30); }
  Bluff(114, 302, 75, 46, r); Bluff(83, 364, 56, 82, r); Bluff(169, 364, 49, 68, r); Bluff(198, 362, 61, 35, r); Bluff(472, 360, 58, 38, r);
  for (int x = 0; x < 640; x++) { int y = 351 + (int)(6 * Math.Sin(.025 * x) + 3 * Math.Cos(.046 * x)) + r.Next(3); B(x, y, 1, 65, 0x725464); B(x, y, 1, 32 + r.Next(7), 0xa76e62); B(x, y, 1, 17 + r.Next(8), 0xd7996e); B(x, y, 1, 7 + r.Next(5), 0xedbd80); B(x, y, 1, 2, 0xffe5ab); }
  for (int j = 0; j < 900; j++) { int x = r.Next(640), y = r.Next(361, 400); B(x, y, r.Next(1, 5), 1, j % 3 == 0 ? 0xf2be88 : 0x945d59); }
  for (int j = 0; j < 45; j++) { int x = r.Next(640), y = r.Next(357, 390), k = r.Next(3, 10); B(x - k, y, 2 * k, 2, 0x714f57); B(x - k + 1, y - k / 2, 2 * k - 2, k / 2 + 1, 0x526579); B(x - k + 2, y - k / 2 - 1, k, 2, 0x9daab1); }
 }
 void Reed(int x, int y, int height, int seed) {
  for (int n = -3; n <= 3; n++) {
   int h = height * (13 - Math.Abs(n) * 2) / 13; double sway = Math.Sin(tank.t * .041 + seed + n * .39);
   for (int j = 0; j < h; j++) {
    double u = j / (double)h; int a = x + n * 2 + (int)(u * (n * 8 + sway * 9 + 5 * Math.Sin(u * 6 + seed + tank.t * .027)));
    int w = 1 + (int)((3 + seed % 3) * Math.Sin(Math.PI * u));
    B(a - w, y - j, w * 2 + 1, 1, n % 2 == 0 ? 0x14595a : 0x246e60); B(a - w + 1, y - j, w, 1, n % 2 == 0 ? 0x24a078 : 0x65bb69); B(a - w, y - j, 1, 1, 0xb9e678);
   }
  }
 }
 public static readonly int[][] Springs = { new[] { 46, 84, 133 }, new[] { 26, 59, 143 }, new[] { 41, 78, 122 }, new[] { 55, 99, 129 }, new[] { 19, 70, 118 }, new[] { 32, 86, 140 }, new[] { 63, 101, 137 }, new[] { 22, 76, 124 }, new[] { 35, 93, 114 }, new[] { 51, 81, 144 } };
 public static readonly int[][] Beds = { new[] { 13, 43, 21, 29, 71, 19, 112, 21, 141, 48, 151, 32 }, new[] { 10, 22, 39, 16, 97, 32, 149, 24 }, new[] { 19, 32, 69, 14, 91, 17, 149, 42 }, new[] { 14, 44, 30, 21, 82, 17, 146, 37 }, new[] { 12, 31, 28, 19, 93, 14, 134, 38, 151, 49 }, new[] { 11, 17, 65, 13, 115, 20, 150, 15 }, new[] { 16, 52, 30, 29, 95, 22, 124, 15, 152, 41 }, new[] { 15, 31, 53, 18, 72, 28, 110, 14, 148, 33 }, new[] { 11, 51, 23, 43, 53, 25, 125, 29, 146, 53 }, new[] { 10, 24, 46, 12, 89, 21, 137, 16, 153, 30 } };
 void Flora(int id, bool big) { var bed = Beds[id]; for (int k = 0; k < bed.Length; k += 2) { int x = bed[k], h = bed[k + 1]; if (big) Reed(x * 640 / 164, 355, h * 3, k + id); else Plant(x, h); } }
 void Twig(int x, int y, int xx, int yy, int w, int dark, int light) { int n = Math.Max(1, Math.Max(Math.Abs(xx - x), Math.Abs(yy - y))); for (int j = 0; j <= n; j++) { int a = x + (xx - x) * j / n, b = y + (yy - y) * j / n, h = Math.Max(1, w - (w - 1) * j / n); B(a - h, b - h, 2 * h + 1, 2 * h + 1, dark); B(a - h, b - h, h, 1, light); } }
 void Fan(int x, int y, int len, int depth, int dx, int dark, int light) { int a = x + dx, b = y - len; Twig(x, y, a, b, depth, dark, light); if (depth > 1) { Fan(a, b, len * 2 / 3, depth - 1, -len / 2, dark, light); Fan(a, b, len * 2 / 3, depth - 1, len / 2, dark, light); } else B(a - 1, b - 2, 3, 3, light); }
 void NewArt(int id) {
  if (id == 4) {
   Poly(0x492b30, 11, 89, 26, 77, 48, 73, 69, 58, 102, 53, 74, 65, 56, 81, 69, 89);
   Twig(27, 82, 85, 59, 5, 0x784331, 0xe6a16a); Twig(60, 68, 47, 37, 3, 0x77412d, 0xd99454); Twig(51, 46, 31, 41, 2, 0x693929, 0xd99860); Twig(79, 61, 118, 37, 3, 0x794530, 0xe3ab75); Twig(98, 49, 123, 52, 2, 0x683726, 0xc98a50); Twig(28, 84, 16, 63, 2, 0x663929, 0xe0a465);
   for (int j = 0; j < 11; j++) { int x = 29 + 3 * j, y = 77 - j; B(x, y, 5, 3, 0x39753d); B(x, y, 3, 1, 0xb2dc62); }
  } else if (id == 5) { Fan(41, 87, 20, 4, -4, 0xce435a, 0xffad83); Fan(127, 88, 17, 4, 3, 0x964bb6, 0xffa0df); Fan(66, 88, 12, 3, 2, 0xed892e, 0xffeb8e); Fan(103, 89, 10, 3, -3, 0xb43564, 0xff8ba7); }
  else if (id == 6) {
   B(52, 32, 3, 47, 0x643c33); B(54, 34, 19, 3, 0xf58645); B(54, 37, 11, 2, 0xffbc68); Poly(0xebd9a0, 50, 41, 50, 65, 28, 65); Poly(0xfff3cb, 57, 42, 80, 64, 57, 64); Poly(0x47273a, 17, 66, 90, 70, 75, 89, 31, 88); Poly(0x935237, 22, 69, 85, 72, 75, 85, 32, 84); for (int j = 0; j < 5; j++) { B(34 + j * 9, 74, 6, 6, 0xeeb650); B(35 + j * 9, 75, 4, 4, 0x26344c); } B(114, 80, 19, 9, 0x9d5031); B(113, 80, 21, 2, 0xffc44f); B(121, 80, 4, 5, 0xffe365); Twig(115, 79, 111, 71, 2, 0x693320, 0xffbd55);
  } else if (id == 7) {
   foreach (int x in new[] { 33, 60, 101, 136 }) { int h = 23 + x % 27; Twig(x, 89, x - 4, 89 - h, 3, 0x20605a, 0x70cf7a); B(x - 17, 87 - h, 29, 4, 0x298858); B(x - 13, 85 - h, 21, 3, 0xa1de70); for (int j = -2; j <= 2; j++) { int y = 78 - h + Math.Abs(j) * 2; B(x - 6 + j * 4, y, 5, 86 - h - y, 0xe65996); B(x - 5 + j * 4, y - 1, 3, 4, 0xffc4d9); } B(x - 7, 83 - h, 7, 3, 0xffdf61); }
  } else if (id == 8) {
   foreach (int x in new[] { 34, 67, 112, 137 }) { int y = 47 + x % 29; B(x - 4, y, 8, 89 - y, 0x563b77); B(x - 3, y, 3, 88 - y, 0xab9dff); for (int j = 0; j < 10; j++) { int w = 5 + j; B(x - w, y - 10 + j, w * 2, 2, 0x3956a1); B(x - w, y - 10 + j, w, 1, 0x568bea); } B(x - 15, y, 30, 3, 0x87ffff); B(x - 10, y + 3, 20, 2, 0x2883bd); B(x - 5, y - 8, 4, 2, 0xe6ffff); B(x + 5, y - 5, 3, 2, 0x83ddff); B(x - 12, y - 17, 1, 5, 0x99ffff); B(x - 14, y - 15, 5, 1, 0x99ffff); }
  } else {
   foreach (int x in new[] { 27, 112 }) { B(x, 48, 6, 41, 0x9b3926); B(x + 23, 48, 6, 41, 0x9b3926); B(x - 4, 55, 37, 4, 0xeb7039); B(x - 7, 46, 43, 5, 0xdc532d); B(x - 10, 43, 49, 4, 0x242539); B(x - 10, 40, 6, 4, 0x242539); B(x + 33, 40, 6, 4, 0x242539); B(x + 12, 49, 5, 9, 0xfbc05d); for (int j = 0; j < 2; j++) { int p = x + 8 + 12 * j; B(p, 59, 1, 6, 0x6c3f3a); B(p - 2, 64, 5, 7, 0xf86538); B(p - 1, 65, 3, 5, 0xffdf71); } }
   Fan(76, 89, 13, 3, 1, 0x9e3a63, 0xffb3bd);
  }
 }
 void RockArt(int id) {
  if (id >= 4) { NewArt(id); return; }
  if (id == 1) {
   foreach (int[] p in new[] { new[] { 32, 46, 16 }, new[] { 50, 62, 21 }, new[] { 72, 32, 13 }, new[] { 124, 37, 16 }, new[] { 138, 52, 12 } }) {
    int x = p[0], h = p[1], w = p[2];
    Poly(0x184556, x - w, 89, x - 5, 94 - h, x, 89 - h, x + 6, 97 - h, x + w, 89); Poly(0x428682, x - w + 2, 88, x, 91 - h, x - 2, 78, x + 4, 88);
    for (int j = 0; j < 4; j++) { int y = 98 - h + j * 7; B(x - 6 - j, y, 10 + j, 3, 0x19544a); B(x - 6 - j, y, 9 + j, 1, 0x9edc75); B(x - 3, y - 2, 5, 2, 0x5da955); }
   }
   B(55, 48, 3, 40, 0x55c3e7); B(55, 50, 1, 34, 0xd4ffff); B(52, 86, 11, 2, 0xbbfff9);
  } else if (id == 2) {
   foreach (int[] p in new[] { new[] { 35, 36, 12 }, new[] { 50, 54, 10 }, new[] { 63, 26, 9 }, new[] { 116, 28, 12 }, new[] { 132, 42, 10 } }) {
    int x = p[0], h = p[1], w = p[2];
    Poly(0x37285c, x - w, 89, x - w + 2, 99 - h, x, 89 - h, x + w, 100 - h, x + w - 3, 89); Poly(0x8951bf, x - w + 3, 100 - h, x, 91 - h, x + 1, 86, x - w + 3, 88); Poly(0xbe8dff, x, 91 - h, x + w - 2, 101 - h, x + 1, 85); B(x - w + 4, 102 - h, 2, h / 3, 0xf6dcff); B(x, 93 - h, 1, 6, 0xffffff); B(x - 2, 95 - h, 5, 1, 0xffffff);
   }
  } else foreach (int x in new[] { 38, 110 }) {
   int y = x == 38 ? 49 : 62; for (int j = 0; j < 2; j++) { int a = x + j * 24; B(a - 2, y, 14, 90 - y, 0x713c40); for (int k = y; k < 87; k += 6) { B(a, k, 10, 5, 0xc16a48); B(a, k, 3, 5, 0xe99860); B(a, k, 10, 1, 0xffc887); } B(a - 4, 85, 18, 5, 0x944941); }
   B(x - 5, y - 5, 44, 8, 0x743839); B(x - 4, y - 5, 42, 5, 0xd0774a); B(x - 3, y - 6, 38, 2, 0xffc270); for (int j = 0; j < 5; j++) { B(x - 2 + j * 8, y - 8, 6, 3, 0x9c5141); B(x - 1 + j * 8, y - 8, 4, 1, 0xffb570); } B(x + 9, y + 3, 4, 5, 0x743839); B(x + 21, y + 3, 4, 5, 0x743839); B(x + 13, y + 3, 8, 2, 0x743839);
  }
 }
 // The 164x104 preview used by the look gallery cards.
 public Pix GalleryCard(bool rocks, int id) {
  var img = new Pix(164, 104); var save = g; var sm = mirror; Target(img);
  img.Clear(unchecked((int)0xFF265B77)); B(0, 88, 164, 16, 0xf7bd77); DrawRocks(rocks ? id : tank.landscape); Flora(rocks ? id : tank.landscape, false); DrawRim(rocks ? tank.rim : id);
  g = save; mirror = sm; return img;
 }
 public void ResetGarden() { garden = null; }
 public void RefreshBacking() { Backing(); }
 public void InvalidateScenery() { Scenery(); garden = null; Array.Clear(thumbs, 0, thumbs.Length); }
 void DrawRocks(int id) { if (id != 0) { GalleryBed(id); return; } Rock(43, 40, 18, 48); Rock(60, 60, 14, 29); Rock(29, 65, 13, 25); Rock(126, 72, 15, 18); for (int i = 0; i < 13; i++) { int d = (int)Math.Sqrt(144 - i * i); B(46 - d, 87 - i, d * 2 + 1, 2, 0x284260); B(47 - d * 3 / 4, 88 - i, d * 3 / 2 + 1, 2, 0x122744); } }
 void CustomRim(int id) {
  int[] palette = { 0x563e43, 0x2c313e, 0x14382f, 0x201f4b, 0x432331, 0x344b69 };
  int dark = palette[id - 4];
  foreach (int side in new[] { 0, 1 }) {
   mirror = side == 1;
   B(0, 0, 3, 104, dark); B(3, 6, 1, 92, 0x8bd6dc);
   if (id == 4) { B(0, 0, 6, 104, dark); B(1, 5, 4, 94, 0xf1ddbd); B(2, 9, 1, 86, 0xfff9ed); foreach (int y in new[] { 7, 85 }) { B(1, y, 7, 12, dark); B(1, y + 1, 6, 10, 0xdbad75); B(2, y + 2, 4, 8, 0xffebbe); } }
   if (id == 5) { B(1, 2, 4, 100, 0x526173); B(3, 4, 1, 95, 0x9aaeb3); foreach (int y in new[] { 6, 87 }) { B(0, y, 9, 10, dark); B(1, y + 1, 7, 8, 0xa95f32); B(2, y + 2, 5, 6, 0xf4b55d); B(3, y + 4, 3, 1, dark); } }
   if (id == 6) { B(0, 0, 6, 104, dark); B(1, 2, 4, 100, 0x88a348); B(2, 4, 1, 95, 0xe3df82); for (int y = 10; y < 99; y += 20) { B(0, y, 7, 3, 0x425f35); B(1, y, 5, 1, 0xdace75); Poly(0x388455, 4, y, 11, y - 5, 15, y - 4, 9, y); Poly(0x9ed259, 5, y, 11, y - 4, 8, y); } }
   if (id == 7) { B(0, 0, 5, 104, dark); B(2, 4, 1, 96, 0x846fe3); B(4, 4, 1, 96, 0x62f6ff); for (int y = 8; y < 96; y += 21) { B(1, y, 3, 7, 0x5134af); B(1, y + 1, 1, 4, 0xfa84fe); } }
   if (id == 8) { B(0, 0, 5, 104, dark); B(1, 1, 3, 102, 0xad3130); B(1, 3, 1, 96, 0xff8551); foreach (int y in new[] { 9, 86 }) { B(0, y, 6, 5, dark); B(1, y + 1, 4, 2, 0xffcf76); } }
   if (id == 9) { B(1, 5, 2, 93, 0xc5f3ff); for (int j = 0; j < 3; j++) { int y = 7 + j * 4; B(3, y, 11 - j * 3, 4, 0x7cacca); B(3, y, 9 - j * 3, 3, 0xd6f7ff); } B(4, 16, 2, 10, 0xc4f6ff); B(6, 22, 1, 5, 0x83d5f2); }
  }
  mirror = false;
  foreach (int y in new[] { 0, 97 }) {
   B(0, y, 164, 7, dark);
   if (id == 4) { B(2, y + 1, 160, 5, 0xf9e5c5); B(4, y + 1, 156, 1, 0xffffff); B(5, y + 5, 154, 1, 0xbc885d); foreach (int x in new[] { 8, 75, 141 }) { B(x, y + 2, 12, 2, 0xc69a60); B(x + 5, y, 3, 6, 0xffcc74); } }
   if (id == 5) { B(2, y + 1, 160, 4, 0x475363); B(4, y + 1, 156, 1, 0x95a1ad); for (int x = 7; x < 151; x += 16) { B(x, y + 2, 3, 3, 0x262533); B(x, y + 2, 2, 2, 0xf3a95f); } B(56, y + 5, 52, 1, 0xff8a29); }
   if (id == 6) { B(1, y + 1, 162, 4, 0x819144); B(1, y + 1, 162, 1, 0xe1ce75); for (int x = 9; x < 154; x += 23) { B(x, y, 3, 6, 0x344b28); B(x + 1, y + 1, 1, 4, 0xdfbb69); } }
   if (id == 7) { B(2, y + 1, 160, 1, 0x846ef2); B(6, y + 5, 152, 1, 0x56e7f6); for (int x = 12; x < 150; x += 27) { B(x, y + 3, 12, 1, 0xb349e8); B(x + 14, y + 3, 2, 1, 0xffbaff); } }
   if (id == 8) { B(2, y + 1, 160, 4, 0xbc3d30); B(1, y + 1, 162, 1, 0xffbf61); for (int x = 8; x < 150; x += 12) { B(x, y + 2, 6, 2, 0x6e2430); B(x + 2, y + 2, 2, 2, 0xf49044); } }
   if (id == 9) { B(1, y + 1, 162, 5, 0x90bddf); B(2, y + 1, 160, 2, 0xebffff); for (int x = 6; x < 149; x += 13) { B(x, y + 3, 6, 2, 0xb2e8fe); B(x + 4, y + 2, 4, 1, 0xffffff); } }
  }
  if (id == 4) { B(62, 95, 40, 4, dark); B(64, 96, 36, 3, 0xe7c191); B(76, 97, 12, 1, 0xfff8db); }
  if (id == 8) foreach (int x in new[] { 13, 144 }) { B(x + 2, 6, 1, 4, dark); B(x, 10, 5, 7, 0x812d34); B(x + 1, 10, 3, 6, 0xff7339); B(x + 2, 11, 1, 4, 0xffdf7a); B(x + 2, 17, 1, 3, 0xffbf62); }
  if (id == 9) foreach (int x in new[] { 11, 38, 101, 136 }) { B(x, 6, 4, 4, 0x92c9ea); B(x + 1, 9, 2, 5 + x % 5, 0xb5eaff); B(x + 1, 7, 1, 5, 0xffffff); }
 }
 void BorderArt(int id) {
  int[] c = id == 1 ? new[] { 0x472637, 0x995439, 0xffc271, 0xdf9657 } : id == 2 ? new[] { 0x144b58, 0x279a94, 0xbfffe2, 0x79f3d9 } : new[] { 0x392249, 0x98568b, 0xffc9d7, 0xe99abe };
  int edge = id == 2 ? 2 : 5; B(0, 0, edge, 104, c[0]); B(164 - edge, 0, edge, 104, c[0]); B(edge - 1, 3, 1, 98, c[3]); B(164 - edge, 3, 1, 98, c[3]);
  B(6, 13, 1, 18, 0xbafff7); B(6, 34, 1, 4, 0xbafff7);
  foreach (int y in new[] { 0, 97 }) {
   B(0, y, 164, 7, c[0]); B(2, y + 1, 160, 3, c[1]); B(3, y + 1, 158, 1, c[2]);
   if (id == 1) for (int j = 5; j < 160; j += 14) { B(j, y + 3, 7, 1, 0x6b382a); B(j + 4, y + 2, 6, 1, c[3]); }
   if (id == 2) for (int j = 10; j < 145; j += 25) { B(j, y + 3, 9, 1, c[3]); B(j + 10, y + 2, 3, 1, 0xffffff); }
   if (id == 3) for (int j = 12; j < 151; j += 20) { B(j, y + 1, 3, 5, c[3]); B(j - 1, y + 2, 5, 3, c[2]); B(j + 1, y + 3, 1, 1, 0xffcf57); }
  }
  if (id != 2) foreach (int x in new[] { 0, 157 }) foreach (int y in new[] { 0, 96 }) { B(x, y, 7, 8, c[1]); B(x + 2, y + 2, 3, 3, c[2]); B(x + 3, y + 3, 1, 1, c[0]); }
 }
 public void DrawRim(int id) { if (id >= 4) { CustomRim(id); return; } if (id != 0) { BorderArt(id); return; } B(0, 0, 4, 104, 0x17223e); B(160, 0, 4, 104, 0x17223e); B(3, 3, 1, 98, 0x71d8e4); B(160, 3, 1, 98, 0x71d8e4); B(6, 13, 1, 18, 0xbafff7); B(6, 34, 1, 4, 0xbafff7); foreach (int y in new[] { 0, 97 }) { B(0, y, 164, 7, 0x171e39); B(2, y + 1, 160, 3, 0x425378); B(3, y + 1, 158, 1, 0x8398bd); B(76, y + 2, 12, 1, 0xcadaf5); } }

 // ---- per-frame composition -----------------------------------------------------------------------
 Pix Screen(int w, int h) { if (screen == null || screenW != w || screenH != h) { screen = new Pix(w, h); screenW = w; screenH = h; } return screen; }
 static int R(double v) { return (int)Math.Round(v); }

 // The small window: the 164x104 frame scaled up with hard pixels, then fish at device resolution on top.
 public Pix ComposeSmall(int W, int H, bool cursorHidden, int mouseX, int mouseY) {
  Target(frame); frame.Clear(0); frame.Blit(backing, 0, 0);
  if (tank.plants) Flora(tank.landscape, false);
  if (tank.bubbles) for (int i = 0; i < 16; i++) { int y = 86 - ((int)(tank.t / 2) + i * 21) % 77, x = Springs[tank.landscape][i % 3] + (int)(Math.Sin(i + y * .14) * 3) + i % 5; B(x, y, 2, 1, 0xc6ffff); if (i % 3 == 0) { B(x - 1, y + 1, 1, 2, 0x96e8ee); B(x + 2, y + 1, 1, 2, 0x96e8ee); B(x, y + 3, 2, 1, 0x96e8ee); } }
  for (int x = 4; x < 160; x += 3) B(x, 7 + (int)Math.Round(Math.Sin(x * .25 + tank.t * .09)), 3, 1, 0xc7fff7);
  foreach (var f in tank.food) { int x = (int)f.X, y = (int)f.Y; B(x, y, 2, 3, 0x903e2c); B(x, y, 2, 2, 0xffab33); B(x, y, 1, 1, 0xffef9a); }
  DrawRim(tank.rim);
  var s = Screen(W, H); s.Clear(0); s.Blit(frame, 0, 0, W, H, 0, 0, 164, 104);
  foreach (var p in tank.fish) {
   int i = p.Kind; bool gone = p.Lost;
   if (i == 9) { DrawGold(s, W, H, p, gone); continue; }
   double bob = gone ? 0 : 1.35 * Math.Sin(i + tank.t * .1);
   int cx = R(p.X * W / 164.0), cy = R((p.Y + bob) * H / 104.0);
   int fw = R(16.0 * Math.Min(W / 164.0, H / 104.0)), fh = R(10.0 * Math.Min(W / 164.0, H / 104.0));
   var mini = FishArt.FishImage(i, fw, fh, p.Side < 0, gone, p.Beat, p.Look); int margin = (int)Math.Ceiling(W * 5.0 / 164);
   cx = Math.Max(margin + mini.W / 2, Math.Min(cx, W - margin - (mini.W + 1) / 2)); if (tank.scoop == null || !tank.scoop.Caught.Contains(p)) cy = Math.Max(R(H * 6.0 / 104) + mini.H / 2, cy);
   s.Blit(mini, cx - mini.W / 2, cy - mini.H / 2);
  }
  double u = W / 164.0;
  if (cursorHidden) {
   int x = (int)(mouseX / u) - 5, y = (int)(mouseY / u) - 7;
   URect(s, x, y, 11, 13, 0x422747, u); URect(s, x + 1, y + 2, 9, 10, 0xff8a32, u); URect(s, x + 1, y + 4, 9, 6, 0xffeda9, u); URect(s, x + 1, y, 9, 2, 0xff5252, u); URect(s, x + 4, y + 5, 4, 3, 0xbe4832, u); URect(s, x + 2, y + 5, 2, 3, 0xbe4832, u); URect(s, x + 6, y + 5, 1, 1, 0xffffff, u); URect(s, x + 2, y + 14, 2, 2, 0xffae45, u); URect(s, x + 6, y + 16, 2, 2, 0xffae45, u);
  }
  if (tank.scoop != null) DrawScoop(s, u, H / 104.0);
  return s;
 }
 static void URect(Pix s, int x, int y, int w, int h, int c, double u) { s.Rect((int)Math.Round(x * u), (int)Math.Round(y * u), Math.Max(1, (int)Math.Round(w * u)), Math.Max(1, (int)Math.Round(h * u)), c); }
 void DrawScoop(Pix s, double ux, double uy) {
  var k = tank.scoop;
  Action<int, int, int, int, int> Bk = (x, y, w, h, c) => s.Rect((int)Math.Round(x * ux), (int)Math.Round(y * uy), Math.Max(1, (int)Math.Round(w * ux)), Math.Max(1, (int)Math.Round(h * uy)), c);
  if (k.Mode == Scoop.Hook) {
   int hx = R(k.X), hy = R(k.Y); if (hy > 11) Bk(hx, 7, 1, hy - 11, 0xeef6ff);
   Bk(hx, hy - 4, 1, 4, 0xc8d0dc); Bk(hx, hy, 1, 1, 0xc8d0dc); Bk(hx + 1, hy + 1, 1, 1, 0xc8d0dc); Bk(hx + 2, hy + 1, 1, 1, 0xc8d0dc); Bk(hx + 3, hy, 1, 1, 0xc8d0dc); Bk(hx + 3, hy - 1, 1, 1, 0xc8d0dc);
   if (k.Step < 2) { Bk(hx - 1, hy - 1, 3, 2, 0xf89940); Bk(hx - 1, hy - 1, 1, 1, 0xffefa8); }
  } else {
   int nx = R(k.X), ny = R(k.Y), hw = 8 + R(k.W), depth = 9 + R(k.H) + (k.Mode == Scoop.Sweep ? 4 : 0);
   if (ny > 12) Bk(nx, 7, 1, ny - 12, 0x8a5a3c);
   Bk(nx - hw, ny - 5, hw * 2 + 1, 1, 0xe4f2f6);
   Bk(nx - hw, ny - 4, 1, depth, 0xbfe6ee); Bk(nx + hw, ny - 4, 1, depth, 0xbfe6ee); Bk(nx - hw + 1, ny - 4 + depth, hw * 2 - 1, 1, 0xbfe6ee);
   if (k.Lure && k.Step < 2) foreach (int[] pellet in new[] { new[] { nx - 5, ny - 1 }, new[] { nx + 2, ny + 1 }, new[] { nx - 1, ny + 3 } }) { Bk(pellet[0], pellet[1], 2, 3, 0x903e2c); Bk(pellet[0], pellet[1], 2, 2, 0xffab33); Bk(pellet[0], pellet[1], 1, 1, 0xffef9a); }
   for (int q = 3; q < hw; q += 4) { Bk(nx - q, ny - 3, 1, depth - 1, 0xa9d8e2); Bk(nx + q, ny - 3, 1, depth - 1, 0xa9d8e2); }
   Bk(nx - hw + 1, ny - 1, hw * 2 - 1, 1, 0xa9d8e2); Bk(nx - hw + 2, ny + 2, hw * 2 - 3, 1, 0xa9d8e2);
  }
  if (k.Ripple >= 0) { int cx = R(k.X), r = R(k.Ripple * .9); if (r > 1) { Bk(cx - r - 2, 7, 2, 1, 0xdff6ff); Bk(cx + r, 7, 2, 1, 0xdff6ff); } }
  foreach (var sp in k.Spray) s.Rect((int)Math.Round(sp[0] * ux), (int)Math.Round(sp[1] * uy), 1, 1, 0xffffff);
 }

 // The desktop wallpaper: the 640x400 garden stretched to the screen, fish drawn column by column so they bend.
 public Pix ComposeWallpaper(int W, int H) {
  if (garden == null) Coast();
  Target(lagoon); lagoon.Blit(garden, 0, 0);
  for (int x = 4; x < 160; x += 3) { int y = (int)Math.Round((7 + Math.Round(Math.Sin(x * .25 + tank.t * .09))) * 400 / 104); B(x * 640 / 164, y, 12, 2, 0x58b9c9); B(x * 640 / 164, y, 9, 1, 0xe0ffff); }
  if (tank.plants) Flora(tank.landscape, true);
  if (tank.bubbles) for (int j = 0; j < 33; j++) { int y = 343 - (int)((j * 71 + tank.t * (.39 + .1 * (j % 6))) % 309), x = Springs[tank.landscape][j % 3] * 640 / 164 + (int)(6 * Math.Sin(j + y * .05)) + j % 13; int r = 1 + j % 4; B(x - r, y - r, 2 * r, 1, 0xceffff); B(x - r, y + r, 2 * r, 1, 0x6ab8cb); B(x - r - 1, y - r + 1, 1, 2 * r - 1, 0x8bdbea); B(x + r, y - r + 1, 1, 2 * r - 1, 0x8bdbea); B(x - r, y - r + 1, 2, 1, 0xffffff); if (r > 2) { B(x + r - 2, y + r - 2, 2, 1, 0x91edf2); B(x - r + 2, y - r + 1, 1, 1, 0xffffff); } }
  foreach (var f in tank.food) { int x = (int)(f.X * 640 / 164), y = (int)(f.Y * 400 / 104); B(x - 2, y, 5, 5, 0x84382a); B(x - 2, y, 4, 3, 0xf89940); B(x - 1, y, 2, 1, 0xffefa8); }
  if (tank.plants) { Reed(Beds[tank.landscape][2] * 640 / 164, 365, 34, 2); Reed(Beds[tank.landscape][4] * 640 / 164, 361, 28, 3); }
  var s = Screen(W, H); s.Clear(0); s.Blit(lagoon, 0, 0, W, H, 0, 0, 640, 400);
  foreach (var swimmer in tank.fish) SwimFrame(s, W, H, swimmer.Kind, swimmer, swimmer.Lost);
  if (tank.scoop != null) DrawScoop(s, W / 164.0, H / 104.0);
  return s;
 }
 void SwimFrame(Pix dest, int W, int H, int i, Fish p, bool gone) {
  if (i == 9) { DrawGold(dest, W, H, p, gone); return; }
  double phase = p.Beat + 1.74 * i;
  int stroke = gone ? 0 : (int)Math.Round(Math.Cos(phase - .7));
  var shape = p.Look.Apply(FishArt.DetailPose(i, stroke, gone), i); if (!gone && i >= 3 && i <= 6) { if (p.Look.Veil == null) p.Look.Veil = new Veil(i); shape = p.Look.Veil.Flow(shape, stroke, tank.t, p.Beat, p.Power); }
  double scale = p.Look.Scale * Species.Sizes[i] * Math.Min(W / 640.0, H / 400.0);
  int cx = R(p.X * W / 164.0), cy = R(p.Y * H / 104.0);
  int mid = i == 2 ? 27 : 24;
  double drive = gone ? 0 : p.Power, lean = gone ? 0 : p.Pitch;
  int height = R(44 * scale);
  // Side view: the tail foreshortens as it swings into depth. Anchor the head.
  int first = 0, left = 0, lastY = 0;
  for (int x = 0; x <= 52; x++) {
   double u = Math.Max(0, (36.0 - x) / 36.0);
   double angle = phase - 2.5 * u;
   double fold = Math.Sin(angle);
   double reach = drive * u * u * (.6 + 4.4 * fold * fold);
   int edge = R((x - mid + reach) * scale);
   int y = R(scale * (drive * .85 * u * u * fold + (x - mid) * lean)) - height / 2;
   if (x == 0) { left = edge; lastY = y; continue; }
   if (x == 52 || y != lastY || x % 4 == 0) {
    if (edge > left) {
     int dx = p.Side < 0 ? cx - edge : cx + left, dy = gone ? cy - lastY - height : cy + lastY;
     dest.Blit(shape, dx, dy, edge - left, height, first * 2, 0, (x - first) * 2, 88, p.Side < 0, gone);
    }
    first = x; left = edge; lastY = y;
   }
  }
 }
 // Arowana: a long sprite cut into four-pixel columns so the body can bend while it swims.
 void DrawGold(Pix dest, int W, int H, Fish p, bool gone) {
  int phase = gone ? 9 : 1 + (int)(tank.tailTime * 1.45) % 8;
  var tex = p.Look.Apply(FishArt.Arowana(phase), 9); double scale = W / 648.0; bool lifted = tank.scoop != null && tank.scoop.Caught.Contains(p);
  int cx = R((lifted ? p.X : Math.Max(31, Math.Min(133, p.X))) * W / 164.0);
  int cy = R((lifted ? p.Y : Math.Max(15, p.Y)) * H / 104.0);
  var along = new double[217]; var lift = new double[217]; double angle = 0;
  for (int j = 215; j >= 0; j--) {
   double u = (215 - j) / 215.0;
   angle = gone || tank.turnAge >= 48 ? 0 : Tank.GoldAngle(tank.turnAge, u);
   double sway = gone ? 0 : (.025 + .39 * u * u * u) * Math.Sin(tank.tailTime - 4 * u);
   along[j] = along[j + 1] - (gone ? p.Side : tank.facing) * Math.Cos(angle + sway);
   lift[j] = gone ? 0 : (j - 108) * tank.headingY + 2 * u * u * Math.Sin(tank.tailTime - 4 * u) + Math.Sin(angle) * (u - .45) * 24;
  }
  int h = Math.Max(1, R(56 * scale));
  for (int j = 0; j < 216; j += 4) {
   int x = R((along[j] - along[108]) * scale), end = R((along[j + 4] - along[108]) * scale);
   if (x == end) continue;
   int y = R(lift[j] * scale) - h / 2;
   int lx = x > end ? -x : x, w = Math.Abs(end - x);
   dest.Blit(tex, cx + lx, gone ? cy - y - h : cy + y, w, h, j, 0, 4, 56, x > end, gone);
  }
  if (!gone) {
   double yaw = tank.turnAge < 48 ? Tank.GoldAngle(tank.turnAge, 0) : 0;
   double front = Math.Sin(yaw), side = Math.Cos(yaw) * tank.facing, breath = .5 - .5 * Math.Cos(tank.t * .116);
   int dir = side < 0 ? -1 : 1;
   for (int j = 0; j < 13; j++) {
    int pos = 42 + 9 * j; double luster = Math.Cos(tank.t * .016 + pos * .034);
    if (luster < .48 || front > .45) continue;
    int xp = R((along[pos] - along[108]) * scale);
    dest.RectA(cx + xp, cy + R((lift[pos] - 7 + j % 3) * scale), Math.Max(1, (int)(scale * 4)), Math.Max(1, (int)scale), ((int)((luster - .48) * 96) << 24) | 0xfff3aa);
   }
   // Everything below is laid out in arowana-texture units and scaled onto the screen around (cx, cy).
   Action<int, int, int, int, int> block = (xx, yy, ww, hh, color) => dest.Rect(cx + R(xx * scale), cy + R(yy * scale), Math.Max(1, R(ww * scale)), Math.Max(1, R(hh * scale)), color);
   Action<int, int, int, int, int> line = (x1, y1, x2, y2, color) => dest.Line(cx + R(x1 * scale), cy + R(y1 * scale), cx + R(x2 * scale), cy + R(y2 * scale), color);
   int hinge = R(along[160] - along[108]), top = R(lift[160]);
   int jaw = R(along[204] - along[108]), jy = R(lift[204]) - 10;
   if (front < .86) for (int n = -10; n <= 10; n++) {
    int xg = hinge + dir * R((-2 + n * n * .042 - 2.1 * breath * (1 - n * n * .009)) * Math.Abs(side));
    block(xg, top + n - 2, 1 + (int)(breath * 1.6), 1, 0x887257); block(xg + dir * 2, top + n - 2, 1, 1, 0xffeabe);
   }
   if (front > .58) {
    int mid = R(along[182] - along[108]); int baseY = R(lift[182]) - 4;
    int half = R(16 * front); int chin = R(mid + side * 13);
    for (int row = -12; row <= 12; row++) {
     int width = Math.Max(1, half - (int)(Math.Max(0, -row - 6) * 1.4) - Math.Max(0, row - 4));
     int center = mid + R(side * row * .22);
     int tone = row < -9 ? 0x73665a : row < -6 ? 0x98856b : row < 0 ? 0xbea477 : row < 7 ? 0xdac28c : 0xede0bb;
     block(center - width, baseY + row, 2 * width + 1, 1, tone);
     foreach (int flank in new[] { -1, 1 }) { int gx = center + flank * (width + R(breath * Math.Max(0, 1 - Math.Abs(row) * .13) * 2)); block(gx, baseY + row, 1, 1, 0x815129); if (width > 5) block(gx - flank * 2, baseY + row, 1, 1, 0xffda76); }
    }
    foreach (int flank in new[] { -1, 1 }) {
     if (flank * side > .48) continue;
     int ex = mid + flank * (half - 2) + (int)(side * 3);
     block(ex - 2, baseY - 6, 5, 1, 0x5d3f26); block(ex - 1, baseY - 5, 4, 3, 0xe3ce9d); block(ex, baseY - 5, 2, 3, 0x251e1d);
    }
    int lip = Math.Max(3, (int)(front * 10));
    for (int n = -lip; n <= lip; n++) { int y = baseY - 2 + Math.Abs(n) * 3 / lip; block(chin + n, y - 2, 1, 2, 0xddc490); block(chin + n, y, 1, 1, 0x613e24); block(chin + n, y + 1, 1, 2, 0xeee2be); }
    jaw = chin; jy = baseY - 3;
   }
   foreach (int flank in new[] { -1, 1 }) {
    int color = flank == 1 ? 0xffefc2 : 0xb69c74;
    int lastX = jaw + flank * (int)(front * 5), lastY = jy + flank;
    for (int n = 1; n <= 12; n++) {
     double u = n / 12.0; int ax = jaw + R(side * n + flank * front * (5 + 10 * u));
     int ay = jy + flank + R(u * (flank * 2.4 - 2 - front * 4) + u * u * 1.9 * Math.Sin(tank.t * .077 + flank - u * 1.5));
     line(lastX, lastY, ax, ay, color); lastX = ax; lastY = ay;
    }
   }
  }
 }
}

using System;
using System.Collections.Generic;

namespace PixelReef.Core;

// Per-fish appearance: size, tempo and a tint/marks pattern seeded from the fish's number, so a fish keeps its
// look across restarts. Apply() caches one tinted copy per source sprite.
public sealed class Look {
 public readonly double Scale, Tempo;
 readonly int warm, bright, dx, dy;
 readonly int[][] marks;
 readonly Dictionary<Pix, Pix> frames = new Dictionary<Pix, Pix>();
 public Veil Veil;
 public readonly Pix[] Mini = new Pix[28];
 static int Clamp(int c) { return Math.Min(255, Math.Max(0, c)); }

 public Look(int id, int kind) {
  var random = new Random(unchecked(id * 1103515245 + kind * 7919));
  Scale = kind == 9 ? 1 : .95 + random.NextDouble() * .10; Tempo = .88 + .24 * ((id * .618033988749895 + kind * .137) % 1);
  warm = random.Next(-10, 11); bright = random.Next(-7, 8); dx = random.Next(-2, 3); dy = random.Next(-1, 2);
  marks = new int[random.Next(2, 6)][]; for (int j = 0; j < marks.Length; j++) marks[j] = new[] { random.Next(19, 33), random.Next(18, 23) };
 }
 static int Alpha(Pix src, int x, int y) => src.Inside(x, y) ? src.GetAlpha(x, y) : 0;
 static int Rgb(Pix src, int x, int y) => src.Inside(x, y) ? src.GetRgb(x, y) : 0;

 public Pix Apply(Pix src, int kind) {
  if (frames.TryGetValue(src, out Pix img)) return img;
  img = new Pix(src.W, src.H); int unit = src.W == 104 ? 2 : 1;
  for (int y = 0; y < src.H; y++) for (int x = 0; x < src.W; x++) {
   int a = src.GetAlpha(x, y); if (a == 0) continue;
   int col = src.GetRgb(x, y), u = x / unit, v = y / unit;
   if (src.W >= 52 && kind != 9 && u >= 17 && u <= 31 && v >= 16 && v <= 24 && Pix.R(col) + Pix.G(col) + Pix.B(col) > 135) {
    int sx = x + dx * unit, sy = y + dy * unit; int other = Rgb(src, sx, sy);
    if (Alpha(src, sx, sy) == 255 && Pix.R(other) + Pix.G(other) + Pix.B(other) > 135 && v < 23 && (kind == 0 || kind == 1 || kind == 5 || kind == 8 || kind == 10 || kind == 15)) col = other;
    foreach (var spot in marks) if (u == spot[0] && v == spot[1]) { col = Pix.Light(col, kind == 1 || kind == 5 || kind == 10 || kind == 13 ? 24 : 12); break; }
   }
   if (Pix.R(col) + Pix.G(col) + Pix.B(col) > 150) col = Pix.Rgb(Clamp(Pix.R(col) + bright + warm), Clamp(Pix.G(col) + bright), Clamp(Pix.B(col) + bright - warm));
   img.Set(x, y, col, a);
  }
  frames.Add(src, img); return img;
 }
 public void TintTiny(Pix img) {
  for (int y = 0; y < img.H; y++) for (int x = 0; x < img.W; x++) {
   if (img.GetAlpha(x, y) == 0) continue; int c = img.GetRgb(x, y); if (Pix.R(c) + Pix.G(c) + Pix.B(c) <= 150) continue;
   img.Set(x, y, Pix.Rgb(Clamp(Pix.R(c) + bright + warm), Clamp(Pix.G(c) + bright), Clamp(Pix.B(c) + bright - warm)));
  }
 }
 public void Release() { frames.Clear(); }
}

// All the procedural pixel art for fish. Everything is generated once and cached, as the WinForms version did.
public static class FishArt {
 static readonly string[] IconArt = { "     ###", "    #aaab##", "## ##wwaaaa##", "#a#bbwwaawaaa#", "#aabbwwaaakaa#", "#abbawwbaaaaab#", "#a#bbwwbbwwwb#", "## ####www###", "      #bb#", "       ##" };
 public static Pix Sprite(int a, int b) {
  var img = new Pix(16, 10);
  for (int y = 0; y < 10; y++) for (int x = 0; x < IconArt[y].Length; x++) { char c = IconArt[y][x]; if (c != ' ') img.Set(x, y, c == 'a' ? a : c == 'b' ? b : c == 'w' ? 0xfff8df : 0x201936); }
  return img;
 }

 static readonly string[][] Tiny = {
  new[]{"     ###","    #haa##","#  #awwawh#","ah#bawaawaa#"," aabawaawak#","ab#bawaawaa#","#  #bwwwww#","    ######"},
  new[]{"         ##","##     ##ah##"," ah# ##wwaaww#","  aa#waawwwwaw#","   awwaawaaawk#","  aa#swwwaaaww#"," ab# #sswwwww#","##    ###a###","         #"},
  new[]{"#      ###","ah#  ##haah##"," aahhaaaaaaak#","  hhhhhhhhhhh#"," ab##bbbwwww#","#    #######"},
  new[]{"     #","     ah","    #ab#","   #habah","# #ahabab#"," ahhaababk#","# #ababaw#","   #swww#","    #ab#","     #","      #"}
 };
 static readonly string[][] Pets = {
  new[]{
   "          ####","        ##hhha##","       #haaaaabb###"," ##   #aawwhaawwhha#"," #h# #aawwwaawwhaaaa#"," #aa#baawwaaaawwaaaa#",
   "  #aaaawwaaaaawwawkaa#","  #hbaawwaaaaawwakkaa#"," #aa#bbwwbbbbaawwaaa#"," #b# #bbwwwwwwwwwww#"," ##   ##bswwwwwww##","        ##bb#####","          ##"},
  new[]{
   "             ##","           ##ah#","          #ahaa#","  ##     #whaaaa##"," #hh##  #wwwwaaahh#"," #aaah##wwwwwwaawww#","  #baah#waawwwwwwwww#",
   "   #baaawaawwaaawwwww#","  #aaah#wwwwwaaawwkww#"," #ahbb#swwwwwwwwwkkww#"," #ab## #swwwwwwwwaaw#","  ##    #sswwwwwwww#","         ##sswwww##",
   "           #a####","          #b#","          ##"},
  new[]{
   "           ####"," ##       #haaa####"," #h##   ##ahhhhhhhh##"," #aah###aaaabbbbaaaah##","  #baaaaaaaaaaaaaaaawka#","   #hhhhhhhhhhhhhhhhkka#",
   "  #aabbbbaaaaawwwwwwwww#"," #ab#  ##bbbbsswwwwww##"," ##      ##bb#######","           ##"},
  new[]{
   "          ##","          #h#","          #ha#","         #haa#","        #hbaa##"," #     #ahbaahh##"," #h#  #aahbaaaabh#"," #ah##aahhbaaaabaa#",
   "  #aaahhaabaaabawka#"," #ah##aaaaabaaabkka#"," #b#  #bbbaabaawwa#"," #     #sswwwwwww#","        #sswwww##","         #sb###","          #b#","          #a#","          #a#",
   "           #"}
 };
 static readonly int[][] Hues = {
  new[]{0x532637,0xff892e,0xd84326,0xffd471,0xfff7df,0xffc18f},
  new[]{0x542c49,0xff695b,0xd83854,0xffb493,0xfff9e9,0xeac0d0},
  new[]{0x182952,0x3288da,0x584099,0x64f4ee,0xd9fcff,0x6fc9ed},
  new[]{0x493348,0xffbd37,0x995035,0xffed8b,0xfff4ba,0xf68c40}};

 static readonly Pix[,,,] poses = new Pix[Species.N, 7, 3, 2];
 static readonly Pix[,,] detailed = new Pix[Species.N, 3, 2];
 static readonly Pix[] gold = new Pix[10];

 public static Pix Pose(int i, int bend, int stroke, bool asleep) {
  int z = asleep ? 1 : 0; var cached = poses[i, bend + 3, stroke + 1, z]; if (cached != null) return cached;
  if (i >= 4) return poses[i, bend + 3, stroke + 1, z] = Breed(i, stroke, asleep);
  var rows = Pets[i]; var palette = Hues[i]; var img = new Pix(52, 44);
  int eyeX = 0, eyeY = 0;
  for (int y = 0; y < rows.Length; y++) for (int x = 0; x < rows[y].Length; x++) {
   char ch = rows[y][x]; if (ch == ' ') continue;
   int shift = (int)Math.Round(bend * Math.Max(0, 6 - x) / 5.0);
   int px = 2 * x, py = 22 - rows.Length + 2 * y + shift;
   if (ch == 'k' && eyeX == 0) { eyeX = px; eyeY = py; }
   int idx = "#abhws".IndexOf(ch); img.Rect(px, py, 2, 2, idx < 0 ? palette[1] : palette[idx]);
  }
  Species.Eye(img, i, eyeX + 1, eyeY + 1, false);
  if (asleep) { img.Rect(eyeX - 1, eyeY, 6, 4, palette[4]); for (int j = 0; j < 4; j++) { img.Rect(eyeX + j, eyeY + j, 1, 1, palette[0]); img.Rect(eyeX + 3 - j, eyeY + j, 1, 1, palette[0]); } }
  else img.Rect(eyeX - 4, eyeY + 5, 4, 1, i == 2 ? 0x79ecff : 0xff8360);
  int fx = eyeX - 10, fy = eyeY + 4; for (int u = 0; u < 7; u++) { int v = fy + (int)Math.Round(u * (1 + stroke) * .35); img.Rect(fx - u, v, 1, 4 - u / 3, palette[2]); img.Rect(fx - u, v, 1, 1, palette[3]); }
  poses[i, bend + 3, stroke + 1, z] = img; return img;
 }

 public static Pix Breed(int i, int stroke, bool gone) {
  var img = new Pix(52, 44); int n = i - 4, r = Species.Patterns[n, 0], a = Species.Patterns[n, 3], b = Species.Patterns[n, 4], c = Species.Patterns[n, 5], ink = 0x242039;
  Action<int, int, int, int, int> box = (xx, yy, ww, hh, colr) => img.Rect(xx, yy, ww, hh, colr);
  Action<int, int[]> paint = (color, xy) => img.Poly(color, xy);
  if (i == 14) {
   // Stepped side profile: narrow caudal peduncle, high shoulder and short beak.
   int[] back = { 20, 20, 19, 19, 18, 17, 16, 15, 14, 14, 13, 12, 12, 11, 11, 11, 11, 11, 11, 12, 12, 13, 13, 14, 15, 16, 18, 19, 20, 21, 21 };
   int[] belly = { 25, 25, 25, 26, 26, 27, 28, 28, 29, 29, 30, 30, 31, 31, 31, 31, 31, 31, 31, 31, 30, 30, 30, 29, 29, 28, 27, 26, 25, 24, 23 };
   for (int x = 3; x <= 15; x++) {
    int spread = 3 + (15 - x) * 5 / 12;
    for (int y = -spread; y <= spread; y++) if (x > 4 || Math.Abs(y) < spread - 1) box(x, 22 + y, 1, 1, Math.Abs(y) == spread || x == 3 ? 0x76213a : (y + 10) % 3 == 0 ? 0xff9351 : 0xe84028);
   }
   for (int j = 0; j < back.Length; j++) {
    int x = 14 + j, top = back[j], bottom = belly[j];
    if (j >= 5 && j < 22) { int crown = 7 + Math.Abs(j - 12) / 2; box(x, crown, 1, top - crown, j % 3 == 0 ? 0xff8550 : 0xd82e2d); box(x, crown, 1, 1, 0x91223b); }
    if (j >= 5 && j < 15) box(x, bottom, 1, (15 - j) / 2 + 1, 0xca2d30);
    for (int y = top; y <= bottom; y++) box(x, y, 1, 1, y == top || y == bottom ? 0x802134 : y < top + 3 ? 0xff8543 : y >= bottom - 3 ? 0xff9960 : y > 23 ? 0xee4229 : 0xff5729);
   }
   box(43, 21, 3, 2, 0xff7943); box(42, 23, 3, 1, 0x7f2134); box(42, 24, 2, 1, 0xff9958);
   Species.Eye(img, i, 36, 19, false); if (gone) { box(35, 18, 3, 3, 0xffce71); for (int j = 0; j < 3; j++) { box(35 + j, 18 + j, 1, 1, ink); box(37 - j, 18 + j, 1, 1, ink); } }
   for (int j = 0; j < 7; j++) { box(32 + Math.Abs(j - 3) / 2, 20 + j, 1, 1, 0xc63528); box(30 - j, 23 + j * (stroke + 1) / 4, 1, 4 - j / 2, 0xce3026); box(30 - j, 23 + j * (stroke + 1) / 4, 1, 1, 0xffac58); }
   return img;
  }
  switch (i) {
   case 4:
    paint(b, new[] { 18, 21, 11, 12, 2, 9, 6, 16, 4, 19, 11, 22, 4, 28, 1, 35, 10, 32, 18, 25 }); paint(c, new[] { 16, 22, 6, 13, 12, 21, 6, 30 }); paint(b, new[] { 19, 16, 17, 5, 28, 10, 31, 16 }); paint(b, new[] { 22, 26, 17, 36, 30, 28 }); paint(a, new[] { 14, 20, 24, 12, 34, 11, 39, 13, 42, 16, 43, 19, 43, 24, 41, 27, 38, 29, 32, 31, 25, 30, 14, 24 }); paint(0xffe6ac, new[] { 19, 26, 30, 28, 40, 25, 33, 31, 25, 30 }); paint(c, new[] { 20, 18, 26, 13, 35, 13, 38, 16, 29, 15 }); break;
   case 5:
    paint(b, new[] { 19, 21, 9, 10, 3, 8, 1, 14, 3, 20, 1, 27, 4, 35, 11, 32, 19, 24 }); paint(c, new[] { 17, 22, 5, 11, 3, 14, 6, 21, 3, 28, 5, 33 }); paint(0x4771df, new[] { 16, 22, 5, 14, 7, 22, 5, 30 }); foreach (int y in new[] { 15, 21, 27 }) box(6, y, 3, 2, ink); paint(b, new[] { 19, 19, 14, 12, 22, 13, 30, 18 }); paint(a, new[] { 15, 20, 23, 19, 31, 16, 36, 16, 40, 17, 42, 18, 42, 21, 40, 23, 36, 25, 34, 26, 27, 26, 21, 24, 15, 24 }); box(21, 20, 6, 4, c); box(23, 20, 3, 3, ink); break;
   case 6:
    paint(b, new[] { 18, 18, 13, 8, 6, 4, 2, 7, 4, 12, 1, 17, 3, 22, 1, 27, 5, 35, 9, 39, 15, 33, 19, 24 }); paint(c, new[] { 16, 21, 4, 8, 8, 17, 2, 17, 10, 22, 3, 27, 7, 34, 14, 31 }); paint(b, new[] { 14, 18, 7, 10, 16, 11, 19, 6, 29, 10, 35, 17 }); paint(0xa42d76, new[] { 15, 24, 11, 38, 18, 35, 22, 39, 31, 31, 35, 24 }); paint(c, new[] { 31, 24, 24, 40, 30, 35, 35, 25 }); paint(a, new[] { 13, 19, 22, 16, 30, 14, 36, 14, 40, 16, 43, 17, 43, 21, 41, 23, 38, 25, 35, 26, 27, 27, 19, 24, 13, 24 }); paint(0x6ddcf1, new[] { 16, 20, 29, 15, 39, 17, 27, 18 }); break;
   case 7:
    paint(0x518da5, new[] { 16, 22, 4, 16, 8, 22, 4, 28 }); paint(a, new[] { 21, 19, 25, 13, 30, 19 }); paint(b, new[] { 21, 24, 19, 29, 28, 25 }); paint(a, new[] { 12, 21, 21, 19, 30, 17, 38, 18, 42, 19, 45, 20, 45, 22, 43, 24, 39, 25, 32, 26, 24, 25, 12, 23 }); paint(0xe93642, new[] { 12, 22, 32, 22, 30, 26, 14, 24 }); paint(c, new[] { 12, 21, 31, 19, 40, 19, 37, 21, 13, 23 }); break;
   case 9:
    paint(b, new[] { 13, 21, 6, 14, 1, 15, 2, 27, 6, 29, 14, 25 }); paint(c, new[] { 12, 22, 3, 17, 5, 22, 3, 26 }); paint(b, new[] { 10, 19, 12, 13, 23, 12, 29, 16 }); paint(b, new[] { 10, 25, 11, 31, 26, 30, 34, 25 }); paint(a, new[] { 9, 19, 18, 16, 36, 14, 42, 16, 48, 15, 47, 20, 42, 24, 34, 26, 21, 27, 9, 25 }); for (int x = 14; x < 36; x += 4) { box(x, 20, 2, 1, c); box(x + 2, 23, 2, 1, c); } box(44, 18, 5, 1, ink); box(47, 14, 4, 1, c); box(49, 12, 2, 2, b); break;
   case 10:
    paint(b, new[] { 15, 19, 4, 13, 1, 17, 3, 29, 8, 30, 16, 24 }); paint(b, new[] { 12, 17, 10, 8, 22, 12, 30, 10, 36, 15 }); paint(b, new[] { 14, 24, 10, 36, 25, 30, 33, 28 }); paint(a, new[] { 12, 19, 21, 14, 28, 12, 31, 7, 36, 5, 41, 7, 43, 12, 42, 16, 45, 18, 46, 20, 46, 24, 44, 26, 40, 29, 37, 30, 29, 32, 20, 29, 12, 25 }); paint(0xffabb0, new[] { 30, 12, 34, 7, 40, 8, 41, 10, 36, 9 }); for (int x = 15; x < 34; x += 5) { box(x, 20 + x % 3, 4, 3, ink); box(x - 1, 16 + x % 2, 2, 2, c); box(x, 26, 2, 1, c); } break;
   case 11:
    paint(b, new[] { 14, 22, 3, 15, 6, 22, 2, 28 }); paint(b, new[] { 17, 19, 21, 14, 27, 18 }); paint(b, new[] { 16, 24, 21, 30, 31, 25 }); paint(a, new[] { 11, 21, 22, 18, 35, 17, 41, 18, 45, 20, 46, 21, 46, 23, 43, 24, 35, 26, 24, 26, 11, 23 }); paint(b, new[] { 12, 21, 26, 18, 39, 18, 36, 20, 12, 22 }); box(12, 22, 25, 1, b); box(20, 24, 17, 1, b); break;
   case 12:
    paint(b, new[] { 17, 20, 6, 14, 8, 22, 2, 37, 19, 24 }); paint(c, new[] { 15, 22, 9, 18, 10, 23, 4, 34 }); paint(b, new[] { 19, 17, 21, 9, 31, 14, 32, 18 }); paint(a, new[] { 14, 20, 23, 16, 35, 15, 39, 16, 42, 18, 44, 19, 44, 22, 42, 24, 39, 26, 32, 28, 25, 27, 14, 24 }); paint(c, new[] { 15, 21, 25, 17, 36, 17, 32, 19 }); paint(b, new[] { 25, 26, 21, 31, 32, 27 }); break;
   case 13:
    paint(b, new[] { 16, 21, 5, 15, 8, 22, 4, 28, 17, 24 }); paint(b, new[] { 20, 17, 26, 6, 31, 14 }); paint(a, new[] { 13, 21, 20, 17, 27, 13, 34, 13, 39, 16, 43, 20, 45, 23, 45, 26, 43, 27, 21, 27, 13, 24 }); paint(c, new[] { 15, 24, 35, 23, 44, 26, 22, 27 }); paint(b, new[] { 13, 21, 21, 19, 34, 20, 32, 23, 14, 23 }); paint(b, new[] { 32, 14, 36, 15, 40, 24, 36, 23 }); box(43, 27, 6, 1, ink); box(44, 28, 3, 1, b); box(46, 29, 3, 1, b); break;
   case 15:
    paint(c, new[] { 17, 22, 5, 13, 8, 22, 4, 30 }); paint(b, new[] { 20, 14, 24, 5, 30, 11, 34, 14 }); box(24, 6, 3, 2, c); paint(c, new[] { 22, 28, 18, 34, 29, 30 }); paint(a, new[] { 13, 20, 21, 14, 29, 11, 35, 13, 39, 15, 42, 18, 44, 20, 44, 23, 42, 25, 37, 28, 31, 31, 24, 30, 14, 24 }); paint(b, new[] { 14, 20, 17, 18, 18, 26, 15, 24 }); paint(b, new[] { 21, 14, 25, 13, 26, 30, 22, 28 }); paint(b, new[] { 29, 11, 33, 13, 34, 29, 30, 31 }); paint(b, new[] { 36, 14, 39, 17, 40, 25, 37, 26 }); break;
   case 8:
    paint(b, new[] { 15, 21, 5, 14, 4, 28, 15, 24 }); paint(c, new[] { 13, 22, 6, 18, 7, 25 });
    for (int x = -16; x <= 16; x++) {
     int top, bot;
     // Tail to snout: narrow peduncle, high shoulder, sloping forehead.
     int[] dorsal = { 20, 20, 19, 18, 17, 16, 15, 14, 13, 12, 11, 11, 10, 10, 10, 9, 9, 9, 9, 9, 9, 10, 10, 11, 11, 12, 13, 14, 15, 16, 18, 19, 20 };
     int[] ventral = { 24, 24, 25, 26, 27, 28, 29, 29, 30, 30, 31, 31, 32, 32, 32, 33, 33, 33, 33, 33, 33, 32, 32, 32, 31, 31, 30, 29, 28, 27, 26, 25, 24 };
     int j = x + r; top = dorsal[j]; bot = ventral[j];
     if (j >= 4 && j <= 23) {
      int sail = Math.Min(8, Math.Min(2 * (j - 3), 24 - j));
      int lower = Math.Max(1, sail - 2);
      box(29 + x, top - sail, 1, sail, j % 3 == 0 ? 0x168793 : 0x285475);
      box(29 + x, top - sail, 1, 1, 0xff8655);
      box(29 + x, bot + 1, 1, lower, j % 3 == 0 ? 0x188798 : 0x254968);
      box(29 + x, bot + lower, 1, 1, 0xff9158);
     }
     for (int y = top; y <= bot; y++) { int col = (x + (int)(2 * Math.Sin(y * .52)) + 30) % 5 < 2 ? b : (y + x + 30) % 8 == 0 ? c : a; box(29 + x, y, 1, 1, y == top || y == bot ? ink : col); }
    }
    box(45, 21, 2, 2, 0xffac68); box(44, 23, 2, 1, ink); for (int k = 0; k < 7; k++) box(34 - k, 31 + k, 1, 2, 0xffaa68); break;
  }
  switch (i) { case 4: box(41, 22, 2, 1, 0xad4721); break; case 5: box(40, 19, 2, 1, 0x245462); break; case 6: box(40, 19, 3, 1, 0x242252); break; case 10: box(43, 23, 3, 1, 0x8e334f); break; case 12: box(42, 21, 2, 1, 0xa03228); break; case 13: box(42, 25, 3, 1, b); break; case 15: box(42, 22, 2, 1, 0x943721); break; }
  int ex = 29 + r - 6, ey = 20 - (i == 9 ? 2 : 0);
  Species.Eye(img, i, ex + 1, ey + 1, false); if (gone) { box(ex, ey, 3, 3, 0xffffff); for (int j = 0; j < 3; j++) { box(ex + j, ey + j, 1, 1, ink); box(ex + j, ey + 2 - j, 1, 1, ink); } }
  for (int j = 0; j < 6; j++) { int y = 23 + j * (stroke + 1) / 3; box(30 - j, y, 1, 3, b); box(30 - j, y, 1, 1, c); }
  return img;
 }

 public static Pix DetailPose(int i, int stroke, bool gone) {
  int state = gone ? 1 : 0; var ready = detailed[i, stroke + 1, state]; if (ready != null) return ready;
  var src = Pose(i, 0, stroke, gone); var img = new Pix(104, 88);
  int eyeX = i < 4 ? 0 : 2 * (29 + Species.Patterns[i - 4, 0] - 6) + 2, eyeY = i < 4 ? 0 : (i == 9 ? 38 : 42);
  if (i < 4) { var lines = Pets[i]; for (int y = 0; y < lines.Length; y++) { int col = lines[y].IndexOf((char)107); if (col >= 0) { eyeX = col * 4 + 3; eyeY = (22 - lines.Length + 2 * y) * 2 + 3; break; } } }
  int radius = i < 4 ? new[] { 15, 16, 11, 15 }[i] : Species.Patterns[i - 4, 1] * 2;
  for (int y = 0; y < 88; y++) for (int x = 0; x < 104; x++) {
   int u = x / 2, v = y / 2; int a = src.GetAlpha(u, v); if (a == 0) continue; int col = src.GetRgb(u, v);
   if (Pix.R(col) + Pix.G(col) + Pix.B(col) < 134) { img.Set(x, y, col, a); continue; }
   int delta = 0;
   if (x < 28) {
    double ray = Math.Atan2(y - 44, 31 - x); int stripe = (int)Math.Floor(24 + ray * (i == 6 ? 10 : 7));
    delta = stripe % 3 == 0 ? 19 : stripe % 3 == 1 ? -13 : 0;
    if (i == 5 && x < 17 && (x - 11) * (x - 11) + (y % 12 - 6) * (y % 12 - 6) < 7) col = 0xffce58;
   } else if (x < eyeX - 6 && Math.Abs(y - 44) < radius) {
    int step = i == 9 ? 8 : i == 8 ? 5 : 6; int row = (y + 2) / 4; int q = (x + ((row & 1) * step / 2)) % step;
    int arc = (y + 2) % 4 + (q == 0 || q == step - 1 ? 1 : 0);
    delta = (44 - y) * 11 / radius;
    if (arc == 3) delta -= i == 9 ? 25 : 10;
    if (arc == 1 && q > 0 && q < step / 2) delta += i == 9 ? 34 : 16;
    if (y > 44 + radius / 2) delta += 12;
    if (i == 10 && ((x * 17 + y * 13) % 59 == 0)) col = 0xc2fff1;
   } else if (Math.Abs(y - 44) >= radius) delta = (x + y / 3) % 5 == 0 ? 25 : -6;
   if (v > 0 && y % 2 == 0 && src.GetAlpha(u, v - 1) == 0) delta = 32;
   img.Set(x, y, Pix.Light(col, delta), a);
  }
  if (i == 14) { eyeX = 73; eyeY = 39; }
  if (!gone && eyeX > 0) {
   Species.Eye(img, i, eyeX, eyeY, true);
   for (int k = 0; k < 7; k++) { int xx = eyeX - 10 + Math.Abs(3 - k) / 2, yy = eyeY + 2 + k; if (img.GetAlpha(xx, yy) > 0) img.Set(xx, yy, Pix.Light(img.GetRgb(xx, yy), -26)); }
  }
  detailed[i, stroke + 1, state] = img; return img;
 }

 // Small-window sprite: the 52x44 pose downsampled (or upscaled) to the window's pixel size, cached per look.
 // Below 21 px wide the first four kinds fall back to hand-drawn silhouettes.
 public static Pix FishImage(int i, int w, int h, bool left, bool upsideDown, double beat, Look look) {
  if (i >= 4 || w >= 21) {
   int ww = (int)Math.Round(w * (i < 4 ? 1.10 : 1.06) * Species.Sizes[i] * look.Scale), hh = (int)Math.Round(ww * 44.0 / 52);
   int bend = upsideDown ? 0 : (int)Math.Round(2 * Math.Sin(beat));
   int slot = (left ? 1 : 0) + (upsideDown ? 2 : 0) + 4 * (bend + 3);
   var result = look.Mini[slot]; if (result != null && result.W == ww) return result;
   result = new Pix(ww, hh); var source = look.Apply(Pose(i, 0, Math.Sign(bend), upsideDown), i);
   for (int xx = 0; xx < ww; xx++) for (int yy = 0; yy < hh; yy++) {
    int ax = (2 * xx + 1) * 52 / (2 * ww), ay = (2 * yy + 1) * 44 / (2 * hh); if (ax < 16) ay -= bend * (16 - ax) / 8;
    if (ay >= 0 && ay < 44) { int si = (ay * 52 + ax) * 4; if (source.Px[si + 3] != 0) { int di = (yy * ww + xx) * 4; result.Px[di] = source.Px[si]; result.Px[di + 1] = source.Px[si + 1]; result.Px[di + 2] = source.Px[si + 2]; result.Px[di + 3] = source.Px[si + 3]; } }
   }
   if (left) result.FlipX(); if (upsideDown) result.FlipY(); return look.Mini[slot] = result;
  }
  var rows = w < 21 ? Tiny[i] : Pets[i];
  var palette = Hues[i]; int cols = 0; foreach (var line in rows) cols = Math.Max(cols, line.Length);
  double scale = w < 21 ? w / 12.0 * look.Scale : w / 16.0 * .72;
  int width = (int)Math.Round(cols * scale), height = (int)Math.Round(rows.Length * scale);
  int amp = Math.Max(1, (int)Math.Round(w / 17.0));
  int swing = upsideDown ? 0 : (int)Math.Round(amp * Math.Sin(beat + i * 1.7));
  int key = (left ? 1 : 0) + (upsideDown ? 2 : 0) + 4 * (swing + 3);
  var img = look.Mini[key]; if (img != null && img.W == width && img.H == height + 2 * amp) return img;
  img = new Pix(width, height + 2 * amp);
  int eyeX = -1, eyeY = -1;
  for (int y = 0; y < height; y++) {
   string row = rows[(2 * y + 1) * rows.Length / (2 * height)];
   for (int x = 0; x < width; x++) {
    int sx = (2 * x + 1) * cols / (2 * width); if (sx >= row.Length || row[sx] == ' ') continue;
    char ch = row[sx]; int index = "#abhws".IndexOf(ch);
    int dy = (int)Math.Round(swing * Math.Max(0, 1 - sx / (cols * .26)));
    img.Set(x, y + amp + dy, index < 0 ? (w < 21 ? 0x20192f : palette[1]) : palette[index]);
    if (ch == 'k' && eyeX < 0) { eyeX = x; eyeY = y + amp; }
   }
  }
  if (eyeX >= 0) {
   int r = Math.Max(1, (int)Math.Round(scale));
   if (upsideDown) { img.Rect(eyeX - 1, eyeY - 1, 2 * r + 1, 2 * r + 1, palette[4]); img.Line(eyeX - 1, eyeY - 1, eyeX + r, eyeY + r, 0); img.Line(eyeX + r, eyeY - 1, eyeX - 1, eyeY + r, 0); }
   else if (w >= 21) Species.Eye(img, i, eyeX, eyeY, false);
  }
  if (left) img.FlipX(); if (upsideDown) img.FlipY();
  look.TintTiny(img); look.Mini[key] = img; return img;
 }

 // Arowana: 216 pixels from tail edge to barbels, built once per swimming phase.
 public static Pix Arowana(int phase) {
  if (gold[phase] != null) return gold[phase]; var img = new Pix(216, 56);
  Action<int, int[]> fill = (color, q) => img.Poly(color, q);
  Action<int, int, int, int, int> line = (x1, y1, x2, y2, color) => img.Line(x1, y1, x2, y2, color);
  int pale = 0xffefbd, umber = 0x766451, ink = 0x40343a;
  for (int x = 0; x < 43; x++) {
   int h = (int)Math.Round(x < 15 ? 21 * Math.Sqrt(1 - Math.Pow((15 - x) / 15.0, 2)) : 21 - 14 * Math.Pow((x - 15) / 28.0, 1.45));
   for (int y = -h; y <= h; y++) { int ray = (int)Math.Round(Math.Atan2(y, 44 - x) * 74); img.Set(x, 27 + y, Pix.Light(Pix.Rgb(0, 0, 0) | (y < -9 ? 0x998b87 : y < 0 ? 0xc9a78b : 0xd79672), Math.Abs(y) == h ? 24 : ray % 6 == 0 ? -28 : ray % 6 == 1 ? 17 : 0)); }
  }
  fill(0x776f74, new[] { 39, 21, 30, 8, 29, 3, 36, 1, 52, 1, 66, 4, 80, 12, 72, 16 });
  for (int i = 0; i < 18; i++) { int x = 30 + i * 2; line(x, 2 + Math.Max(0, i - 10) / 2, x + 10, 19, 0xbab2a6); }
  fill(0x98725e, new[] { 36, 32, 24, 43, 27, 48, 41, 53, 67, 55, 88, 49, 100, 42 });
  for (int i = 0; i < 25; i++) { int x = 26 + 2 * i; line(x, Math.Min(54, 46 + i) - Math.Max(0, i - 20) / 2, x + 14, 33 + i / 3, i % 2 == 0 ? 0xe9bd93 : 0xcd9978); }
  int[] tones = { 0x867276, 0xb09287, 0xc7a575, 0xd2b67d, 0xdac78d, 0xe6d7ab };
  for (int x = 30; x <= 174; x++) {
   double u = (x - 30) / 144.0; int top = (int)Math.Round(8 + 12 * Math.Exp(-u * 12) + 6 * u * u), bottom = (int)Math.Round(46 - 13 * Math.Exp(-u * 10) - 6 * u * u);
   for (int y = top; y <= bottom; y++) {
    double v = (y - top) / (double)(bottom - top); int row = Math.Min(5, (int)(v * 6)); double col = (x - 50) / (x < 50 ? 6.0 : 10.0) + row % 2 * .5;
    double dx = col - Math.Floor(col) - .5, arc = v * 6 - row + 1.45 * dx * dx;
    int tint = row == 1 && x > 70 && x < 146 ? 0xb39a9e : tones[row]; int shade = arc > .93 && arc < 1.11 ? 32 : arc >= 1.11 ? -12 : Math.Abs(dx) > .42 ? 22 : arc < .25 ? -9 : 3;
    img.Set(x, y, Pix.Light(tint, y == top ? -20 : y == bottom ? 17 : shade));
   }
  }
  int fin = phase == 9 ? 0 : (int)Math.Round(2 * Math.Sin((phase - 1) * Math.PI / 4));
  fill(0xbca987, new[] { 112, 43, 90, 47 + fin, 94, 50 + fin, 90, 53 + fin, 106, 50 + fin, 117, 43 }); line(92, 49 + fin, 111, 44, pale); line(96, 52 + fin, 114, 44, pale);
  fill(0x756253, new[] { 162, 12, 178, 13, 191, 17, 200, 19, 205, 17, 204, 22, 198, 28, 184, 36, 164, 41, 157, 37 });
  fill(0xc3a36e, new[] { 162, 14, 177, 14, 191, 18, 201, 20, 196, 25, 177, 35, 159, 39, 157, 26 });
  fill(0xe6cf91, new[] { 160, 24, 169, 16, 178, 17, 173, 28, 183, 34, 162, 39 }); fill(0xf0e2b8, new[] { 160, 38, 185, 31, 199, 25, 193, 31, 178, 37, 164, 41 });
  line(165, 14, 179, 15, 0x9c805c); line(174, 18, 170, 30, pale); line(170, 30, 176, 35, 0xab905f);
  fill(0x655042, new[] { 181, 30, 198, 23, 204, 17, 204, 21, 196, 27 }); fill(0xf2dea4, new[] { 181, 32, 198, 25, 205, 18, 203, 23, 196, 28 });
  line(190, 17, 200, 20, 0x66554a); line(199, 20, 200, 20, ink);
  if (phase == 9) { line(185, 19, 191, 25, ink); line(191, 19, 185, 25, ink); } else {
   for (int y = -4; y <= 4; y++) for (int x = -4; x <= 4; x++) { int rr = x * x + y * y; if (rr <= 17) img.Set(188 + x, 22 + y, rr > 13 ? umber : rr > 8 ? 0xe8d298 : ink); } line(186, 20, 187, 20, 0xfff6dc);
  }
  fill(0x867263, new[] { 160, 35, 145, 31, 116, 25 + fin, 128, 30 + fin, 150, 36, 160, 37 }); line(119, 26 + fin, 158, 36, pale); line(128, 27 + fin, 155, 34, 0x574845);
  if (phase == 0 || phase == 9) { line(203, 18, 215, 16, pale); line(203, 19, 214, 19, 0xcab17d); line(162, 16, 157, 29, umber); line(157, 29, 160, 36, umber); }
  return gold[phase] = img;
 }
}

// Wallpaper only: warp the fin tips in the detailed sprite, leaving the body anchored.
public sealed class Veil {
 readonly Pix output;
 readonly int[][] original = new int[3][];
 readonly int[] pixels = new int[104 * 88];
 readonly int[] shift = new int[88];
 readonly int species;
 readonly double strength, rate;
 public Veil(int id) { species = id; strength = id == 6 ? 5.8 : id == 4 ? 4.6 : id == 5 ? 3.6 : 3.1; rate = id == 6 ? .069 : id == 5 ? .092 : id == 4 ? .061 : .054; output = new Pix(104, 88); }
 public void Release() { }
 static int Argb(Pix src, int x, int y) { int i = (y * src.W + x) * 4; return (src.Px[i + 3] << 24) | (src.Px[i] << 16) | (src.Px[i + 1] << 8) | src.Px[i + 2]; }
 public Pix Flow(Pix src, int stroke, double time, double beat, double drive) {
  int slot = stroke + 1; int[] data = original[slot];
  if (data == null) { data = original[slot] = new int[pixels.Length]; for (int y = 0; y < 88; y++) for (int x = 0; x < 104; x++) data[y * 104 + x] = Argb(src, x, y); }
  int root = species == 3 ? 23 : species == 5 ? 37 : species == 6 ? 36 : 33;
  double phase = time * rate + species * 1.31, amp = strength * (.85 + .24 * drive);
  for (int y = 0; y < 88; y++) {
   double r = Math.Max(0, Math.Abs(y - 44) - (species == 3 ? 13 : 16)) / 28.0;
   shift[y] = (int)Math.Round(r * r * amp * 1.6 * (Math.Sin(phase - 3.5 * r + (y < 44 ? 1.4 : 0)) - .55));
  }
  Array.Copy(data, pixels, data.Length);
  for (int x = 0; x < 74; x++) {
   double u = Math.Max(0, 1.0 - x / (double)root);
   double lag = phase - 3.7 * u;
   double wave = amp * u * (.86 * Math.Sin(lag) + .24 * Math.Sin(beat - 3 * u));
   double spread = amp * u * (.68 * Math.Cos(lag + .4));
   for (int y = 0; y < 88; y++) {
    int xx = x;
    if ((species == 6 || species == 3 || species == 4) && x >= root - 8) { int taper = Math.Max(0, Math.Min(8, Math.Min(x - root + 8, 73 - x))); xx -= shift[y] * taper / 8; }
    int yy = y;
    if (x < root) { double edge = (y - 44) / 32.0; yy -= (int)Math.Round(wave + edge * spread + edge * edge * amp * u * .33 * Math.Sin(lag + edge * 3)); }
    pixels[y * 104 + x] = yy < 0 || yy >= 88 || xx < 0 ? 0 : data[yy * 104 + xx];
   }
  }
  for (int i = 0; i < pixels.Length; i++) { int p = pixels[i]; output.Px[i * 4] = (byte)((p >> 16) & 255); output.Px[i * 4 + 1] = (byte)((p >> 8) & 255); output.Px[i * 4 + 2] = (byte)(p & 255); output.Px[i * 4 + 3] = (byte)((p >> 24) & 255); }
  return output;
 }
}

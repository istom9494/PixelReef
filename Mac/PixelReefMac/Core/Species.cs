using System;

namespace PixelReef.Core;

// Species tables shared by the simulation, the art and the settings pages; the order is the one the fish book shows.
public static class Species {
 public const int N = 16;
 public static readonly double[] Pace = { 1.12, .86, 1.54, .62, .76, 1.25, .82, 1.62, .66, .92, .85, 1.48, 1.27, .73, .79, 1.17 };
 public static readonly double[] Sizes = { 1, 1, 1, 1, 1.07, .77, 1.13, .68, 1.28, 1.72, 1.38, .81, 1, .84, 1.12, .94 };
 // {eye offset, body radius, scale step, main colour, secondary colour, highlight colour} for kinds 4..15.
 public static readonly int[,] Patterns = {
  {14,11,10,0xff8a17,0xc03913,0xffdc62},{13,5,12,0x48d4ca,0x243477,0xff8360},
  {14,7,15,0x2166ce,0x432289,0xf04468},{16,4,5,0x156ea8,0xd12b4b,0x4bfff3},
  {16,16,6,0x16acae,0xb53547,0xff9d41},{18,6,6,0xe2ae55,0x874234,0xffeda3},
  {16,11,8,0xfa6076,0x892d67,0x88e6d2},{17,5,6,0xe7d279,0x234270,0xc0eaf3},
  {14,6,7,0xff5837,0x972137,0xffb541},{15,7,6,0xd9b682,0x473549,0xffefd1},
  {14,13,8,0xff652a,0xc52735,0xffbe5c},{14,10,8,0xffb146,0x282438,0xff6a32}};
 public static readonly string[] Gaze = {
  ".iii./ihppp/ipppp/.ppp.","..iii/.pphp/pppp./.ii..",".ipp/ppp.","..ii/.php/.ppp/..p.",
  ".iiii./ihpppi/ippppi/.pppp.",".ip/php/.p.","...ii/.ippp/pppp./ii...","ipp/.pp",
  ".iiii/ipppp/ipppi/.iii.","iiiiii/.pphpp/..ppp.","..iiii/ippppi/.pppp./..ii..",".ipp/ppp/..i",
  "..ii/.ppp/ppi.",".iii/ippp/.pp.","..iii/.hppp/ippp./.ii..","..i./.ppp/ipp./.p.."};
 public static readonly int[] Iris = { 0xb8602f, 0x995858, 0x357393, 0x995e25, 0xb15521, 0x276575, 0x395497, 0x207e91, 0xb13938, 0x925e29, 0xb03252, 0x416077, 0xa03d32, 0x705546, 0xb64522, 0x94512a };
 // Days each kind survives without food: small schoolers burn fast, goldfish and arowana hold out for over a week.
 public static readonly int[] Survival = { 5, 7, 3, 5, 8, 3, 6, 3, 3, 7, 5, 4, 4, 5, 5, 4 };
 public static readonly string[] Names = { "橙白小丑鱼", "红白锦鲤", "蓝色灯鱼", "金色神仙鱼", "金鱼", "孔雀鱼", "泰国斗鱼", "红绿灯鱼", "七彩神仙鱼", "龙鱼", "花罗汉鱼", "斑马鱼", "红箭鱼", "鼠鱼", "血鹦鹉", "虎皮鱼" };
 public static readonly string[] Landscapes = { "苔岩洞窟", "翠峰飞瀑", "紫晶石林", "赤砂遗迹", "沉木森林", "珊瑚花园", "沉船宝藏", "睡莲池塘", "蓝光蘑菇", "灯火鸟居" };
 public static readonly string[] Rims = { "午夜蓝", "胡桃木", "薄荷玻璃", "樱花粉", "奶油黄铜", "铆钉重工", "翠竹清池", "霓虹星轨", "朱红灯笼", "冰晶雪境" };

 public static int Units(int kind) => kind == 2 || kind == 5 || kind == 7 || kind == 11 ? 1 : 2;
 public static string Cost(int kind) => Units(kind) == 1 ? "0.5格" : "1格";
 public static bool Schooling(int kind) => kind == 2 || kind == 7 || kind == 11 || kind == 13 || kind == 15;
 public static string Speed(int kind) => Pace[kind] > 1.35 ? "快速" : Pace[kind] > 1 ? "中等偏快" : Pace[kind] > .78 ? "中等偏慢" : "舒缓";
 public static long Hunger(int kind) => (long)Survival[kind] * TimeSpan.TicksPerDay;
 public static string Span { get { int lo = 99, hi = 0; foreach (int d in Survival) { lo = Math.Min(lo, d); hi = Math.Max(hi, d); } return lo == hi ? lo + " 天" : lo + "～" + hi + " 天"; } }
 public const int CapacityUnits = 20; // one unit is half a slot
 public const long Arowana = 9;

 public static void Eye(Pix pen, int id, int cx, int cy, bool high) {
  string[] rows = Gaze[id].Split('/'); int step = high ? 1 : 2;
  int width = (rows[0].Length + step - 1) / step, height = (rows.Length + step - 1) / step;
  for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) {
   int v = Math.Min(rows.Length - 1, y * step + step / 2), u = Math.Min(rows[v].Length - 1, x * step + step / 2); char ch = rows[v][u];
   if (!high && x == width / 2 && y == height / 2) ch = 'p'; if (ch == '.') continue;
   pen.Rect(cx + x - width / 2, cy + y - height / 2, 1, 1, ch == 'i' ? Iris[id] : ch == 'h' && high ? 0xd7ded6 : 0x222136);
  }
 }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using PixelReef.Core;

namespace PixelReef;

public partial class App : Application {
 public static new App Current => (App)Application.Current;
 public Tank tank;
 public Scene scene;
 public TankWindow tankWindow;
 public TrayIcon tray;
 public NativeMenu menu;
 public NativeMenuItem passItem;
 public NativeMenuItem[] sizeItems;
 public SettingsWindow prefs;
 public bool through;
 readonly Stopwatch elapsed = new Stopwatch();
 DispatcherTimer clock; double previous;

 public bool Animating { get { return tankWindow != null && tankWindow.IsVisible; } }

 public override void Initialize() { AvaloniaXamlLoader.Load(this); }

 public override void OnFrameworkInitializationCompleted() {
  if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) {
   AppDomain.CurrentDomain.UnhandledException += (s, e) => Log("unhandled: " + e.ExceptionObject);
   System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (s, e) => Log("task: " + e.Exception);
   Dispatcher.UIThread.UnhandledException += (s, e) => { Log("dispatcher: " + e.Exception); e.Handled = true; };
   desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
   tank = new Tank(); tank.Load(); scene = new Scene(tank); scene.Scenery();
   tankWindow = new TankWindow(); tankWindow.Show();
   BuildTray();
   clock = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(15), IsEnabled = true }; clock.Tick += Tick; elapsed.Start();
   if (Program.Args.Contains("--render")) { RenderProbe(Program.Args.SkipWhile(a => a != "--render").Skip(1).DefaultIfEmpty(Path.GetTempPath()).First()); // fallthrough: the windows show briefly, then quit below
    Dispatcher.UIThread.Post(() => (ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown()); return; }
   if (Program.Args.Contains("--settings")) Dispatcher.UIThread.Post(() => Options());
   if (Program.Args.Contains("--shot")) { var shotArgs = Program.Args.SkipWhile(a => a != "--shot").Skip(1).ToArray(); string file = shotArgs.Length > 0 ? shotArgs[0] : Path.Combine(Path.GetTempPath(), "prefs.png"); int page = shotArgs.Length > 1 && int.TryParse(shotArgs[1], out var pg) ? pg : -1; Dispatcher.UIThread.Post(() => Options()); bool switched = false; var t = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(1200) }; t.Tick += (s, e) => { if (!switched) { switched = true; if (page >= 0) prefs.ShowPage(page); t.Interval = TimeSpan.FromMilliseconds(1200); return; } t.Stop(); try { if (page == -2) { using var stream2 = File.Create(file); tankWindow.view.InvalidateVisual(); tankWindow.UpdateLayout(); var rtb2 = new RenderTargetBitmap(new PixelSize(984, 624), new Vector(192, 192)); rtb2.Render(tankWindow); rtb2.Save(stream2); ResizeTank(50); ResizeTank(100); File.WriteAllText(file + ".txt", tankWindow.Bounds + " pos=" + tankWindow.Position + " scaling=" + tankWindow.RenderScaling + " screenscale=" + ScreenScale + " view=" + tankWindow.view.Bounds + " checked=" + string.Join(",", sizeItems.Select(i => i.IsChecked))); } else { using var stream = File.Create(file); var rtb = new RenderTargetBitmap(new PixelSize((int)prefs.Bounds.Width * 2, (int)prefs.Bounds.Height * 2), new Vector(192, 192)); rtb.Render(prefs); rtb.Save(stream); } } catch (Exception ex) { File.WriteAllText(file + ".err", ex.ToString()); } (ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown(); }; t.Start(); }
  }
  base.OnFrameworkInitializationCompleted();
 }

 // Anything that goes wrong on the UI thread is written to crash.log next to the saves instead of killing the pet.
 public static void Log(string text) { try { File.AppendAllText(Path.Combine(Tank.DataDir, "crash.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + text + Environment.NewLine + Environment.NewLine); } catch { } }
 void Tick(object sender, EventArgs e) {
  try {
   double now = elapsed.Elapsed.TotalSeconds; double dt = Math.Min(.05, now - previous); previous = now;
   tank.Animating = Animating;
   if (dt > 0) tank.Step(dt * 30);
   if (tankWindow.IsVisible) tankWindow.view.InvalidateVisual();
  } catch (Exception ex) { Log("tick: " + ex); }
 }

 // ---- windows --------------------------------------------------------------------------------------
 public void ToggleTank() {
  if (tankWindow.IsVisible) { tankWindow.view.Hidden = false; tankWindow.Hide(); }
  else { tankWindow.Show(); if (!through) tankWindow.Activate(); tankWindow.view.InvalidateVisual(); }
 }
 public void ToggleThrough() { through = !through; Native.SetClickThrough(tankWindow, through); if (passItem != null) passItem.IsChecked = through; }
 // The tank is sized in points (492x312 at 100%); a Retina screen draws it with twice the pixels, still crisp.
 // Positions are device pixels, so the screen's scale factor — not the window's, which can still read 1 right
 // after opening — converts between the two. Resizing keeps the bottom-right corner where it was.
 double ScreenScale => tankWindow.Screens.Primary?.Scaling ?? 1;
 public void ResizeTank(int n) {
  tank.percent = Math.Max(25, Math.Min(100, n));
  double w = 492 * tank.percent / 100.0, h = 312 * tank.percent / 100.0;
  var scale = ScreenScale; var area = tankWindow.Screens.Primary.WorkingArea;
  var old = new PixelRect(tankWindow.Position, new PixelSize((int)(tankWindow.Width * scale), (int)(tankWindow.Height * scale)));
  int right = Math.Max(area.X, Math.Min(old.Right, area.Right)), bottom = Math.Max(area.Y, Math.Min(old.Bottom, area.Bottom));
  tankWindow.Width = w; tankWindow.Height = h;
  tankWindow.Position = new PixelPoint(right - (int)(w * scale), bottom - (int)(h * scale));
  tankWindow.view.InvalidateVisual();
  if (sizeItems != null) foreach (var item in sizeItems) if (item.Header is string header) item.IsChecked = int.Parse(header.TrimEnd('%')) == tank.percent;
 }
 public void ResetPosition() { var area = tankWindow.Screens.Primary.WorkingArea; var scale = ScreenScale; tankWindow.Position = new PixelPoint(area.Right - (int)(tankWindow.Width * scale) - 24, area.Bottom - (int)(tankWindow.Height * scale) - 24); }
 public void Options() {
  if (prefs != null) { if (prefs.WindowState == WindowState.Minimized) prefs.WindowState = WindowState.Normal; prefs.Activate(); return; }
  prefs = new SettingsWindow(); prefs.Closed += (s, e) => prefs = null; prefs.Show(); prefs.Activate();
 }
 public void QuitAll() {
  try { prefs?.Close(); } catch { }
  tray?.Dispose(); tankWindow.Close();
  (ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();
 }

 // ---- tray -----------------------------------------------------------------------------------------
 public static Bitmap MakeIcon() {
  var sprite = FishArt.Sprite(0xff9932, 0xde4734); var img = new Pix(64, 64); img.Clear(unchecked((int)0xFF137F9E));
  img.Blit(sprite, 0, 12, 64, 40, 0, 0, 16, 10);
  return PixBitmap.ToBitmap(img);
 }
 void BuildTray() {
  var icon = MakeIcon();
  menu = new NativeMenu();
  menu.Items.Add(new NativeMenuItem("显示/隐藏") { Command = new RelayCommand(ToggleTank) });
  var size = new NativeMenuItem("大小"); var sizeMenu = new NativeMenu(); size.Menu = sizeMenu;
  sizeItems = new NativeMenuItem[4];
  foreach (int p in new[] { 25, 50, 75, 100 }) { int percent = p; var item = new NativeMenuItem(p + "%") { Command = new RelayCommand(() => ResizeTank(percent)), IsChecked = p == tank.percent, ToggleType = NativeMenuItemToggleType.Radio }; sizeItems[p / 25 - 1] = item; sizeMenu.Items.Add(item); }
  menu.Items.Add(size);
  passItem = new NativeMenuItem("切换穿透模式") { Command = new RelayCommand(ToggleThrough), ToggleType = NativeMenuItemToggleType.CheckBox }; menu.Items.Add(passItem);
  menu.Items.Add(new NativeMenuItem("重置鱼缸位置") { Command = new RelayCommand(ResetPosition) });
  menu.Items.Add(new NativeMenuItem("设置") { Command = new RelayCommand(Options) });
  menu.Items.Add(new NativeMenuItem("退出 PixelReef") { Command = new RelayCommand(QuitAll) });
  tray = new TrayIcon { Icon = new WindowIcon(icon), ToolTipText = "PixelReef", Menu = menu };
 }

// Offline render of the tank, the wallpaper and the galleries, for comparing against the Windows build.
void RenderProbe(string folder) {
 Directory.CreateDirectory(folder);
 for (int i = 0; i < 120; i++) tank.Step(1);
 void Save(Pix p, string name) { using var s = File.Create(Path.Combine(folder, name)); PixBitmap.ToBitmap(p).Save(s); }
 Save(scene.ComposeSmall(492, 312, false, 0, 0), "small.png");
 Save(scene.ComposeSmall(984, 624, true, 245, 156), "small-200-cursor.png");
 Save(scene.ComposeWallpaper(1280, 800), "wallpaper.png");
 tank.wallpaper = true; for (int i = 0; i < 60; i++) tank.Step(1); Save(scene.ComposeWallpaper(1280, 800), "wallpaper-drift.png"); tank.wallpaper = false;
 var sheet = new Pix(164 * 5, 104 * 4); for (int i = 0; i < 10; i++) { sheet.Blit(scene.GalleryCard(true, i), (i % 5) * 164, (i / 5) * 104); sheet.Blit(scene.GalleryCard(false, i), (i % 5) * 164, 208 + (i / 5) * 104); } Save(sheet, "gallery.png");
 var book = new Pix(120 * 8, 100 * 2);
 for (int i = 0; i < Species.N; i++) {
  var look = new Look(1, i); Pix pix;
  if (i == 9) { pix = new Pix(240, 62); pix.Blit(look.Apply(FishArt.Arowana(0), 9), 0, 0, 240, 62, 0, 0, 216, 56); book.Blit(pix, (i % 8) * 120 + 2, (i / 8) * 100, 120, 31, 0, 0, 240, 62); }
  else { pix = new Pix(104, 88); pix.Blit(look.Apply(FishArt.Pose(i, 0, 0, false), i), 0, 0, 104, 88, 0, 0, 52, 44); book.Blit(pix, (i % 8) * 120 + 8, (i / 8) * 100 + 6); }
 }
 Save(book, "book.png");
 // Logic check: feed, eat, starve, net out through the animated scoops, and bury.
 var log = new List<string>();
 tank.Animating = true; tank.fish.Clear(); tank.food.Clear(); tank.ghosts.Clear();
 tank.AddMany(2, new[] { "甲", "乙" }); tank.AddMany(9, new string[] { "" });
 log.Add("added: fish=" + tank.fish.Count + " units=" + tank.UsedUnits);
 tank.Drop(80); log.Add("after drop: food=" + tank.food.Count);
 for (int i = 0; i < 400; i++) tank.Step(1); log.Add("after 400 steps: food=" + tank.food.Count);
 var two = tank.fish.FindAll(p => p.Kind == 2); tank.Schedule(two); int n = 0; while (tank.scoop != null && n < 2000) { tank.Step(1); n++; } log.Add("batch scoop: steps=" + n + " fish=" + tank.fish.Count);
 var dragon = tank.fish[0]; tank.Schedule(new List<Fish> { dragon }); n = 0; while (tank.scoop != null && n < 2000) { tank.Step(1); n++; } log.Add("hook scoop: steps=" + n + " fish=" + tank.fish.Count);
 tank.AddMany(2, new[] { "丙" }); tank.fed = DateTime.UtcNow.Ticks - Species.Hunger(2) - TimeSpan.TicksPerHour; tank.fish[0].Since = tank.fed; tank.Expire(); log.Add("starved: lost=" + tank.fish[0].Lost);
 tank.Schedule(new List<Fish> { tank.fish[0] }); n = 0; while (tank.scoop != null && n < 2000) { tank.Step(1); n++; } log.Add("corpse net: steps=" + n + " fish=" + tank.fish.Count + " grave=" + tank.ghosts.Count);
 File.WriteAllLines(Path.Combine(folder, "selftest.txt"), log);
 // App icon sources: the clownfish sprite, nearest-scaled to every size the icns needs.
 var tile = new Pix(64, 64); tile.Clear(unchecked((int)0xFF137F9E)); tile.Blit(FishArt.Sprite(0xff9932, 0xde4734), 0, 12, 64, 40, 0, 0, 16, 10);
 foreach (int size in new[] { 16, 32, 64, 128, 256, 512, 1024 }) { var p = new Pix(size, size); p.Blit(tile, 0, 0, size, size, 0, 0, 64, 64); Save(p, "icon" + size + ".png"); }
}
}

// Minimal ICommand so menu items and buttons share the same handlers.
public sealed class RelayCommand : System.Windows.Input.ICommand {
 readonly Action run; public RelayCommand(Action a) { run = a; }
 public bool CanExecute(object p) => true;
 public void Execute(object p) => run();
 public event EventHandler CanExecuteChanged { add { } remove { } }
}

// Pix buffers to Avalonia bitmaps: RGBA straight alpha in, BGRA premultiplied out.
public static class PixBitmap {
 public static unsafe void Copy(Pix src, WriteableBitmap dst) {
  using (var fb = dst.Lock()) {
   byte* d = (byte*)fb.Address; int stride = fb.RowBytes;
   for (int y = 0; y < src.H && y < dst.PixelSize.Height; y++) {
    byte* row = d + y * stride; int si = y * src.W * 4;
    for (int x = 0; x < src.W && x < dst.PixelSize.Width; x++, si += 4) {
     int a = src.Px[si + 3]; if (a == 0) { row[0] = row[1] = row[2] = row[3] = 0; row += 4; continue; }
     row[0] = (byte)(src.Px[si + 2] * a / 255); row[1] = (byte)(src.Px[si + 1] * a / 255); row[2] = (byte)(src.Px[si] * a / 255); row[3] = (byte)a; row += 4;
    }
   }
  }
 }
 public static WriteableBitmap ToBitmap(Pix src, double dpi = 96) {
  var bmp = new WriteableBitmap(new PixelSize(src.W, src.H), new Vector(dpi, dpi), PixelFormat.Bgra8888, AlphaFormat.Premul); Copy(src, bmp); return bmp;
 }
 // Nearest-neighbour scaled copy, for portraits and gallery cards.
 public static WriteableBitmap Scaled(Pix src, int w, int h) { var tmp = new Pix(w, h); tmp.Blit(src, 0, 0, w, h, 0, 0, src.W, src.H); return ToBitmap(tmp); }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using PixelReef.Core;

namespace PixelReef;

// The settings book: a dark sidebar of tabs and seven pages, mirroring the WinForms window page for page.
public partial class SettingsWindow : Window {
 readonly App app = App.Current;
 readonly static string[] Titles = { "通用", "鱼图鉴", "造景", "鱼缸", "权限", "缸中鱼", "鱼冢" };
 readonly Button[] tabButtons = new Button[7];
 readonly Panel[] pagePanels = new Panel[7];
 readonly DispatcherTimer watch;
 readonly Dictionary<(Look, bool), Bitmap> portraits = new Dictionary<(Look, bool), Bitmap>();

 // page 0
 TextBlock status, caption, glassText; CheckBox pin; Slider scale, opacity; CheckBox[] layers;
 // page 4
 CheckBox small, startup;
 // page 5
 TextBlock summary, note; UniformGrid cards; Button add, net;
 // page 6
 TextBlock graveSummary, graveEmpty; UniformGrid graves;

 public SettingsWindow() {
  InitializeComponent();
  var work = Screens.Primary.WorkingArea; double ws = work.Width / Screens.Primary.Scaling, hs = work.Height / Screens.Primary.Scaling;
  Width = Math.Min(980, ws * 0.9); Height = Math.Min(680, hs * 0.9);
  for (int i = 0; i < 7; i++) { tabButtons[i] = MakeTab(i); pagePanels[i] = new Panel { Name = "page" + i, IsVisible = i == 0 }; pages.Children.Add(pagePanels[i]); }
  // Sidebar order: 通用, 缸中鱼, 鱼冢, then the rest, as in the Windows build.
  foreach (int i in new[] { 0, 5, 6, 1, 2, 3, 4 }) tabs.Children.Add(tabButtons[i]);
  BuildGeneral(); BuildBook(); BuildGallery(2, true); BuildGallery(3, false); BuildPermissions(); BuildFish(); BuildGrave();
  exit.Click += (s, e) => app.QuitAll();
  Select(0);
  watch = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(800), IsEnabled = true }; watch.Tick += (s, e) => Sync(); Sync();
 }

 Button MakeTab(int i) {
  var b = new Button { Content = Titles[i], Classes = { "tab" }, HorizontalAlignment = HorizontalAlignment.Stretch, Tag = i };
  b.Click += (s, e) => Select((int)b.Tag!); return b;
 }
 public void ShowPage(int id) => Select(id);
 void Select(int id) {
  for (int j = 0; j < 7; j++) { pagePanels[j].IsVisible = j == id; tabButtons[j].Classes.Set("active", j == id); }
  if (id == 5) SyncFish(); if (id == 6) SyncGrave();
 }

 // ---- shared helpers ---------------------------------------------------------------------------------
 static TextBlock Text(string s, double size = 14, string cls = null) { var t = new TextBlock { Text = s, FontSize = size, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap }; if (cls != null) t.Classes.Add(cls); return t; }
 static SolidColorBrush Brush(string hex) => new SolidColorBrush(Color.Parse(hex));
 Grid Page(int index) {
  var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,*") }; pagePanels[index].Children.Add(grid);
  grid.Children.Add(Text(Titles[index], 18, "title"));
  var body = new Grid { Margin = new Thickness(0, 14, 0, 0) }; Grid.SetRow(body, 1); grid.Children.Add(body); return body;
 }
 static ScrollViewer Scroller(Panel content) { return new ScrollViewer { Content = content, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; }
 static UniformGrid CardGrid(int minCard, int gap) {
  var ug = new UniformGrid { Margin = new Thickness(0, 0, gap, 0) };
  ug.SizeChanged += (s, e) => ug.Columns = Math.Max(2, Math.Min(5, ((int)e.NewSize.Width + gap) / minCard));
  return ug;
 }
 public Bitmap Portrait(int kind, Look look, bool gone) {
  var key = (look, gone); if (portraits.TryGetValue(key, out var bmp)) return bmp;
  Pix pix; int w, h;
  if (kind == 9) { w = 240; h = 62; pix = new Pix(w, h); pix.Blit(look.Apply(FishArt.Arowana(gone ? 9 : 0), 9), 0, 0, w, h, 0, 0, 216, 56); }
  else { double z = Math.Min(1.10, Species.Sizes[kind]) * look.Scale; w = (int)(104 * z); h = (int)(88 * z); pix = new Pix(w, h); pix.Blit(look.Apply(FishArt.Pose(kind, 0, 0, gone), kind), 0, 0, w, h, 0, 0, 52, 44); }
  bmp = PixBitmap.ToBitmap(pix); portraits[key] = bmp; return bmp;
 }
 static Image Picture(Bitmap bmp, double height) { return new Image { Source = bmp, Height = height, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center }; }

 // ---- page 0: 通用 -------------------------------------------------------------------------------------
 void BuildGeneral() {
  var body = Page(0);
  body.RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto,Auto");
  body.Children.Add(status = Text("", 14, "hint")); status.MinHeight = 70;
  var row1 = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 120 }; Grid.SetRow(row1, 1);
  row1.Children.Add(pin = new CheckBox { Content = "小窗始终置顶", IsChecked = app.tank.topMost }); body.Children.Add(row1);
  var row2 = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 24 }; Grid.SetRow(row2, 2);
  layers = new CheckBox[3]; string[] labels = { "显示气泡", "显示水草", "显示造景" };
  for (int k = 0; k < 3; k++) {
   int id = k; layers[k] = new CheckBox { Content = labels[k], IsChecked = id == 0 ? app.tank.bubbles : id == 1 ? app.tank.plants : app.tank.decor };
   layers[k].IsCheckedChanged += (s, e) => { if (id == 0) app.tank.bubbles = layers[0].IsChecked == true; else if (id == 1) app.tank.plants = layers[1].IsChecked == true; else app.tank.decor = layers[2].IsChecked == true; app.scene.InvalidateScenery(); app.tank.SaveGlass(); };
   row2.Children.Add(layers[k]);
  }
  body.Children.Add(row2);
  var size = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto"), Margin = new Thickness(0, 12, 0, 0) }; Grid.SetRow(size, 3);
  size.Children.Add(caption = Text("")); scale = new Slider { Minimum = 25, Maximum = 100, TickFrequency = 5, IsSnapToTickEnabled = true, Value = app.tank.percent, Margin = new Thickness(0, 6, 0, 0) }; Grid.SetRow(scale, 1); size.Children.Add(scale);
  scale.PropertyChanged += (s, e) => { if (e.Property == RangeBase.ValueProperty) { app.ResizeTank((int)scale.Value); caption.Text = "小窗大小   " + scale.Value + "%"; } };
  caption.Text = "小窗大小   " + app.tank.percent + "%"; body.Children.Add(size);
  var glass = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto") }; Grid.SetRow(glass, 4);
  glass.Children.Add(glassText = Text("")); opacity = new Slider { Minimum = 0, Maximum = 100, TickFrequency = 10, IsSnapToTickEnabled = true, Value = app.tank.glass, Margin = new Thickness(0, 6, 0, 0) }; Grid.SetRow(opacity, 1); glass.Children.Add(opacity);
  var save = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) }; save.Tick += (s, e) => { save.Stop(); app.tank.SaveGlass(); };
  opacity.PropertyChanged += (s, e) => { if (e.Property == RangeBase.ValueProperty) { app.tank.glass = (int)opacity.Value; app.scene.RefreshBacking(); glassText.Text = "小缸后玻璃透明度   " + app.tank.glass + "%"; save.Stop(); save.Start(); } };
  glassText.Text = "小缸后玻璃透明度   " + app.tank.glass + "%"; body.Children.Add(glass);
  pin.IsCheckedChanged += (s, e) => { app.tank.topMost = pin.IsChecked == true; app.tankWindow.Topmost = app.tank.topMost; app.tank.SaveOptions(); };
  Closed += (s, e) => save.Stop();
 }

 // ---- page 1: 鱼图鉴 ----------------------------------------------------------------------------------
 void BuildBook() {
  var body = Page(1); var grid = CardGrid(190, 10); body.Children.Add(Scroller(grid));
  for (int i = 0; i < Species.N; i++) {
   var card = new Border { Classes = { "card" }, MinHeight = 150, Margin = new Thickness(0, 0, 10, 10) };
   var stack = new StackPanel { Spacing = 2 };
   stack.Children.Add(Picture(Portrait(i, new Look(1, i), false), 96));
   stack.Children.Add(new TextBlock { Text = Species.Names[i], FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) });
   stack.Children.Add(new TextBlock { Text = Species.Speed(i) + "  /  " + Species.Cost(i) + "  /  耐饿 " + Species.Survival[i] + " 天", Foreground = Brush("#237673"), FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap });
   card.Child = stack; grid.Children.Add(card);
  }
 }

 // ---- pages 2/3: 造景 and 鱼缸 ------------------------------------------------------------------------
 void BuildGallery(int index, bool rocks) {
  var body = Page(index); body.RowDefinitions = new RowDefinitions("Auto,*");
  body.Children.Add(Text(rocks ? "点击切换小窗造景" : "缸框仅在小窗模式显示", 14, "hint"));
  var grid = new UniformGrid { Margin = new Thickness(0, 0, 10, 0) };
  grid.SizeChanged += (s, e) => grid.Columns = e.NewSize.Width >= 740 ? 5 : 2;
  var scroll = Scroller(grid); scroll.Margin = new Thickness(0, 14, 0, 0); Grid.SetRow(scroll, 1); body.Children.Add(scroll);
  var names = rocks ? Species.Landscapes : Species.Rims;
  for (int i = 0; i < names.Length; i++) {
   int id = i;
   var card = new Button { Padding = new Thickness(0), Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 10, 10), Height = 172, Tag = (rocks, id) };
   card.Click += (s, e) => { Pick(rocks, id); foreach (var b in grid.Children.OfType<Button>()) PaintGalleryCard(b); };
   grid.Children.Add(card); PaintGalleryCard(card);
  }
 }
 void PaintGalleryCard(Button b) {
  var (rocks, id) = ((bool, int))b.Tag!; bool on = (rocks ? app.tank.landscape : app.tank.rim) == id;
  b.BorderBrush = Brush(on ? "#078574" : "#D1E3E4"); b.BorderThickness = new Thickness(on ? 3 : 1); b.CornerRadius = new CornerRadius(2);
  var stack = new StackPanel();
  stack.Children.Add(new Image { Source = PixBitmap.Scaled(app.scene.GalleryCard(rocks, id), 328, 208), Stretch = Stretch.Uniform, Margin = new Thickness(6, 6, 6, 0) });
  stack.Children.Add(new TextBlock { Text = (rocks ? Species.Landscapes : Species.Rims)[id], FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 6) });
  b.Content = stack;
 }
 void Pick(bool rocks, int id) {
  if (rocks) { app.tank.landscape = id; app.scene.InvalidateScenery(); } else app.tank.rim = id;
  app.tank.SaveLook(); app.tankWindow.view.InvalidateVisual();
 }

 // ---- page 4: 权限 -------------------------------------------------------------------------------------
 void BuildPermissions() {
  var body = Page(4); var stack = new StackPanel { Spacing = 12 };
  stack.Children.Add(small = new CheckBox { Content = "允许点击小窗投喂", IsChecked = app.tank.localFood });
  var note = Text("关闭投喂不会暂停耐饿计时，" + Species.Span + "不喂一样会饿死。", 14, "hint"); note.MinHeight = 30; stack.Children.Add(note);
  stack.Children.Add(startup = new CheckBox { Content = "开机自启动", IsChecked = Native.LoginEnabled, Margin = new Thickness(0, 24, 0, 0) });
  body.Children.Add(stack);
  small.IsCheckedChanged += (s, e) => { app.tank.localFood = small.IsChecked == true; if (!app.tank.localFood) app.tankWindow.view.Hidden = false; app.tank.SaveOptions(); };
  startup.IsCheckedChanged += (s, e) => { try { Native.SetLogin(startup.IsChecked == true); } catch (Exception ex) { startup.IsChecked = !startup.IsChecked; ShowError(ex.Message); } };
 }
 void ShowError(string message) {
  var d = new Window { Title = "PixelReef", Width = 380, SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false, Content = new TextBlock { Text = message, Margin = new Thickness(24), TextWrapping = TextWrapping.Wrap } };
  d.ShowDialog(this);
 }

 // ---- page 5: 缸中鱼 -----------------------------------------------------------------------------------
 void BuildFish() {
  var body = Page(5); body.RowDefinitions = new RowDefinitions("Auto,*,Auto,Auto");
  var top = new Grid(); top.Children.Add(summary = new TextBlock { Text = "", Foreground = Brush("#276875"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center }); body.Children.Add(top);
  cards = CardGrid(190, 10); var scroll = Scroller(cards); scroll.Margin = new Thickness(0, 8, 0, 0); Grid.SetRow(scroll, 1); body.Children.Add(scroll);
  var buttons = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), Margin = new Thickness(0, 10, 0, 0) }; Grid.SetRow(buttons, 2);
  add = new Button { Content = "放入鱼缸", Classes = { "primary" }, Margin = new Thickness(0, 0, 8, 0) }; net = new Button { Content = "批量捞出", Margin = new Thickness(8, 0, 0, 0) }; buttons.Children.Add(add); buttons.Children.Add(net); Grid.SetColumn(net, 1); body.Children.Add(buttons);
  note = Text("", 14, "warn"); note.MinHeight = 26; Grid.SetRow(note, 3); body.Children.Add(note);
  for (int j = 0; j < Species.CapacityUnits; j++) {
   var card = new Border { Classes = { "card" }, MinHeight = 190, Margin = new Thickness(0, 0, 10, 10), IsVisible = false };
   var stack = new StackPanel { Spacing = 2 };
   stack.Children.Add(new Image { Height = 96, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center });
   var name = new Button { Classes = { "link" }, HorizontalAlignment = HorizontalAlignment.Stretch, FontSize = 14 }; stack.Children.Add(name);
   stack.Children.Add(new TextBlock { TextAlignment = TextAlignment.Center, FontSize = 13, TextTrimming = TextTrimming.CharacterEllipsis });
   var scoop = new Button { Content = "捞出", Classes = { "danger" }, Margin = new Thickness(0, 6, 0, 0) }; stack.Children.Add(scoop);
   card.Child = stack; cards.Children.Add(card);
   name.Click += (s, e) => { if (card.Tag is Fish member && NameForm(member)) SyncFish(); };
   scoop.Click += (s, e) => { if (card.Tag is Fish member && ConfirmScoop(member)) { app.tank.Schedule(new List<Fish> { member }); SyncFish(); } };
  }
  add.Click += (s, e) => { int kind = AddDialog(); if (kind >= 0) SyncFish(); };
  net.Click += (s, e) => { NetDialog(); SyncFish(); };
 }
 void SyncFish() {
  app.tank.Expire(); var fish = app.tank.fish;
  summary.Text = "容量 " + (app.tank.UsedUnits / 2.0).ToString("0.#") + " / 10   ·   " + fish.Count + " 条";
  var counts = new int[Species.N];
  for (int j = 0; j < Species.CapacityUnits; j++) {
   var card = (Border)cards.Children[j]; Fish p = j < fish.Count ? fish[j] : null;
   card.IsVisible = p != null; if (p == null) { card.Tag = null; continue; }
   card.Tag = p; var stack = (StackPanel)card.Child; var img = (Image)stack.Children[0]; var name = (Button)stack.Children[1]; var status = (TextBlock)stack.Children[2]; var scoop = (Button)stack.Children[3];
   int serial = ++counts[p.Kind]; img.Source = Portrait(p.Kind, p.Look, p.Lost);
   name.Content = (p.Nickname.Length == 0 ? Species.Names[p.Kind] + " #" + serial : p.Nickname) + "  ✎";
   bool group = Species.Schooling(p.Kind) && fish.Exists(q => q != p && q.Kind == p.Kind && !q.Lost);
   long left = Species.Hunger(p.Kind) - (DateTime.UtcNow.Ticks - Math.Max(app.tank.fed, p.Since)); bool busy = app.tank.Scooping(p);
   scoop.IsEnabled = !busy;
   status.Text = (p.Nickname.Length > 0 ? Species.Names[p.Kind] + " · " : "") + (busy ? "捞出中…" : p.Lost ? "已死亡" : (group ? "结群中" : "游动中") + (left < TimeSpan.TicksPerDay ? " · 剩 " + ((left + TimeSpan.TicksPerHour - 1) / TimeSpan.TicksPerHour) + " 小时" : " · 剩 " + ((left + TimeSpan.TicksPerDay - 1) / TimeSpan.TicksPerDay) + " 天"));
   status.Foreground = Brush(busy ? "#276875" : p.Lost || left < TimeSpan.TicksPerDay ? "#B24C44" : "#237673");
  }
  add.IsEnabled = app.tank.UsedUnits < Species.CapacityUnits; net.IsEnabled = fish.Count > 0;
  note.Text = add.IsEnabled ? "" : "鱼缸已满，请先捞出部分鱼";
 }
 public void Sync() {
  status.Text = "上次喂食时间    " + new DateTime(app.tank.fed, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") + "\n各品种耐饿时间不同（" + Species.Span + "），到期不喂食会饿死。\n每条鱼剩余时间见「缸中鱼」，品种期限见「鱼图鉴」。";
  caption.Text = "小窗大小   " + app.tank.percent + "%"; if (Math.Abs(scale.Value - app.tank.percent) > 0.5) scale.Value = app.tank.percent;
  if (pagePanels[5].IsVisible) SyncFish();
  if (pagePanels[6].IsVisible) SyncGrave();
 }

 // ---- page 6: 鱼冢 ------------------------------------------------------------------------------------
 void BuildGrave() {
  var body = Page(6); body.RowDefinitions = new RowDefinitions("Auto,*,Auto");
  var top = new Grid(); top.Children.Add(graveSummary = new TextBlock { Text = "", Foreground = Brush("#276875"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center }); body.Children.Add(top);
  var panel = new Panel(); Grid.SetRow(panel, 1);
  graves = CardGrid(190, 10); graves.Margin = new Thickness(0, 8, 10, 0); panel.Children.Add(Scroller(graves));
  graveEmpty = Text("", 14, "hint"); graveEmpty.HorizontalAlignment = HorizontalAlignment.Center; graveEmpty.VerticalAlignment = VerticalAlignment.Center; graveEmpty.MinHeight = 60; panel.Children.Add(graveEmpty);
  body.Children.Add(panel);
  var n = Text("在缸里饿死、捞出后才安葬在这里；活着捞出的不算", 14, "hint"); n.MinHeight = 26; Grid.SetRow(n, 2); body.Children.Add(n);
 }
 void SyncGrave() {
  graveSummary.Text = "共 " + app.tank.ghosts.Count + " 条";
  graveEmpty.Text = "鱼冢还空着，缸里的小鱼都平平安安"; graveEmpty.IsVisible = app.tank.ghosts.Count == 0;
  var ghosts = app.tank.ghosts;
  while (graves.Children.Count < ghosts.Count) {
   var card = new Border { Classes = { "card" }, MinHeight = 190, Margin = new Thickness(0, 0, 10, 10) };
   var stack = new StackPanel { Spacing = 2 };
   stack.Children.Add(new Image { Height = 96, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center });
   stack.Children.Add(new TextBlock { TextAlignment = TextAlignment.Center, FontSize = 14, Foreground = Brush("#175968"), TextTrimming = TextTrimming.CharacterEllipsis });
   stack.Children.Add(new TextBlock { TextAlignment = TextAlignment.Center, FontSize = 13, Foreground = Brush("#237673") });
   stack.Children.Add(new TextBlock { TextAlignment = TextAlignment.Center, FontSize = 13, Foreground = Brush("#276875") });
   card.Child = stack; graves.Children.Add(card);
  }
  for (int j = 0; j < graves.Children.Count; j++) {
   var card = (Border)graves.Children[j]; Ghost q = j < ghosts.Count ? ghosts[j] : null; card.IsVisible = q != null; if (q == null) continue;
   var stack = (StackPanel)card.Child;
   ((Image)stack.Children[0]).Source = Portrait(q.Kind, q.Look, true);
   int days = (int)TimeSpan.FromTicks(q.Died - q.Since).TotalDays;
   ((TextBlock)stack.Children[1]).Text = q.Nickname.Length > 0 ? q.Nickname : Species.Names[q.Kind] + " #" + (j + 1);
   ((TextBlock)stack.Children[2]).Text = (q.Nickname.Length > 0 ? Species.Names[q.Kind] + " · " : "") + (days < 1 ? "养了不到 1 天" : "养了 " + days + " 天");
   ((TextBlock)stack.Children[3]).Text = new DateTime(q.Died, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd") + " 去世";
  }
 }

 // ---- dialogs -----------------------------------------------------------------------------------------
 Window Dialog(string title, double w, double h) { return new Window { Title = title, Classes = { "prefs" }, Width = w, Height = h, CanResize = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Icon = new WindowIcon(App.MakeIcon()) }; }
 StackPanel Buttons(Window f, string okText, Action onOk) {
  var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 10 };
  var cancel = new Button { Content = "取消", MinWidth = 100 }; var ok = new Button { Content = okText, Classes = { "primary" }, MinWidth = 150 };
  cancel.Click += (s, e) => f.Close(); ok.Click += (s, e) => { onOk(); f.Close(); }; f.KeyDown += (s, e) => { if (e.Key == Avalonia.Input.Key.Escape) f.Close(); };
  row.Children.Add(cancel); row.Children.Add(ok); return row;
 }
 static Button OkButton(StackPanel row) => (Button)row.Children[1];
 bool ConfirmScoop(Fish p) {
  string label = p.Nickname.Length > 0 ? "「" + p.Nickname + "」" : Species.Names[p.Kind];
  var f = Dialog("捞出", 460, 190); var panel = new Grid { RowDefinitions = new RowDefinitions("*,Auto"), Margin = new Thickness(28) };
  panel.Children.Add(Text("确定要把" + label + "捞出鱼缸吗？\n" + (p.Lost ? "它已经死了，捞出后会安葬到鱼冢。" : "活着捞出的小鱼不会进入鱼冢。"), 14));
  bool ok = false; var buttons = Buttons(f, "确认", () => ok = true); Grid.SetRow(buttons, 1); panel.Children.Add(buttons); f.Content = panel;
  f.ShowDialog(this); return ok;
 }
 bool NameForm(Fish current) {
  int serial = 1; foreach (var q in app.tank.fish) { if (q == current) break; if (q.Kind == current.Kind) serial++; }
  string fallback = Species.Names[current.Kind] + " #" + serial;
  var f = Dialog("编辑鱼名", 460, 340); var panel = new StackPanel { Margin = new Thickness(28, 12, 28, 18), Spacing = 8 };
  panel.Children.Add(Picture(Portrait(current.Kind, current.Look, false), 90));
  panel.Children.Add(new TextBlock { Text = fallback, TextAlignment = TextAlignment.Center });
  panel.Children.Add(Text("备注名（选填，最多 8 个字）"));
  var input = new TextBox { Text = current.Nickname, MaxLength = 8, FontSize = 14 }; panel.Children.Add(input);
  panel.Children.Add(Text("留空使用默认名称：" + fallback, 14, "hint"));
  bool ok = false; var buttons = Buttons(f, "保存", () => ok = true); buttons.Margin = new Thickness(0, 14, 0, 0); panel.Children.Add(buttons);
  f.Content = panel; f.Opened += (s, e) => input.Focus(); f.ShowDialog(this);
  if (!ok) return false;
  current.Nickname = input.Text.Replace("\r", "").Replace("\n", "").Trim(); app.tank.StoreStock(); return true;
 }
 int AddDialog() {
  var f = Dialog("放入鱼缸", 520, 490); var root = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,Auto,*,Auto"), Margin = new Thickness(22) };
  var top = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto,Auto") };
  var choose = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch }; int initial = -1;
  for (int i = 0; i < Species.N; i++) { choose.Items.Add(Species.Names[i] + "  " + Species.Cost(i) + (Species.Schooling(i) ? " (群游)" : "")); if (initial < 0 && app.tank.CanAdd(i)) initial = i; }
  if (initial < 0) return -1;
  var qty = new NumericUpDown { Minimum = 1, Maximum = 20, Value = 1, Width = 70, Margin = new Thickness(10, 0, 0, 0), FormatString = "0" };
  var max = new Button { Content = "最大", Margin = new Thickness(8, 0, 0, 0) };
  var countLabel = new TextBlock { Text = "数量", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
  top.Children.Add(choose); top.Children.Add(countLabel); Grid.SetColumn(countLabel, 1); top.Children.Add(qty); Grid.SetColumn(qty, 2); top.Children.Add(max); Grid.SetColumn(max, 3);
  root.Children.Add(top);
  var hint = Text("", 14, "hint"); hint.MinHeight = 30; Grid.SetRow(hint, 1); root.Children.Add(hint);
  var noteLabel = Text("备注名可留空，默认按品种编号，每条最多 8 个字", 14, "hint"); Grid.SetRow(noteLabel, 2); root.Children.Add(noteLabel);
  var fields = new StackPanel(); var scroll = Scroller(fields); scroll.Margin = new Thickness(0, 8, 0, 0); Grid.SetRow(scroll, 3); root.Children.Add(scroll);
  var inputs = new TextBox[Species.CapacityUnits]; var labels = new TextBlock[Species.CapacityUnits];
  for (int i = 0; i < Species.CapacityUnits; i++) { var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), Margin = new Thickness(0, 0, 0, 6) }; labels[i] = Text("", 14); inputs[i] = new TextBox { MaxLength = 8, FontSize = 14 }; row.Children.Add(labels[i]); row.Children.Add(inputs[i]); Grid.SetColumn(inputs[i], 1); fields.Children.Add(row); }
  bool ok = false; var buttons = Buttons(f, "放入鱼缸", () => ok = true); buttons.Margin = new Thickness(0, 10, 0, 0); Grid.SetRow(buttons, 4); root.Children.Add(buttons); var okButton = OkButton(buttons);
  f.Content = root;
  Action refresh = () => {
   int k = choose.SelectedIndex; if (k < 0) return; int room = app.tank.Room(k), n = room == 0 ? 0 : (int)qty.Value; int start = app.tank.fish.Count(p => p.Kind == k);
   for (int i = 0; i < Species.CapacityUnits; i++) { labels[i].Text = Species.Names[k] + " #" + (start + i + 1); labels[i].IsVisible = inputs[i].IsVisible = i < n; }
   okButton.IsEnabled = qty.IsEnabled = max.IsEnabled = room > 0; okButton.Content = "放入鱼缸 (" + n + ")";
   hint.Text = room == 0 ? (k == 9 && app.tank.fish.Exists(p => p.Kind == 9) ? "龙鱼限 1 条" : "剩余容量不足") : "最多可放入 " + room + " 条    本次占用 " + (n * Species.Units(k) / 2.0) + " 格";
  };
  choose.SelectionChanged += (s, e) => { foreach (var field in inputs) field.Clear(); qty.Value = 1; qty.Maximum = Math.Max(1, app.tank.Room(choose.SelectedIndex)); refresh(); };
  qty.ValueChanged += (s, e) => refresh(); max.Click += (s, e) => qty.Value = qty.Maximum;
  choose.SelectedIndex = initial; f.ShowDialog(this);
  if (!ok) return -1;
  var nick = new string[(int)qty.Value]; for (int i = 0; i < nick.Length; i++) nick[i] = inputs[i].Text;
  return app.tank.AddMany(choose.SelectedIndex, nick) ? choose.SelectedIndex : -1;
 }
 void NetDialog() {
  app.tank.Expire(); var f = Dialog("批量捞出", 520, 490); var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), Margin = new Thickness(22) };
  var top = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
  var choose = new ComboBox { MinWidth = 150 }; var same = new Button { Content = "选中同种" }; var deadOnly = new Button { Content = "已死亡" }; var all = new Button { Content = "全选" };
  top.Children.Add(choose); top.Children.Add(same); top.Children.Add(deadOnly); top.Children.Add(all); root.Children.Add(top);
  var members = app.tank.fish.FindAll(p => !app.tank.Scooping(p));
  var kinds = new List<int>(); var counts = new int[Species.N];
  var list = new StackPanel { Margin = new Thickness(0, 4, 4, 0), Spacing = 2 }; var checks = new CheckBox[members.Count];
  for (int i = 0; i < members.Count; i++) {
   var p = members[i]; if (!kinds.Contains(p.Kind)) { kinds.Add(p.Kind); choose.Items.Add(Species.Names[p.Kind]); }
   checks[i] = new CheckBox { Content = Species.Names[p.Kind] + " #" + (++counts[p.Kind]) + "    " + p.Nickname + (p.Lost ? "   [已死亡]" : ""), IsChecked = false };
   list.Children.Add(checks[i]);
  }
  var scroll = Scroller(list); scroll.Margin = new Thickness(0, 12, 0, 0); Grid.SetRow(scroll, 1); root.Children.Add(scroll);
  if (choose.ItemCount > 0) choose.SelectedIndex = 0;
  bool confirmed = false;
  var buttons = Buttons(f, "确认捞出 (0)", () => confirmed = true); buttons.Margin = new Thickness(0, 12, 0, 0); Grid.SetRow(buttons, 2); root.Children.Add(buttons); var ok = OkButton(buttons); ok.IsEnabled = false;
  Action refresh = () => { int n = checks.Count(c => c.IsChecked == true); ok.IsEnabled = n > 0; ok.Content = "确认捞出 (" + n + ")"; all.Content = n == members.Count && n > 0 ? "取消全选" : "全选"; };
  foreach (var c in checks) c.IsCheckedChanged += (s, e) => refresh();
  Action<Func<Fish, bool>> mark = match => { for (int i = 0; i < members.Count; i++) checks[i].IsChecked = match(members[i]); };
  same.Click += (s, e) => mark(p => p.Kind == kinds[Math.Max(0, choose.SelectedIndex)]); deadOnly.Click += (s, e) => mark(p => p.Lost); all.Click += (s, e) => { bool check = !checks.All(c => c.IsChecked == true); mark(p => check); };
  f.Closing += (s, e) => { if (!confirmed) return; var selected = new List<Fish>(); for (int i = 0; i < members.Count; i++) if (checks[i].IsChecked == true) selected.Add(members[i]); app.tank.Schedule(selected); };
  f.Content = root; f.ShowDialog(this);
 }
}

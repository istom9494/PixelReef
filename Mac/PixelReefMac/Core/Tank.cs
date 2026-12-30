using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace PixelReef.Core;

public class Fish {
 public Look Look; public string Nickname = ""; public int Kind, Number; public long Since, Died; public bool Lost;
 public double Until, Rest, Power, Pitch, X, Y, U, V, Vx, Vy; public int Side = 1; public double Beat;
 public Fish(int x, int y) { X = x; Y = y; }
}

// A starved fish floats in the tank until netted out; only then is it buried here. The entry owns a fresh Look.
public sealed class Ghost {
 public readonly int Kind, Number; public readonly long Since, Died; public readonly string Nickname; public readonly Look Look;
 public Ghost(int kind, long since, int number, long died, string nickname) { Kind = kind; Since = since; Number = number; Died = died; Nickname = nickname; Look = new Look(number, kind); }
}

// Netting plays out in the tank before the fish leave: a baited hook for one live fish, a net for a corpse or a
// batch, and a surface sweep for several corpses. One plays at a time; the rest wait in line. Clock is in step units.
public sealed class Scoop {
 public const int Hook = 0, Net = 1, Sweep = 2;
 readonly Tank t; public readonly int Mode; public readonly List<Fish> Targets, Caught = new List<Fish>();
 public double X, Y, Sx, Sy, W, H, BaseX, Clock, Hold; public int Step; bool dipped, nibbled, splashed, lure; double ripple = -1; readonly List<double[]> spray = new List<double[]>();
 public bool Lure { get { return lure; } } public double Ripple { get { return ripple; } } public List<double[]> Spray { get { return spray; } }
 public Scoop(Tank tank, int kind, List<Fish> list) { t = tank; Mode = kind; Targets = list; }
 public bool Done { get { return Step == 3; } }
 static double Ease(double k) { k = Math.Max(0, Math.Min(1, k)); return k * k * (3 - 2 * k); }
 void Next(int s) { Step = s; Clock = 0; }
 void Spit(double px, double py, int count, double speed) {
  for (int k = 0; k < count; k++) { double angle = -Math.PI / 2 + (t.routes.NextDouble() - .5) * 2.2, v = speed * (.6 + t.routes.NextDouble() * .8); spray.Add(new[] { px, py, Math.Cos(angle) * v, Math.Sin(angle) * v, 14 + t.routes.NextDouble() * 8 }); }
 }
 public bool Begin() {
  Targets.RemoveAll(p => !t.fish.Contains(p)); if (Targets.Count == 0) return false;
  if (Mode == Hook) { Fish p = Targets[0]; X = Math.Max(20, Math.Min(144, p.X + (p.X < 82 ? 45 : -45))); Sy = Math.Max(22, Math.Min(70, p.Y)); }
  else if (Mode == Net) {
   double cx = 0, cy = 0; foreach (var p in Targets) { cx += p.X; cy += p.Y; } cx /= Targets.Count; cy /= Targets.Count; X = Math.Max(24, Math.Min(140, cx));
   Sy = Targets.Count == 1 ? Math.Max(11, Targets[0].Y - 1) : Math.Max(30, Math.Min(70, cy)); W = Math.Min(12, Targets.Count * 2.0); H = Math.Min(6, Targets.Count);
  } else {
   double rx = -999, lx = 999; foreach (var p in Targets) { rx = Math.Max(rx, p.X); lx = Math.Min(lx, p.X); } X = rx + 2; Sx = lx - 6; Sy = 12; W = Math.Min(12, Targets.Count * 1.5); H = Math.Min(6, Targets.Count);
  }
  if (Targets.Exists(p => p.Kind == 9)) t.goldMeal = null; lure = Mode == Net && !Targets[0].Lost; Step = 0; Clock = 0; Y = -14; BaseX = X; return true;
 }
 public void Tick(double dt) {
  Clock += dt; if (ripple >= 0) { ripple += dt; if (ripple > 20) ripple = -1; }
  for (int k = spray.Count - 1; k >= 0; k--) { var s = spray[k]; s[0] += s[2] * dt; s[1] += s[3] * dt; s[3] += .06 * dt; s[4] -= dt; if (s[4] <= 0) spray.RemoveAt(k); }
  if (Mode == Hook) {
   if (Step == 0) { Y = -10 + (Sy + 10) * Ease(Clock / 40); if (!dipped && Y >= 7) { dipped = true; ripple = 0; } if (Clock >= 40) Next(1); }
   else if (Step == 1) {
    Y = Sy; X = BaseX; Fish p = Targets[0]; double dx = X - p.X, dy = Y + 1 - p.Y; if (!nibbled && dx * dx + dy * dy < 144) { nibbled = true; Hold = Clock + 14; }
    if ((dx * dx + dy * dy < 25 && Clock >= Hold) || Clock >= 130) { Caught.Add(p); Spit(X, Y, 3, .35); Next(2); }
   }
   else if (Step == 2) {
    double k = Math.Min(1, Clock / 60); Y = Sy - (Sy + 16) * k * k; X = BaseX;
    if (!splashed && Y < 7) { splashed = true; Spit(X, 7, 9, .7); ripple = 0; }
    if (Clock >= 60) Next(3);
   }
  } else if (Mode == Net) {
   if (Step == 0) { Y = -14 + (Sy + 14) * Ease(Clock / 40); if (!dipped && Y >= 7) { dipped = true; ripple = 0; } if (Clock >= 40) Next(1); }
   else if (Step == 1) {
    if (Targets[0].Lost) { Caught.AddRange(Targets); Next(2); return; }
    bool all = true; foreach (var p in Targets) { double dx = X - p.X, dy = Sy - 1 - p.Y; if (dx * dx + dy * dy > 64) all = false; }
    if (all || Clock >= 150) { Caught.AddRange(Targets); Next(2); }
   }
   else if (Step == 2) { double k = Math.Min(1, Clock / 45); Y = Sy - (Sy + 20) * k * k; if (!splashed && Y < 7) { splashed = true; Spit(X, 7, 6, .5); ripple = 0; } if (Clock >= 45) Next(3); }
  } else {
   if (Step == 0) { Y = -14 + (Sy + 14) * Ease(Clock / 30); if (!dipped && Y >= 7) { dipped = true; ripple = 0; } if (Clock >= 30) Next(1); }
   else if (Step == 1) { X -= .5 * dt; foreach (var p in Targets) if (!Caught.Contains(p) && X <= p.X + 5) Caught.Add(p); if (X <= Sx) Next(2); }
   else if (Step == 2) { double k = Math.Min(1, Clock / 40); Y = Sy - (Sy + 20) * k * k; if (!splashed && Y < 7) { splashed = true; Spit(X, 7, 6, .5); ripple = 0; } if (Clock >= 40) Next(3); }
  }
 }
 // True when the scoop owns this fish this frame, so the normal swim logic must skip it.
 public bool Drive(Fish p, double dt) {
  if (!Targets.Contains(p)) return false;
  if (Caught.Contains(p)) { Place(p, dt); return true; }
  if (p.Lost) return true;
  if (Step < 1) return false;
  if (Mode == Hook) {
   if (Step == 1 && nibbled && Clock < Hold) { double blend = 1 - Math.Exp(-dt * .5); p.Vx -= p.Vx * blend; p.Vy -= p.Vy * blend; p.X += p.Vx * dt; p.Y += p.Vy * dt; p.Beat += dt * p.Look.Tempo * .08; return true; }
   t.Pull(p, X, Y + 1, dt); return true;
  }
  if (Mode == Net) t.Pull(p, X, Sy - 1, dt); else return false; return true;
 }
 void Place(Fish p, double dt) {
  p.Vx = p.Vy = 0;
  if (Mode == Hook) {
   int reach = p.Kind == 9 ? 24 : 7; double k = Math.Min(1, Clock / 60); bool fight = k < .6;
   p.X = X - p.Side * reach; p.Y = Y + (p.Kind == 9 ? 4 : 1);
   if (p.Kind == 9) { t.facing = p.Side; t.turnAge = 80; t.tailTime += dt * p.Look.Tempo * (fight ? .3 : .08); } else p.Beat += dt * p.Look.Tempo * (fight ? .45 : .1);
   return;
  }
  int i = Caught.IndexOf(p); p.X = X + (i % 3 - 1) * (4 + W / 3); p.Y = Y + 2 + (i / 3) * 2.5;
 }
}

public sealed class Tank {
 public readonly List<Fish> fish = new List<Fish>();
 public readonly List<Ghost> ghosts = new List<Ghost>();
 public readonly List<Fish> food = new List<Fish>();
 public Scoop scoop; readonly List<Scoop> queue = new List<Scoop>();
 public int nextId = 1;
 public long fed;
 public double t;
 public readonly Random rng = new Random(88), routes = new Random(Guid.NewGuid().GetHashCode());
 // Dragon state
 public double turnAge = 80, tailTime, headingY; public int facing = 1;
 public Fish goldMeal; public double goldDepth = 36, goldDepthTime, goldLeg, goldSpeed = .22; public int goldBites;
 // Options persisted next to the save
 public bool topMost = true, localFood = true, deskFood = true;
 public bool bubbles = true, plants = true, decor = true; public int glass;
 public int landscape, rim;
 public int percent = 100;
 // The UI sets this so Schedule knows whether an animation can actually be watched.
 public bool Animating;
 public event Action Changed;

 public static string DataDir {
  get {
   string dir = OperatingSystem.IsMacOS() ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support", "PixelReef") : AppContext.BaseDirectory;
   if (!Directory.Exists(dir)) Directory.CreateDirectory(dir); return dir;
  }
 }
 string stockPath = Path.Combine(DataDir, "stock-v1.txt"), gravePath = Path.Combine(DataDir, "grave-v1.txt"), savePath = Path.Combine(DataDir, "fed.txt");
 string glassPath = Path.Combine(DataDir, "glass-options.txt"), lookFile = Path.Combine(DataDir, "reef-look.txt"), prefsFile = Path.Combine(DataDir, "reef-options.txt");

 public bool Dead => !fish.Exists(p => !p.Lost);
 public int UsedUnits { get { int used = 0; foreach (var p in fish) used += Species.Units(p.Kind); return used; } }
 public bool CanAdd(int kind) { return UsedUnits + Species.Units(kind) <= Species.CapacityUnits && (kind != 9 || !fish.Exists(p => p.Kind == 9)); }
 public int Room(int kind) { return CanAdd(kind) ? (kind == 9 ? 1 : (Species.CapacityUnits - UsedUnits) / Species.Units(kind)) : 0; }

 Fish CreateFish(int kind, long since, int id) {
  int n = fish.Count; return new Fish(24 + 38 * (n % 4) + routes.Next(-4, 5), kind == 13 ? 77 : 18 + 14 * (n / 4) + routes.Next(-5, 6)) { Kind = kind, Since = since, Number = id, Look = new Look(id, kind), Side = id % 2 == 0 ? 1 : -1, Beat = id * .73 };
 }
 void InsertGrouped(Fish member) { int last = fish.FindLastIndex(p => p.Kind == member.Kind); fish.Insert(last < 0 ? fish.Count : last + 1, member); }

 public void Load() {
  LoadOptions();
  if (!File.Exists(savePath) || !long.TryParse(File.ReadAllText(savePath), out fed)) Feed();
  LoadGrave();
  if (!File.Exists(stockPath)) { for (int j = 0; j < 10; j++) fish.Add(CreateFish(j, fed, nextId++)); StoreStock(); }
  else {
   var lines = File.ReadAllLines(stockPath); nextId = int.Parse(lines[0]);
   for (int j = 1; j < lines.Length; j++) {
    var row = lines[j].Split(new[] { ',' }, 5); int kind = int.Parse(row[0]); if (kind < 0 || kind >= Species.N || !CanAdd(kind)) throw new InvalidDataException(stockPath);
    var p = CreateFish(kind, long.Parse(row[1]), int.Parse(row[2])); p.Lost = row[3] != "0"; if (p.Lost && row[3] != "1") p.Died = long.Parse(row[3]); if (row.Length == 5) p.Nickname = row[4]; InsertGrouped(p);
   }
  }
  // Corpses saved before death times were recorded get their estimated hour.
  long now = DateTime.UtcNow.Ticks; foreach (var p in fish) if (p.Lost && p.Died == 0) p.Died = DeathTime(p, now);
  Expire(); for (int j = 0; j < fish.Count; j++) if (fish[j].Lost) { fish[j].Y = 13 + 11 * (j / 8); fish[j].X = 12 + 20 * (j % 8); }
 }
 public void StoreStock() {
  // Lost column: 0 alive, 1 dead with no recorded hour, otherwise the death ticks.
  var rows = new List<string> { nextId.ToString() }; foreach (var p in fish) rows.Add(p.Kind + "," + p.Since + "," + p.Number + "," + (p.Lost ? (p.Died > 0 ? p.Died.ToString() : "1") : "0") + "," + p.Nickname);
  WriteAtomic(stockPath, rows);
 }
 // A fish starves so many days after the later of its arrival and the last meal; that instant is its death time.
 long DeathTime(Fish p, long now) { return Math.Min(now, Math.Max(fed, p.Since) + Species.Hunger(p.Kind)); }
 bool Bury(Fish p) { if (ghosts.Exists(q => q.Number == p.Number)) return false; ghosts.Add(new Ghost(p.Kind, p.Since, p.Number, p.Died, p.Nickname)); return true; }
 void LoadGrave() {
  if (!File.Exists(gravePath)) return;
  try {
   foreach (var line in File.ReadAllLines(gravePath)) {
    var row = line.Split(new[] { ',' }, 5); int kind, number; long since, died;
    if (row.Length < 4 || !int.TryParse(row[0], out kind) || kind < 0 || kind >= Species.N || !long.TryParse(row[1], out since) || !int.TryParse(row[2], out number) || !long.TryParse(row[3], out died)) continue;
    ghosts.Add(new Ghost(kind, since, number, died, row.Length == 5 ? row[4] : ""));
   }
  } catch (IOException) { } catch (UnauthorizedAccessException) { }
 }
 public void StoreGrave() {
  var rows = new List<string>(); foreach (var q in ghosts) rows.Add(q.Kind + "," + q.Since + "," + q.Number + "," + q.Died + "," + q.Nickname);
  WriteAtomic(gravePath, rows);
 }
 static void WriteAtomic(string path, List<string> rows) {
  string tmp = path + ".tmp"; File.WriteAllLines(tmp, rows); if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
 }
 public void Expire() {
  long now = DateTime.UtcNow.Ticks; bool changed = false;
  foreach (var p in fish) if (!p.Lost && now - Math.Max(fed, p.Since) >= Species.Hunger(p.Kind)) { p.Lost = true; p.Died = DeathTime(p, now); changed = true; if (p.Kind == 9) goldMeal = null; }
  if (changed) { StoreStock(); if (Dead) food.Clear(); Changed?.Invoke(); }
 }
 public bool AddMany(int kind, string[] nick) {
  if (nick.Length < 1 || nick.Length > Room(kind)) return false;
  foreach (var text in nick) if (text.Length > 8) return false;
  Expire(); foreach (var text in nick) { var p = CreateFish(kind, DateTime.UtcNow.Ticks, nextId++); p.Nickname = text.Trim(); InsertGrouped(p); }
  if (kind == 9) { turnAge = 80; goldLeg = 0; goldDepthTime = 0; }
  StoreStock(); Changed?.Invoke(); return true;
 }
 public void RemoveMany(List<Fish> selected) {
  if (selected.Count == 0) return; bool buried = false; foreach (var p in selected) { if (p.Lost) buried |= Bury(p); p.Look.Release(); }
  fish.RemoveAll(p => selected.Contains(p)); if (!fish.Exists(p => p.Kind == 9)) goldMeal = null;
  if (fish.Count == 0) food.Clear();
  StoreStock(); if (buried) StoreGrave(); Changed?.Invoke();
 }
 public bool Scooping(Fish p) { return scoop != null && scoop.Targets.Contains(p) || queue.Exists(s => s.Targets.Contains(p)); }
 // A hidden tank (no clock running) skips the show; otherwise the fish leave only when their scoop finishes.
 public void Schedule(List<Fish> selected) {
  if (selected.Count == 0) return; if (!Animating) { RemoveMany(selected); return; }
  var alive = selected.FindAll(p => !p.Lost); var dead = selected.FindAll(p => p.Lost);
  if (selected.Count == 1) queue.Add(new Scoop(this, alive.Count == 1 ? Scoop.Hook : Scoop.Net, selected));
  else { if (alive.Count > 0) queue.Add(new Scoop(this, Scoop.Net, alive)); if (dead.Count > 0) queue.Add(new Scoop(this, Scoop.Sweep, dead)); }
  Pump();
 }
 void Pump() { while (scoop == null && queue.Count > 0) { var next = queue[0]; queue.RemoveAt(0); if (next.Begin()) scoop = next; } }
 void Advance(double dt) { if (scoop == null) return; scoop.Tick(dt); if (!scoop.Done) return; var taken = scoop.Targets; scoop = null; RemoveMany(taken); Pump(); }
 // Swim toward a point the way a fish chases food, without eating it; used by scoops.
 public void Pull(Fish p, double tx, double ty, double dt) {
  double dx = tx - p.X, dy = ty - p.Y, speed = p.Look.Tempo * 1.6 / Math.Max(1, Math.Sqrt(dx * dx + dy * dy)), blend = 1 - Math.Exp(-dt * .55);
  p.Beat += dt * p.Look.Tempo * (.17 + .05 * Species.Pace[p.Kind] + .12 * Math.Min(1, Math.Sqrt(p.Vx * p.Vx + p.Vy * p.Vy))); p.Vx += (dx * speed - p.Vx) * blend; p.Vy += (dy * speed - p.Vy) * blend;
  if (Math.Abs(p.Vx) > .09) p.Side = Math.Sign(p.Vx); if (p.Kind == 9) { facing = p.Side; turnAge = 80; tailTime += dt * p.Look.Tempo * .1; }
  p.X = Math.Max(11, Math.Min(153, p.X + p.Vx * dt)); p.Y = Math.Max(13, Math.Min(88, p.Y + p.Vy * dt));
 }

 void FloatUp(Fish p, int slot, double dt) { p.Y = Math.Max(13 + 11 * (slot / 8), p.Y - .45 * dt); p.X += (12 + 20 * (slot % 8) - p.X) * .04 * dt; }
 void Shoal(Fish p, ref double vx, ref double vy) {
  if (!Species.Schooling(p.Kind)) return; int rank = 0; Fish leader = null;
  foreach (var q in fish) { if (q == p) break; if (q.Kind == p.Kind && !q.Lost) { if (leader == null) leader = q; rank++; } }
  if (leader == null) return;
  // Followers trail in a loose band, not fixed slots: each weaves above and below the leader's depth on its own clock.
  int row = (rank + 1) / 2; double tempo = p.Look.Tempo;
  double tx = Math.Max(12, Math.Min(152, leader.X - leader.Side * (9 + row * 6) + 4 * Math.Sin(t * .022 * tempo + p.Number * 2.1)));
  double ty = Math.Max(15, Math.Min(82, leader.Y + (7 + row * 1.3) * Math.Sin(t * .028 * tempo + p.Number * 2.4) + 3 * Math.Sin(t * .047 * tempo + p.Number * .9)));
  double rhythm = 1 + (tempo - 1) * .8 + .065 * Math.Sin(t * .066 * tempo + p.Number); vx = leader.Vx * rhythm + (tx - p.X) * .047 * tempo; vy = leader.Vy * rhythm + (ty - p.Y) * .055 * tempo;
  foreach (var q in fish) { if (q == p || q.Lost || q.Kind != p.Kind) continue; double x = p.X - q.X, y = p.Y - q.Y; if (x * x + y * y < 64) { vx += x * .08; vy += y * .08; } }
  double cap = Math.Max(1, Math.Sqrt(vx * vx + vy * vy) / (.75 * Species.Pace[p.Kind] * p.Look.Tempo)); vx /= cap; vy /= cap;
 }

 readonly object saveLock = new object(); long queuedMeal; bool writing;
 void SaveMeal() {
  while (true) {
   long stamp; lock (saveLock) stamp = queuedMeal;
   try { File.WriteAllText(savePath, stamp.ToString()); } catch (IOException) { } catch (UnauthorizedAccessException) { }
   lock (saveLock) { if (queuedMeal == stamp) { writing = false; return; } }
  }
 }
 public void Feed() { fed = DateTime.UtcNow.Ticks; lock (saveLock) { queuedMeal = fed; if (writing) return; writing = true; new Thread(SaveMeal).Start(); } }
 public void Drop(double x) {
  Expire(); if (Dead || !(wallpaper ? deskFood : localFood)) return; Feed();
  for (int i = 0; i < 9; i++) food.Add(new Fish((int)Math.Max(11, Math.Min(153, x + rng.Next(-10, 11))), rng.Next(1, 8)));
  if (food.Count > 90) food.RemoveRange(0, 9);
  if (fish.Exists(q => q.Kind == 9 && !q.Lost)) { goldMeal = food[food.Count - 1]; goldMeal.X = Math.Max(11, Math.Min(153, x)); }
 }
 /// <summary>True while the tank is drawn as the desktop wallpaper, which switches swimming to the Drift rules.</summary>
 public bool wallpaper;

 public static double GoldAngle(double age, double u) { double k = Math.Min(1, Math.Max(0, (age - u * 18) / 30)); return Math.PI * k * k * (3 - 2 * k); }

 void NextRoute(Fish p, int i) {
  int dir = p.X < 30 ? 1 : p.X > 134 ? -1 : routes.Next(100) < 34 ? -p.Side : p.Side;
  double room = dir > 0 ? 153 - p.X : p.X - 11;
  p.U = p.X + dir * Math.Min(room, 15 + routes.NextDouble() * Math.Min(94, room));
  double rise = routes.Next(4) == 0 ? 27 : 10;
  p.V = Math.Max(16, Math.Min(79, p.Y + (routes.NextDouble() * 2 - 1) * rise));
  if (i == 13) p.V = routes.Next(64, 82);
  p.Until = t + routes.Next(90, 340);
 }
 void Cruise(Fish p, double dt) {
  p.X = Math.Max(30, Math.Min(134, p.X));
  if (goldMeal != null && !food.Contains(goldMeal)) goldMeal = null;
  if (turnAge < 48) { turnAge += dt; if (turnAge >= 48) { facing = -facing; turnAge = 80; } }
  bool hunting = goldMeal != null;
  double lip = p.X + facing * 24;
  // For food directly over the body, swim out far enough to bring the mouth around.
  if (turnAge >= 48) {
   double behind = hunting ? (p.X - goldMeal.X) * facing : 0;
   bool edge = facing > 0 ? p.X >= 132 : p.X <= 32; if (!hunting) { if (goldLeg <= 0) goldLeg = routes.Next(40, 110); goldLeg -= Math.Abs(p.Vx) * dt; if (goldLeg <= 0) edge = true; }
   if (hunting ? (behind >= 21 || edge && behind > 0) : edge) { turnAge = 0; goldLeg = 0; }
  }
  bool turning = turnAge < 48;
  double head = turning ? Math.Cos(GoldAngle(turnAge, 0)) : 1;
  double tail = turning ? Math.Cos(GoldAngle(turnAge, 1)) : 1;
  double thrust = head > 0 ? head : Math.Min(0, tail);
  if (!hunting && (t >= goldDepthTime || Math.Abs(p.Y - goldDepth) < 1)) { goldDepth = routes.Next(19, 80); goldDepthTime = t + routes.Next(145, 380); goldSpeed = .17 + routes.NextDouble() * .11; }
  double target = goldDepth;
  double speed = goldSpeed + .025 * Math.Cos(t * .039);
  if (hunting) {
   double ahead = (goldMeal.X - lip) * facing;
   target = Math.Max(15, Math.Min(84, goldMeal.Y + 5));
   speed = turning ? .46 : ahead < -4 ? .62 : Math.Min(.92, Math.Max(0, ahead * .12));
   if (!turning && Math.Abs(ahead) < 4 && Math.Abs(goldMeal.Y - p.Y + 4) < 4) { food.Remove(goldMeal); goldMeal = null; goldBites++; }
  }
  p.Vx = speed * thrust * facing * p.Look.Tempo;
  double limit = hunting ? .83 : .32;
  p.Vy += (Math.Max(-limit, Math.Min(limit, (target - p.Y) * (hunting ? .14 : .043))) - p.Vy) * (1 - Math.Exp(-(hunting ? .26 : .08) * dt));
  p.Y = Math.Max(15, Math.Min(84, p.Y + p.Vy * dt)); p.X = Math.Max(30, Math.Min(134, p.X + p.Vx * dt));
  headingY += (Math.Max(-.16, Math.Min(.16, p.Vy * .52)) - headingY) * .09 * dt;
  tailTime += dt * p.Look.Tempo * (turning ? .145 : hunting ? .17 : .096); p.Side = head < 0 ? -facing : facing;
 }

 public void Step(double dt) {
  t += dt; Expire(); Advance(dt);
  foreach (var f in food) f.Y += dt * (.2 + .03 * ((int)f.X % 5)); food.RemoveAll(f => f.Y > 88);
  if (wallpaper && !Dead) { Drift(dt); return; }
  for (int slot = 0; slot < fish.Count; slot++) {
   Fish p = fish[slot]; int i = p.Kind; if (scoop != null && scoop.Drive(p, dt)) continue; if (p.Lost) { FloatUp(p, slot, dt); continue; } if (i == 9) { Cruise(p, dt); continue; }
   if (p.U == 0 || t >= p.Until || Math.Abs(p.U - p.X) + Math.Abs(p.V - p.Y) < 4) NextRoute(p, i);
   double dx = p.U - p.X, dy = p.V - p.Y, best = 99999; Fish meal = null;
   foreach (var f in food) { if (f == goldMeal) continue; double a = f.X - p.X, b = f.Y - p.Y, d = a * a + b * b; if (d < best) { best = d; dx = a; dy = b; meal = f; } }
   double speed = p.Look.Tempo * (meal == null ? .43 * Species.Pace[i] : 1.6) / Math.Max(1, Math.Sqrt(dx * dx + dy * dy)), blend = 1 - Math.Exp(-dt * (meal == null ? .18 : .55));
   p.Beat += dt * p.Look.Tempo * (.17 + .05 * Species.Pace[i] + .12 * Math.Min(1, Math.Sqrt(p.Vx * p.Vx + p.Vy * p.Vy))); double vx = dx * speed, vy = dy * speed; if (meal == null) Shoal(p, ref vx, ref vy); p.Vx += (vx - p.Vx) * blend; p.Vy += (vy - p.Vy) * blend;
   if (Math.Abs(p.Vx) > .09) p.Side = Math.Sign(p.Vx);
   p.X = Math.Max(11, Math.Min(153, p.X + p.Vx * dt)); p.Y = Math.Max(13, Math.Min(88, p.Y + p.Vy * dt)); if (best < 49) food.Remove(meal);
  }
 }
 void Drift(double dt) {
  for (int slot = 0; slot < fish.Count; slot++) {
   Fish p = fish[slot]; int i = p.Kind; if (scoop != null && scoop.Drive(p, dt)) continue; if (p.Lost) { FloatUp(p, slot, dt); continue; } if (i == 9) { Cruise(p, dt); continue; }
   Fish bite = null; double dist = double.MaxValue;
   foreach (var f in food) { if (f == goldMeal) continue; double a = f.X - p.X, b = f.Y - p.Y, d = a * a + b * b; if (d < dist) { dist = d; bite = f; } }
   bool chase = bite != null;
   if (chase) p.Rest = 0;
   else if (p.Rest > 0) { p.Rest -= dt; if (p.Rest <= 0) p.U = 0; }
   else if (p.U == 0 || t >= p.Until) NextRoute(p, i); else if (Math.Abs(p.U - p.X) + Math.Abs(p.V - p.Y) < 4) p.Rest = rng.Next(15, 53) / p.Look.Tempo;
   double dx = (chase ? bite.X : p.U) - p.X, dy = (chase ? Math.Max(11, bite.Y) : p.V) - p.Y;
   double len = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
   double effort = chase ? 1.3 : p.Rest > 0 ? .16 : .68 + .21 * Math.Sin(t * .063 * p.Look.Tempo + p.Number);
   p.Power += (effort - p.Power) * (1 - Math.Exp(-.19 * dt));
   p.Beat += dt * p.Look.Tempo * (.094 + .217 * p.Power) * (.74 + .26 * Species.Pace[i]);
   double kick = 1 + .21 * Math.Cos(2 * (p.Beat + 1.74 * i - 3.45));
   double speed = p.Look.Tempo * (chase ? Math.Min(.81 + .39 * Species.Pace[i], len * .22) : p.Rest > 0 ? 0 : .30 * Species.Pace[i] * (.90 + .15 * Math.Sin(t * (.045 + .015 * Species.Pace[i]) * p.Look.Tempo + p.Number))) * kick;
   double vx = dx * speed / len, vy = dy * speed / len; if (!chase) Shoal(p, ref vx, ref vy);
   if (!chase) {
    vy += .009 * Math.Sin(t * .032 + i);
    foreach (var q in fish) { if (q == p || q.Lost || q.Kind == i && Species.Schooling(i)) continue; double a = p.X - q.X, b = p.Y - q.Y; if (a * a + b * b < 105) { vx += a * .022; vy += b * .012; } }
   }
   double turn = 1 - Math.Exp(-dt * p.Look.Tempo * (chase ? .31 : .1)); p.Vx += (vx - p.Vx) * turn; p.Vy += (vy - p.Vy) * turn;
   p.Pitch += (Math.Max(-.12, Math.Min(.12, .38 * p.Vy / (.50 + Math.Abs(p.Vx)))) - p.Pitch) * (1 - Math.Exp(-.16 * dt));
   if (Math.Abs(p.Vx) > .055) p.Side = Math.Sign(p.Vx);
   p.X = Math.Max(8, Math.Min(156, p.X + p.Vx * dt)); p.Y = Math.Max(11, Math.Min(84, p.Y + p.Vy * dt));
   if (chase && bite.Y >= 8 && dist < 25) food.Remove(bite);
  }
 }

 public void LoadOptions() {
  try { if (File.Exists(prefsFile)) { var p = File.ReadAllText(prefsFile); if (p.Length == 3) { topMost = p[0] != '0'; localFood = p[1] != '0'; deskFood = p[2] != '0'; } } } catch (IOException) { }
  try { if (File.Exists(glassPath)) { var v = File.ReadAllText(glassPath).Split(','); int n; if (v.Length == 4 && int.TryParse(v[3], out n)) { bubbles = v[0] != "0"; plants = v[1] != "0"; decor = v[2] != "0"; glass = Math.Max(0, Math.Min(100, n)); } } } catch (IOException) { } catch (UnauthorizedAccessException) { }
  try { if (File.Exists(lookFile)) { var v = File.ReadAllText(lookFile); if (v.Length == 2 && v[0] >= '0' && v[0] <= '9' && v[1] >= '0' && v[1] <= '9') { landscape = v[0] - '0'; rim = v[1] - '0'; } } } catch (IOException) { } catch (UnauthorizedAccessException) { }
 }
 public void SaveOptions() { try { File.WriteAllText(prefsFile, (topMost ? "1" : "0") + (localFood ? "1" : "0") + (deskFood ? "1" : "0")); } catch (IOException) { } }
 public void SaveGlass() { try { File.WriteAllText(glassPath, (bubbles ? "1," : "0,") + (plants ? "1," : "0,") + (decor ? "1," : "0,") + glass); } catch (Exception) { } }
 public void SaveLook() { try { File.WriteAllText(lookFile, landscape.ToString() + rim.ToString()); } catch (Exception) { } }
}

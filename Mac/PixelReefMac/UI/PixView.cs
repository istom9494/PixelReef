using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using PixelReef.Core;

namespace PixelReef;

// A control that shows a Pix buffer composed every frame at device-pixel resolution with hard edges.
public abstract class PixView : Control {
 WriteableBitmap bitmap; int bw, bh;
 protected abstract Pix Compose(int w, int h);

 public override void Render(DrawingContext context) {
  var top = TopLevel.GetTopLevel(this); if (top == null) return;
  double scale = top.RenderScaling;
  int w = Math.Max(1, (int)Math.Round(Bounds.Width * scale)), h = Math.Max(1, (int)Math.Round(Bounds.Height * scale));
  // The buffer is device-sized but tagged 96 DPI: DrawImage measures the source in DIPs, so a scaled DPI would crop it.
  if (bitmap == null || bw != w || bh != h) { bitmap?.Dispose(); bitmap = new WriteableBitmap(new PixelSize(w, h), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul); bw = w; bh = h; }
  var pix = Compose(w, h); if (pix == null) return;
  PixBitmap.Copy(pix, bitmap);
  context.DrawImage(bitmap, new Rect(Bounds.Size));
 }
 protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e) { base.OnDetachedFromVisualTree(e); bitmap?.Dispose(); bitmap = null; bw = bh = 0; }
}

// The small tank: drag by the top and bottom rails, click the water to feed, and hide the cursor over the water
// so the feeding hand can be drawn instead, exactly as the WinForms build did.
public sealed class TankView : PixView {
 public bool Hidden;
 Point mouse;
 bool moving;
 App App => App.Current;
 protected override Pix Compose(int w, int h) {
  double scale = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
  int mx = (int)(mouse.X * scale), my = (int)(mouse.Y * scale);
  return App.scene.ComposeSmall(w, h, Hidden, mx, my);
 }
 Point Logical(PointerEventArgs e) { var p = e.GetPosition(this); return new Point(p.X * 492 / Math.Max(1, Bounds.Width), p.Y * 312 / Math.Max(1, Bounds.Height)); }
 protected override void OnPointerPressed(PointerPressedEventArgs e) {
  base.OnPointerPressed(e); if (App.through || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
  var hit = Logical(e);
  if (hit.Y < 21 || hit.Y >= 291) { moving = true; Hidden = false; Cursor = Cursor.Default; try { (TopLevel.GetTopLevel(this) as Window)?.BeginMoveDrag(e); } catch { } return; }
  App.tank.Drop(hit.X / 3);
 }
 protected override void OnPointerReleased(PointerReleasedEventArgs e) { base.OnPointerReleased(e); moving = false; }
 protected override void OnPointerMoved(PointerEventArgs e) {
  base.OnPointerMoved(e); if (App.through) return;
  mouse = Logical(e);
  bool hide = App.tank.localFood && !moving && !App.tank.Dead && mouse.Y >= 21 && mouse.Y < 291 && new Rect(Bounds.Size).Contains(e.GetPosition(this));
  if (hide != Hidden) { Hidden = hide; Cursor = hide ? new Cursor(StandardCursorType.None) : Cursor.Default; }
 }
 protected override void OnPointerExited(PointerEventArgs e) { base.OnPointerExited(e); if (Hidden) { Hidden = false; Cursor = Cursor.Default; } }
}

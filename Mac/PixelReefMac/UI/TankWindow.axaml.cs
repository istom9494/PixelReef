using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace PixelReef;

// The little always-on-top tank: a transparent, borderless window in the bottom-right corner of the screen.
public partial class TankWindow : Window {
 public TankWindow() {
  InitializeComponent();
  Icon = new WindowIcon(App.MakeIcon());
  Opened += (s, e) => { App.Current.ResizeTank(App.Current.tank.percent); App.Current.ResetPosition(); };
 }
}

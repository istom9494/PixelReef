using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Avalonia;

namespace PixelReef;

static class Program {
 public static string[] Args = Array.Empty<string>();
 // Initialization code. Don't use any Avalonia, third-party APIs or any SynchronizationContext-reliant code before AppMain is called.
 [STAThread]
 public static void Main(string[] args) {
  // A second launch just toggles the first one's tank, like the Windows build's event handle did.
  Args = args;
  if (!SingleInstance.TryListen()) { SingleInstance.Signal(); return; }
  BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
 }
 public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();
}

// Loopback socket as the single-instance guard: the first process holds the port; later ones connect and exit.
static class SingleInstance {
 const int Port = 47213;
 static TcpListener listener;
 public static bool TryListen() {
  try { listener = new TcpListener(IPAddress.Loopback, Port); listener.Start(); listener.BeginAcceptTcpClient(Accepted, null); return true; }
  catch (SocketException) { return false; }
 }
 static void Accepted(IAsyncResult r) {
  TcpClient client = null; try { client = listener.EndAcceptTcpClient(r); } catch (ObjectDisposedException) { return; } catch (SocketException) { }
  if (client != null) { try { client.Close(); } catch { } Avalonia.Threading.Dispatcher.UIThread.Post(() => App.Current?.ToggleTank()); }
  try { listener.BeginAcceptTcpClient(Accepted, null); } catch (ObjectDisposedException) { } catch (SocketException) { }
 }
 public static void Signal() {
  try { using (var c = new TcpClient()) { c.Connect(IPAddress.Loopback, Port); c.GetStream().Write(Encoding.ASCII.GetBytes("toggle")); } } catch (SocketException) { }
 }
}

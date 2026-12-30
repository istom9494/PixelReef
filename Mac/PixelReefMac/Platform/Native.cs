using System;
using System.IO;
using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace PixelReef;

// The handful of things that need the native window handle: click-through and starting at login. macOS talks to
// AppKit directly.
static class Native {
 public static IntPtr Handle(Window w) { try { return w.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero; } catch { return IntPtr.Zero; } }

 // ---- click-through ---------------------------------------------------------------------------
 const int GWL_EXSTYLE = -20, WS_EX_TRANSPARENT = 0x20;
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
 [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
 [DllImport("libobjc.dylib")] static extern IntPtr objc_msgSend(IntPtr receiver, IntPtr selector);
 [DllImport("libobjc.dylib")] static extern IntPtr objc_msgSend(IntPtr receiver, IntPtr selector, IntPtr arg);
 [DllImport("libobjc.dylib")] static extern IntPtr objc_msgSend(IntPtr receiver, IntPtr selector, long arg);
 [DllImport("libobjc.dylib")] static extern IntPtr sel_registerName(string name);

 // Objective-C calls with a guard: an object that does not answer a selector would abort the process outright,
 // so every message is preceded by respondsToSelector:. Integer arguments go through `long` so the register is
 // filled completely on Apple Silicon.
 static IntPtr Sel(string name) => sel_registerName(name);
 static bool Responds(IntPtr obj, string name) { IntPtr s = Sel(name); return objc_msgSend(obj, Sel("respondsToSelector:"), s) != IntPtr.Zero; }
 static void Send(IntPtr obj, string name, long arg) { if (Responds(obj, name)) objc_msgSend(obj, Sel(name), arg); }
 // The platform handle may be the NSView rather than its NSWindow; `-window` yields the NSWindow either way.
 static IntPtr NSWindow(Window w) {
  IntPtr h = Handle(w); if (h == IntPtr.Zero || !OperatingSystem.IsMacOS()) return h;
  if (Responds(h, "window")) { IntPtr win = objc_msgSend(h, Sel("window")); if (win != IntPtr.Zero) h = win; }
  return h;
 }

 public static void SetClickThrough(Window w, bool on) {
  if (OperatingSystem.IsWindows()) {
   var h = Handle(w); if (h == IntPtr.Zero) return;
   int style = GetWindowLong(h, GWL_EXSTYLE); if (on) style |= WS_EX_TRANSPARENT; else style &= ~WS_EX_TRANSPARENT; SetWindowLong(h, GWL_EXSTYLE, style);
  } else if (OperatingSystem.IsMacOS()) Send(NSWindow(w), "setIgnoresMouseEvents:", on ? 1 : 0);
 }

 // ---- start at login ----------------------------------------------------------------------------
 const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
 const string AgentName = "com.pixelreef.app";
 static string LaunchAgent => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "LaunchAgents", AgentName + ".plist");
 public static bool LoginEnabled {
  get {
   if (OperatingSystem.IsMacOS()) return File.Exists(LaunchAgent);
   if (OperatingSystem.IsWindows()) { try { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey); var v = k?.GetValue("PixelReef") as string; return v != null && string.Equals(v, "\"" + Environment.ProcessPath + "\"", StringComparison.OrdinalIgnoreCase); } catch { return false; } }
   return false;
  }
 }
 public static void SetLogin(bool on) {
  if (OperatingSystem.IsMacOS()) {
   if (on) {
    Directory.CreateDirectory(Path.GetDirectoryName(LaunchAgent)); string exe = Environment.ProcessPath ?? "";
    File.WriteAllText(LaunchAgent, "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n<plist version=\"1.0\">\n<dict>\n<key>Label</key><string>" + AgentName + "</string>\n<key>ProgramArguments</key><array><string>" + exe.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;") + "</string></array>\n<key>RunAtLoad</key><true/>\n</dict>\n</plist>\n");
   } else if (File.Exists(LaunchAgent)) File.Delete(LaunchAgent);
   return;
  }
  if (OperatingSystem.IsWindows()) {
   using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey);
   if (on) k.SetValue("PixelReef", "\"" + Environment.ProcessPath + "\""); else k.DeleteValue("PixelReef", false);
  }
 }
}

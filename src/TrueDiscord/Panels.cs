using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
namespace TrueDiscord {
  public partial class MainWindow {
    Window hub; StackPanel page;
    const string AppName = "TRUE DISCORD\nICE EDITION BETA";
    static string Version => "0.2.0-beta, built " + File.GetLastWriteTime(Assembly.GetExecutingAssembly().Location).ToString("yyyy-MM-dd");

    void BuildShell() {
      Ice.Apply(s);
      SetResourceReference(BackgroundProperty, "Bg"); SetResourceReference(ForegroundProperty, "Ink");
      Width = s.Width; Height = s.Height;
      var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
      if (s.HasPosition && screen.Contains(new Point(s.Left + 80, s.Top + 20))) { Left = s.Left; Top = s.Top; }
      if (s.Maximized) WindowState = WindowState.Maximized;
      var nav = new WrapPanel { Margin = new Thickness(4) };
      Button(nav, "Discord Home", GoHome); Button(nav, "Reload", UserReload);
      foreach (var n in new[] { "Appearance", "Utilities", "Diagnostics", "About" }) Button(nav, n == "Appearance" ? "Settings" : n, () => ShowHub(n));
      DockPanel.SetDock(nav, Dock.Top); DockPanel.SetDock(bar, Dock.Top);
      root.Children.Add(nav); root.Children.Add(bar); root.Children.Add(web); Content = root;
    }
    void SaveBounds() {
      var r = RestoreBounds;
      if (r.IsEmpty) return;
      s.Left = r.Left; s.Top = r.Top; s.Width = r.Width; s.Height = r.Height; s.HasPosition = true;
      s.Maximized = WindowState == WindowState.Maximized; s.Save();
    }
    void GoHome() => web.CoreWebView2?.Navigate(Home);
    void UserReload() { if (!s.ConfirmReload || MessageBox.Show("Reload Discord? Unsent text or a call could be lost.", "True Discord", MessageBoxButton.YesNo) == MessageBoxResult.Yes) Reload(); }
    void Shortcuts(object o, KeyEventArgs e) {
      var k = e.Key == Key.System ? e.SystemKey : e.Key;
      var m = Keyboard.Modifiers;
      bool all = m == (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift);
      if (m == ModifierKeys.Control && k == Key.R) UserReload();
      else if (m == ModifierKeys.Control && (k == Key.D0 || k == Key.NumPad0)) web.ZoomFactor = 1;
      else if (all && k == Key.D) ShowHub("Diagnostics");
      else if (all && k == Key.S) ShowHub("Appearance");
      else if (all && k == Key.M) ToTray();
      else return;
      e.Handled = true;
    }
    static void Button(Panel p, string text, Action act) { var b = new Button { Content = text }; b.Click += (a, e) => { try { act(); } catch (Exception ex) { MessageBox.Show(ex.Message, "True Discord"); } }; p.Children.Add(b); }
    void Text(string t) => page.Children.Add(new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(6) });
    void Toggle(string t, bool v, Action<bool> set) { var b = new CheckBox { Content = t, IsChecked = v }; b.Click += (a, e) => { set(b.IsChecked == true); s.Save(); Focus_(IsActive); }; page.Children.Add(b); }
    void Cycle(string label, string[] names, int i, Action<int> set, string tab) => Button(page, label + ": " + names[Math.Max(0, i)], () => { set((Math.Max(0, i) + 1) % names.Length); s.Save(); Ice.Apply(s); ShowHub(tab); });

    void ShowHub(string tab) {
      if (hub == null) {
        page = new StackPanel { Margin = new Thickness(12) };
        var nav = new WrapPanel { Margin = new Thickness(8) };
        foreach (var n in new[] { "Appearance", "Startup", "Performance", "Privacy", "Utilities", "Diagnostics", "About" }) Button(nav, n, () => ShowHub(n));
        var dock = new DockPanel(); DockPanel.SetDock(nav, Dock.Top); dock.Children.Add(nav);
        dock.Children.Add(new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        hub = new Window { Title = "True Discord Ice Edition", Content = dock, Width = 620, Height = 560, Owner = IsVisible ? this : null, Icon = Icon };
        hub.SetResourceReference(BackgroundProperty, "Bg"); hub.SetResourceReference(ForegroundProperty, "Ink");
        hub.Closed += (a, e) => hub = null;
        hub.Show();
      }
      hub.Activate(); page.Children.Clear();
      page.LayoutTransform = new ScaleTransform(s.Scale, s.Scale);
      Text(tab);
      if (tab == "Appearance") {
        Cycle("Theme", new[] { "Light Ice", "Dark Ice", "Follow Windows" }, s.Theme, i => s.Theme = i, tab);
        Cycle("Accent", new[] { "Glacier blue", "Teal", "Violet" }, s.Accent, i => s.Accent = i, tab);
        var sizes = new[] { 1.0, 1.25, 1.5 };
        Cycle("Settings text size", new[] { "100%", "125%", "150%" }, Array.IndexOf(sizes, s.Scale), i => s.Scale = sizes[i], tab);
        Text($"Discord zoom: {s.Zoom:P0}. Use Ctrl and +/- to change it, Ctrl+0 to reset.");
      } else if (tab == "Startup") {
        using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
          Toggle("Start with Windows", k?.GetValue("TrueDiscord") != null, on => { using var w = Registry.CurrentUser.CreateSubKey(RunKey); if (on) w.SetValue("TrueDiscord", "\"" + Process.GetCurrentProcess().MainModule.FileName + "\""); else w.DeleteValue("TrueDiscord", false); });
        Toggle("Start minimized to tray", s.StartInTray, v => s.StartInTray = v);
        Toggle("Preload Discord when starting in tray", s.Preload, v => s.Preload = v);
        Toggle("Close to tray", s.CloseToTray, v => s.CloseToTray = v);
        Toggle("Minimize to tray", s.MinimizeToTray, v => s.MinimizeToTray = v);
      } else if (tab == "Performance") {
        Toggle("Eco Suspend in tray (off = stay connected)", s.EcoSuspend, v => s.EcoSuspend = v);
        Toggle("Remind me to refresh", s.AutoRefresh, v => s.AutoRefresh = v);
        var mins = new[] { 10, 15, 30, 60 };
        Cycle("Reminder interval", new[] { "10 min", "15 min", "30 min", "60 min" }, Array.IndexOf(mins, s.RefreshMinutes), i => s.RefreshMinutes = mins[i], tab);
        Toggle("Confirm before reloading", s.ConfirmReload, v => s.ConfirmReload = v);
      } else if (tab == "Privacy") {
        Text("Backups hold app preferences only, never your login, cookies or messages.");
        Button(page, "Export settings", () => Save("TrueDiscord-settings.json", new JavaScriptSerializer().Serialize(s)));
        Button(page, "Import settings", () => { var d = new OpenFileDialog { Filter = "JSON|*.json" }; if (d.ShowDialog() != true) return; if (new FileInfo(d.FileName).Length > 65536) throw new InvalidDataException("Not a settings file."); var n = new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(d.FileName)) ?? throw new InvalidDataException("Empty file."); Use(n.Clamp()); });
        Button(page, "Reset preferences (keeps login)", () => Use(new Settings()));
        Button(page, "Clear cache (keeps login)", async () => { if (web.CoreWebView2 != null) await web.CoreWebView2.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.DiskCache); });
        Button(page, "Clear all browser data", async () => { if (web.CoreWebView2 != null && MessageBox.Show("This signs you out and erases all browser data. Continue?", "True Discord", MessageBoxButton.YesNo) == MessageBoxResult.Yes) { await web.CoreWebView2.Profile.ClearBrowsingDataAsync(); Reload(); } });
        Button(page, "Open app data folder", () => { Directory.CreateDirectory(Settings.Dir); Open(Settings.Dir); });
      } else if (tab == "Utilities") {
        Button(page, "Reload Discord", UserReload);
        Button(page, "Run health check", () => ShowHub("Health"));
        Text("Beta feedback: describe the problem, then copy it and send it to whoever gave you this build. Nothing is uploaded.");
        var box = new TextBox { AcceptsReturn = true, Height = 110, TextWrapping = TextWrapping.Wrap };
        page.Children.Add(box);
        Button(page, "Copy report", () => Clipboard.SetText($"{AppName}\n{Version}\n{Environment.OSVersion}\nWebView2 {Runtime()}\n\n{box.Text}"));
      } else if (tab == "Health") {
        Text("WebView2 runtime: " + Runtime());
        Text("Browser: " + (web.CoreWebView2 != null ? "initialized, profile loaded" : "not initialized"));
        Directory.CreateDirectory(Settings.Dir);
        Text("App data folder: " + (Directory.Exists(Settings.Dir) ? "available" : "missing"));
      } else if (tab == "Diagnostics") {
        var result = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap };
        Button(page, "Take snapshot (about 1 second)", async () => result.Text = await Snapshot());
        Button(page, "Save report", () => { if (result.Text != "") Save("TrueDiscord-diagnostics.txt", result.Text); });
        page.Children.Add(result);
      } else {
        Text(AppName + "\n" + Version + "\nUnofficial wrapper for the Discord website. Not affiliated with Discord.");
        Text("Shortcuts: Ctrl+R reload, Ctrl+0 reset zoom, Ctrl+Alt+Shift+S settings, +D diagnostics, +M tray.");
        Button(page, "Copy version", () => Clipboard.SetText(AppName + " " + Version));
      }
    }
    void Use(Settings n) {
      foreach (var f in typeof(Settings).GetFields(BindingFlags.Public | BindingFlags.Instance)) f.SetValue(s, f.GetValue(n));
      s.Save(); Ice.Apply(s); if (web.CoreWebView2 != null) web.ZoomFactor = s.Zoom; Focus_(IsActive); ShowHub("Privacy");
    }
    static void Save(string name, string text) { var d = new SaveFileDialog { FileName = name }; if (d.ShowDialog() == true) File.WriteAllText(d.FileName, text); }
    static string Runtime() { try { return CoreWebView2Environment.GetAvailableBrowserVersionString(); } catch (WebView2RuntimeNotFoundException) { return "not installed"; } }
    async System.Threading.Tasks.Task<string> Snapshot() {
      try {
        var c = web.CoreWebView2;
        var ids = c?.Environment.GetProcessInfos().Select(i => i.ProcessId).ToArray() ?? new int[0];
        string mode = !IsVisible ? "Tray" : "Window";
        var app = diagnostics.CaptureAsync(new[] { Process.GetCurrentProcess().Id }, mode, c?.IsSuspended == true);
        var view = diagnostics.CaptureAsync(ids, mode, c?.IsSuspended == true);
        var a = await app; var v = await view;
        return $"APPLICATION ONLY\n{a.ToReport()}\nWEBVIEW2 PROCESS GROUP\n{v.ToReport()}\nWPF render tier: {RenderCapability.Tier >> 16}";
      } catch (Exception ex) { return "Snapshot failed: " + ex.Message; }
    }
  }
}

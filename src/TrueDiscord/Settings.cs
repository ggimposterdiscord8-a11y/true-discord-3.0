using System;
using System.IO;
using System.Xml.Serialization;
namespace TrueDiscord {
  public class Settings {
    public bool CloseToTray = true, MinimizeToTray, StartInTray, Preload, EcoSuspend, AutoRefresh = true;
    public int RefreshMinutes = 10, Theme = 2, Accent;
    public double Scale = 1, Zoom = 1, Width = 1100, Height = 720, Left, Top;
    public bool ConfirmReload = true, HasPosition, Maximized;
    static double In(double v, double lo, double hi) => double.IsNaN(v) ? lo : Math.Max(lo, Math.Min(hi, v));
    public Settings Clamp() {
      RefreshMinutes = (int)In(RefreshMinutes, 1, 240); Theme = (int)In(Theme, 0, 2); Accent = (int)In(Accent, 0, 2);
      Scale = In(Scale, 1, 1.5); Zoom = In(Zoom, 0.5, 2); Width = In(Width, 640, 7680); Height = In(Height, 480, 4320);
      return this;
    }
    public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrueDiscord");
    static string File_ => Path.Combine(Dir, "settings.xml");
    public static Settings Load() {
      try { using var r = File.OpenRead(File_); return ((Settings)new XmlSerializer(typeof(Settings)).Deserialize(r)).Clamp(); }
      catch (Exception) { return new Settings(); }
    }
    public void Save() { Directory.CreateDirectory(Dir); using var w = File.Create(File_); new XmlSerializer(typeof(Settings)).Serialize(w, this); }
  }
}

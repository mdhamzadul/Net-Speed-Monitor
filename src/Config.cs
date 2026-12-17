using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NetSpeedMonitor
{
    internal enum SpeedUnit
    {
        BytesPerSec = 0,
        BitsPerSec = 1
    }

    internal enum LabelStyle
    {
        Arrows = 0,     // ▲ / ▼
        Letters = 1,    // U: / D:
        ShortWords = 2  // UL: / DL:
    }

    internal sealed class AppConfig
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppRunName = "NetSpeedMonitor";

        public string InterfaceId = "ALL";
        public SpeedUnit Unit = SpeedUnit.BitsPerSec;
        public int UpdateIntervalMs = 1250;
        public int DecimalPlaces = 1;
        public bool AutoStart = true;
        public bool AutoUpdate = true;
        public DateTime LastUpdateCheckUtc = DateTime.MinValue;

        public bool DockToTaskbar = true;
        public int TaskbarOffsetPx = -8;
        public int CustomX = -1;
        public int CustomY = -1;
        public float FontSize = 8.0f;
        public LabelStyle Labels = LabelStyle.Letters;
        public bool AutoMatchTaskbarColor = true;
        public Color BackgroundColor = Color.FromArgb(240, 240, 240);
        public Color UploadColor = Color.FromArgb(0, 102, 204);
        public Color DownloadColor = Color.FromArgb(16, 124, 16);
        public Color TextColor = Color.FromArgb(15, 15, 18);

        public static string ConfigPath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "NetSpeedMonitor");
                return Path.Combine(dir, "config.ini");
            }
        }

        public AppConfig Clone()
        {
            return (AppConfig)MemberwiseClone();
        }

        public static AppConfig Load()
        {
            var cfg = new AppConfig();

            if (!File.Exists(ConfigPath))
            {
                cfg.AutoStart = true;
                SetAutoStart(true);
                return cfg;
            }

            cfg.AutoStart = IsAutoStartEnabled();

            try
            {
                var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (string rawLine in File.ReadAllLines(ConfigPath))
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    map[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
                }

                cfg.InterfaceId = GetString(map, "InterfaceId", cfg.InterfaceId);
                cfg.Unit = (SpeedUnit)GetInt(map, "Unit", (int)cfg.Unit, 0, 1);
                cfg.UpdateIntervalMs = GetInt(map, "UpdateIntervalMs", cfg.UpdateIntervalMs, 250, 5000);
                cfg.DecimalPlaces = GetInt(map, "DecimalPlaces", cfg.DecimalPlaces, 0, 2);
                cfg.DockToTaskbar = GetBool(map, "DockToTaskbar", cfg.DockToTaskbar);
                cfg.TaskbarOffsetPx = GetInt(map, "TaskbarOffsetPx", cfg.TaskbarOffsetPx, -600, 600);
                cfg.CustomX = GetInt(map, "CustomX", cfg.CustomX, -4000, 8000);
                cfg.CustomY = GetInt(map, "CustomY", cfg.CustomY, -4000, 8000);
                cfg.FontSize = GetFloat(map, "FontSize", cfg.FontSize, 7f, 14f);
                cfg.Labels = (LabelStyle)GetInt(map, "Labels", (int)cfg.Labels, 0, 2);
                cfg.AutoMatchTaskbarColor = GetBool(map, "AutoMatchTaskbarColor", cfg.AutoMatchTaskbarColor);
                cfg.BackgroundColor = GetColor(map, "BackgroundColor", cfg.BackgroundColor);
                cfg.UploadColor = GetColor(map, "UploadColor", cfg.UploadColor);
                cfg.DownloadColor = GetColor(map, "DownloadColor", cfg.DownloadColor);
                cfg.TextColor = GetColor(map, "TextColor", cfg.TextColor);
                cfg.AutoUpdate = GetBool(map, "AutoUpdate", cfg.AutoUpdate);
                cfg.LastUpdateCheckUtc = GetDateTimeUtc(map, "LastUpdateCheckUtc", cfg.LastUpdateCheckUtc);
            }
            catch
            {
                // Fall back to defaults if config is corrupted
            }

            return cfg;
        }

        public void Save()
        {
            string dir = Path.GetDirectoryName(ConfigPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var lines = new[]
            {
                "InterfaceId=" + InterfaceId,
                "Unit=" + (int)Unit,
                "UpdateIntervalMs=" + UpdateIntervalMs,
                "DecimalPlaces=" + DecimalPlaces,
                "DockToTaskbar=" + DockToTaskbar,
                "TaskbarOffsetPx=" + TaskbarOffsetPx,
                "CustomX=" + CustomX,
                "CustomY=" + CustomY,
                "FontSize=" + FontSize.ToString("0.0"),
                "Labels=" + (int)Labels,
                "AutoMatchTaskbarColor=" + AutoMatchTaskbarColor,
                "BackgroundColor=" + ColorTranslator.ToHtml(BackgroundColor),
                "UploadColor=" + ColorTranslator.ToHtml(UploadColor),
                "DownloadColor=" + ColorTranslator.ToHtml(DownloadColor),
                "TextColor=" + ColorTranslator.ToHtml(TextColor),
                "AutoUpdate=" + AutoUpdate,
                "LastUpdateCheckUtc=" + (LastUpdateCheckUtc == DateTime.MinValue ? string.Empty : LastUpdateCheckUtc.ToString("O"))
            };

            File.WriteAllLines(ConfigPath, lines);
            SetAutoStart(AutoStart);
        }

        private static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    return key != null && key.GetValue(AppRunName) != null;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void SetAutoStart(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        key.SetValue(AppRunName, "\"" + Application.ExecutablePath + "\"");
                    }
                    else if (key.GetValue(AppRunName) != null)
                    {
                        key.DeleteValue(AppRunName, false);
                    }
                }
            }
            catch
            {
                // Ignore registry permission errors
            }
        }

        private static string GetString(Dictionary<string, string> m, string k, string def)
        {
            string v;
            return m.TryGetValue(k, out v) && !string.IsNullOrEmpty(v) ? v : def;
        }

        private static int GetInt(Dictionary<string, string> m, string k, int def, int min, int max)
        {
            string v;
            int parsed;
            if (m.TryGetValue(k, out v) && int.TryParse(v, out parsed))
            {
                return Math.Max(min, Math.Min(max, parsed));
            }
            return def;
        }

        private static float GetFloat(Dictionary<string, string> m, string k, float def, float min, float max)
        {
            string v;
            float parsed;
            if (m.TryGetValue(k, out v) && float.TryParse(v, out parsed))
            {
                return Math.Max(min, Math.Min(max, parsed));
            }
            return def;
        }

        private static bool GetBool(Dictionary<string, string> m, string k, bool def)
        {
            string v;
            bool parsed;
            return m.TryGetValue(k, out v) && bool.TryParse(v, out parsed) ? parsed : def;
        }

        private static Color GetColor(Dictionary<string, string> m, string k, Color def)
        {
            string v;
            if (m.TryGetValue(k, out v))
            {
                try { return ColorTranslator.FromHtml(v); } catch { }
            }
            return def;
        }

        private static DateTime GetDateTimeUtc(Dictionary<string, string> m, string k, DateTime def)
        {
            string v;
            DateTime parsed;
            if (m.TryGetValue(k, out v) && !string.IsNullOrEmpty(v) &&
                DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out parsed))
            {
                return parsed.ToUniversalTime();
            }
            return def;
        }
    }
}
